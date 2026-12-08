// Copyright Amazon.com, Inc. or its affiliates. All Rights Reserved.
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Amazon.CloudWatchLogs;
using Amazon.EventBridge;
using Amazon.IdentityManagement;
using Amazon.Lambda;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Amazon.S3;
using Amazon.SecurityToken;
using Amazon.SecurityToken.Model;
using Amazon.SimpleNotificationService;
using Amazon.SQS;
using InMemoryAws;
using Xunit;

namespace AWS.Messaging.IntegrationTests;

/// <summary>
/// The backend that integration tests run against, selected via the
/// <c>AWS_MESSAGING_TEST_MODE</c> environment variable.
/// </summary>
public enum TestAwsBackendMode
{
    /// <summary>Real AWS resources, using the ambient credential chain (default).</summary>
    Aws,

    /// <summary>A local <see href="https://github.com/aws/aws-emulator">AWS Emulator</see> container,
    /// a close approximation of the real AWS APIs. Start it as described in
    /// <c>test/AWS.Messaging.IntegrationTests/docker-compose.yml</c>.</summary>
    Emulator,

    /// <summary>An in-memory <see href="https://github.com/justeattakeaway/InMemoryAws">InMemoryAws</see>
    /// cloud. No AWS account or containers needed.</summary>
    InMemory
}

/// <summary>
/// Provides the AWS service clients that the integration tests run against, in one of three modes
/// (selected via the <c>AWS_MESSAGING_TEST_MODE</c> environment variable):
/// <list type="bullet">
/// <item><c>aws</c> / unset — real AWS resources, in the account of the ambient credentials.</item>
/// <item><c>emulator</c> — a local AWS Emulator container at <c>https://127.0.0.1:9297</c>
/// (override the port with <c>AWS_EMULATOR_PORT</c>); no AWS account needed.</item>
/// <item><c>inmemory</c> — an in-memory InMemoryAws cloud; no AWS account or containers needed.</item>
/// </list>
/// The local backends are opt-in, so that by default the tests exercise real AWS.
/// </summary>
public sealed class TestAwsBackend
{
    public const string TestModeEnvironmentVariable = "AWS_MESSAGING_TEST_MODE";
    public const string EmulatorPortEnvironmentVariable = "AWS_EMULATOR_PORT";
    public const int DefaultEmulatorPort = 9297;

    /// <summary>
    /// The environment variable the AWS SDK reads the path of a PEM CA bundle from; when it's
    /// set, the SDK's HTTP clients trust only the certificates in that file.
    /// </summary>
    private const string CABundleEnvironmentVariable = "AWS_CA_BUNDLE";

    /// <summary>
    /// The signing region for requests against the emulator. It keeps a single set of resources
    /// regardless of region, and the config file it generates uses us-east-1.
    /// </summary>
    private const string EmulatorRegion = "us-east-1";

    /// <summary>
    /// The credentials the emulator generated for this run. Loading them also points the AWS SDK
    /// at the emulator's certificate, so every emulator client goes through this first.
    /// </summary>
    private static readonly Lazy<AWSCredentials> EmulatorCredentials = new(LoadEmulatorCredentials);

    /// <summary>
    /// The selected backend. An unrecognised value is an error rather than falling back to the
    /// default, so that a typo in an opt-in mode can't quietly create resources in a real AWS account.
    /// </summary>
    public static TestAwsBackendMode Mode =>
        Environment.GetEnvironmentVariable(TestModeEnvironmentVariable)?.Trim().ToLowerInvariant() switch
        {
            null or "" or "aws" => TestAwsBackendMode.Aws,
            "emulator" => TestAwsBackendMode.Emulator,
            "inmemory" => TestAwsBackendMode.InMemory,
            var value => throw new InvalidOperationException(
                $"Unrecognised {TestModeEnvironmentVariable} value '{value}'. Use 'aws' (the default), 'emulator' or 'inmemory'.")
        };

    /// <summary>
    /// Why the Lambda integration tests can't run on the current backend, or null when they can.
    /// They deploy and run real .NET Lambda functions, which needs real AWS: the in-memory cloud has no
    /// Lambda at all, and AWS Emulator implements the Lambda APIs but can only execute Python and
    /// Node.js functions (creating a <c>dotnet8</c> function succeeds, but invoking it fails with
    /// <c>InvalidRuntimeException</c>). Tests are gated on this via
    /// <see cref="LambdaFactAttribute"/>/<see cref="LambdaTheoryAttribute"/>.
    /// </summary>
    public static string? LambdaSkipReason
    {
        get
        {
            TestAwsBackendMode mode;
            try
            {
                mode = Mode;
            }
            catch (InvalidOperationException)
            {
                // Don't skip: the test then fails when it creates its TestAwsBackend, reporting the
                // invalid mode, rather than the exception surfacing as a test discovery error.
                return null;
            }

            return mode switch
            {
                TestAwsBackendMode.Aws => null,
                TestAwsBackendMode.Emulator => $"AWS Emulator cannot execute .NET Lambda functions (it runs only Python and Node.js). Unset {TestModeEnvironmentVariable} to run against AWS.",
                _ => $"The in-memory backend does not emulate Lambda. Unset {TestModeEnvironmentVariable} to run against AWS."
            };
        }
    }

    /// <summary>
    /// The port the AWS Emulator listens on, overridable via <c>AWS_EMULATOR_PORT</c>. It must
    /// match the port docker-compose.yml starts the emulator with (the same variable).
    /// </summary>
    public static int EmulatorPort =>
        Environment.GetEnvironmentVariable(EmulatorPortEnvironmentVariable) is { Length: > 0 } port
            ? int.Parse(port, System.Globalization.CultureInfo.InvariantCulture)
            : DefaultEmulatorPort;

    public static string EmulatorServiceUrl => $"https://127.0.0.1:{EmulatorPort}";

    /// <summary>
    /// Where the emulator writes the credentials and certificate it generates on each start.
    /// docker-compose.yml shares this directory with the container.
    /// </summary>
    public static string EmulatorFilesDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aws", "emulator",
            EmulatorPort.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private readonly InMemoryAwsCloud? _cloud;

    public TestAwsBackend()
    {
        if (Mode == TestAwsBackendMode.InMemory)
        {
            _cloud = new InMemoryAwsCloud();
        }
    }

    private static TConfig ConfigureEmulator<TConfig>(TConfig config) where TConfig : ClientConfig
    {
        config.ServiceURL = EmulatorServiceUrl;
        config.AuthenticationRegion = EmulatorRegion;
        return config;
    }

    /// <summary>
    /// Reads the credentials the emulator generated for this run, and makes the AWS SDK trust its
    /// self-signed certificate by setting <c>AWS_CA_BUNDLE</c> to it (unless it's already set).
    /// That makes every SDK client in this process trust only the emulator's certificate, which is
    /// fine in emulator mode, where every client calls the emulator.
    /// </summary>
    private static AWSCredentials LoadEmulatorCredentials()
    {
        var directory = EmulatorFilesDirectory;
        var credentialsFile = Path.Combine(directory, "emulator_credentials");
        var caFile = Path.Combine(directory, "ca.pem");
        if (!File.Exists(credentialsFile) || !File.Exists(caFile))
        {
            throw new InvalidOperationException(
                $"AWS Emulator's credentials and certificate weren't found in {directory}. Start it with " +
                "`docker compose -f test/AWS.Messaging.IntegrationTests/docker-compose.yml up -d --build --wait` " +
                $"(see that file), and make sure {EmulatorPortEnvironmentVariable} matches the port it uses.");
        }

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CABundleEnvironmentVariable)))
        {
            Environment.SetEnvironmentVariable(CABundleEnvironmentVariable, caFile);
        }

        var profiles = new SharedCredentialsFile(credentialsFile);
        if (!profiles.TryGetProfile("default", out var profile) ||
            !AWSCredentialsFactory.TryGetAWSCredentials(profile, profiles, out var credentials))
        {
            throw new InvalidOperationException($"No [default] credentials in {credentialsFile}.");
        }

        return credentials;
    }

    public IAmazonSQS CreateSqsClient() => Mode switch
    {
        TestAwsBackendMode.InMemory => _cloud!.CreateSqsClient(),
        TestAwsBackendMode.Emulator => new AmazonSQSClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonSQSConfig())),
        _ => new AmazonSQSClient()
    };

    public IAmazonSimpleNotificationService CreateSnsClient() => Mode switch
    {
        TestAwsBackendMode.InMemory => _cloud!.CreateSnsClient(),
        TestAwsBackendMode.Emulator => new AmazonSimpleNotificationServiceClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonSimpleNotificationServiceConfig())),
        _ => new AmazonSimpleNotificationServiceClient()
    };

    public IAmazonEventBridge CreateEventBridgeClient() => Mode switch
    {
        TestAwsBackendMode.InMemory => _cloud!.CreateEventBridgeClient(),
        TestAwsBackendMode.Emulator => new AmazonEventBridgeClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonEventBridgeConfig())),
        _ => new AmazonEventBridgeClient()
    };

    // The services below have no in-memory emulation. They're only used by the Lambda tests,
    // which are gated on LambdaSkipReason; the emulator clients are kept so those tests can be
    // enabled there once the emulator can run .NET functions.

    public IAmazonLambda CreateLambdaClient() => Mode switch
    {
        TestAwsBackendMode.Emulator => new AmazonLambdaClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonLambdaConfig())),
        TestAwsBackendMode.Aws => new AmazonLambdaClient(),
        _ => throw NoInMemorySupport("Lambda")
    };

    public IAmazonS3 CreateS3Client() => Mode switch
    {
        // Path-style addressing: the emulator rejects requests that put the bucket name in the host name.
        TestAwsBackendMode.Emulator => new AmazonS3Client(EmulatorCredentials.Value, ConfigureEmulator(new AmazonS3Config { ForcePathStyle = true })),
        TestAwsBackendMode.Aws => new AmazonS3Client(),
        _ => throw NoInMemorySupport("S3")
    };

    public IAmazonIdentityManagementService CreateIAMClient() => Mode switch
    {
        TestAwsBackendMode.Emulator => new AmazonIdentityManagementServiceClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonIdentityManagementServiceConfig())),
        TestAwsBackendMode.Aws => new AmazonIdentityManagementServiceClient(),
        _ => throw NoInMemorySupport("IAM")
    };

    public IAmazonCloudWatchLogs CreateCloudWatchLogsClient() => Mode switch
    {
        TestAwsBackendMode.Emulator => new AmazonCloudWatchLogsClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonCloudWatchLogsConfig())),
        TestAwsBackendMode.Aws => new AmazonCloudWatchLogsClient(),
        _ => throw NoInMemorySupport("CloudWatch Logs")
    };

    private static NotSupportedException NoInMemorySupport(string service) =>
        new($"{service} is not emulated by the in-memory backend. Unset {TestModeEnvironmentVariable} (or set it to emulator) to run tests that use it.");

    /// <summary>
    /// The AWS account id that resources are created under: the cloud's fixed account id
    /// in in-memory mode, otherwise the caller identity from STS.
    /// </summary>
    public async Task<string> GetAccountIdAsync(CancellationToken cancellationToken = default)
    {
        if (_cloud is not null)
        {
            return _cloud.CurrentAccountId;
        }

        using var stsClient = Mode == TestAwsBackendMode.Emulator
            ? new AmazonSecurityTokenServiceClient(EmulatorCredentials.Value, ConfigureEmulator(new AmazonSecurityTokenServiceConfig()))
            : new AmazonSecurityTokenServiceClient();
        var identity = await stsClient.GetCallerIdentityAsync(new GetCallerIdentityRequest(), cancellationToken);
        if (string.IsNullOrEmpty(identity.Account))
        {
            throw new InvalidOperationException($"STS GetCallerIdentity returned no account id for the {Mode} backend.");
        }

        return identity.Account;
    }
}

/// <summary>
/// A fact for tests that deploy and run .NET Lambda functions; skipped on backends that can't
/// execute them (see <see cref="TestAwsBackend.LambdaSkipReason"/>).
/// </summary>
public sealed class LambdaFactAttribute : FactAttribute
{
    public LambdaFactAttribute()
    {
        if (TestAwsBackend.LambdaSkipReason is { } reason)
        {
            Skip = reason;
        }
    }
}

/// <summary>
/// A theory for tests that deploy and run .NET Lambda functions; skipped on backends that can't
/// execute them (see <see cref="TestAwsBackend.LambdaSkipReason"/>).
/// </summary>
public sealed class LambdaTheoryAttribute : TheoryAttribute
{
    public LambdaTheoryAttribute()
    {
        if (TestAwsBackend.LambdaSkipReason is { } reason)
        {
            Skip = reason;
        }
    }
}

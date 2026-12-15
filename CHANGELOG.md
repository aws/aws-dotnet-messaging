## Release 2026-12-15

### AWS.Messaging (1.8.0)
* Added the net10.0 and net11.0 target frameworks
* Updated the AWS SDK for .NET dependencies to versions that require AWSSDK.Core 4.1.3.1 or later
### AWS.Messaging.Lambda (1.1.0)
* Added the net10.0 and net11.0 target frameworks
### AWS.Messaging.Telemetry.OpenTelemetry (1.1.0)
* Added the net10.0 and net11.0 target frameworks

## Release 2026-12-11

### AWS.Messaging (1.7.1)
* Fixed VisibilityTimeoutExtensionHeartbeatInterval being treated as milliseconds instead of seconds, which made in flight messages get checked for visibility timeout extension every millisecond.

## Release 2026-12-09

### AWS.Messaging (1.7.0)
* Updated the AWS SDK for .NET dependencies to version 4.1. The AWSSDK.Extensions.CrtIntegration package is no longer required when publishing to an EventBridge global endpoint.

## Release 2026-08-07

### AWS.Messaging (1.6.0)
* Added an optional per-poller PollingControlToken on SQSMessagePollerOptions, allowing SQS pollers on the same message bus to be paused and resumed independently. When not set, the poller continues to use the bus-scoped token configured via ConfigurePollingControlToken.

## Release 2026-07-31

### AWS.Messaging (1.5.0)
* Expose ApproximateReceiveCount on SQSMetadata so handlers can distinguish first deliveries from redeliveries.

## Release 2026-07-30

### AWS.Messaging (1.4.0)
* Add builder overload to modify underlying service collection on build
* Added subscriber middleware with optional error handler to override result or retry execution.
* Implement Utf8JsonWriter based serializer
### AWS.Messaging.Telemetry.OpenTelemetry (1.0.1)
* Updated OpenTelemetry package dependencies to 1.15.3.

## Release 2026-04-06

### AWS.Messaging (1.3.0)
* Added ISerializationCallback<T> generic interface for type-specific serialization callbacks. Callbacks registered via AddSerializationCallback<TCallback, TMessage>() are only invoked when the message type matches, providing direct typed access to the message payload with zero casting. Also fixed ArgumentNullException constructor usage in EnvelopeSerializer.

## Release 2026-03-31

### AWS.Messaging (1.2.0)
* Added SendBatchAsync API

## Release 2026-02-25

### AWS.Messaging (1.1.2)
* Update AWS SDK Dependencies
### AWS.Messaging.Lambda (1.0.3)
* Update AWS SDK Dependencies

## Release 2026-02-17

### AWS.Messaging (1.1.1)
* Added a user agent feature for the single-type SQS poller to help with telemetry and understanding adoption of this feature.

## Release 2026-01-22

### AWS.Messaging (1.1.0)
* Added support for pollers that are tied to a single message type. This change also allows processing messages that use the CloudEvents envelope as well as those that do not.
* Add SentTimestamp to SQSMetadata

## Release 2025-11-17

### AWS.Messaging.Lambda (1.0.2)
* Update AWS SDK Dependencies
### AWS.Messaging (1.0.2)
* Update AWS SDK Dependencies

## Release 2025-07-29

### AWS.Messaging.Telemetry.OpenTelemetry (1.0.0)
* This marks the first stable release of AWS Message Processing Framework OTEL for .NET which is now generally available.

## Release 2025-07-14

### AWS.Messaging.Lambda (1.0.1)
* Don't use .Any() on List<T>
### AWS.Messaging (1.0.1)
* Support scoped IAsyncDisposable services being disposed after message is processed
* Minor threading and memory optimizations and cleanups

## Release 2025-06-03

### AWS.Messaging.Telemetry.OpenTelemetry (0.23.0)
* Updated consumer processing logic to use Links for connecting to publisher instead of parent-child relationship

## Release 2025-05-05

### AWS.Messaging (1.0.0)
* This marks the first stable release of AWS Message Processing Framework for .NET which is now generally available.
### AWS.Messaging.Lambda (1.0.0)
* This marks the first stable release of AWS Message Processing Framework for .NET which is now generally available.
### AWS.Messaging.Telemetry.OpenTelemetry (0.22.0)
* Update dependency on AWS.Messaging to version 1.0.0

## Release 2025-04-28

### AWS.Messaging.Lambda (0.21.0)
* Fix null pointer exception when message contains no SQS message attributes
* Updated the .NET SDK dependencies to the latest version GA 4.0.0
### AWS.Messaging (0.22.0)
* Updated the .NET SDK dependencies to the latest version GA 4.0.0
### AWS.Messaging.Telemetry.OpenTelemetry (0.21.0)
* Updated the .NET SDK dependencies to the latest version GA 4.0.0

## Release 2025-04-08

### AWS.Messaging.Lambda (0.10.2)
* Fix null pointer exception when message contains no SQS message attributes

## Release 2025-04-03

### AWS.Messaging (0.21.0-preview)
* Add null check when retrieved messages is null
* Update MessageSerializer to store data as actual json. Fixes #168
* Remove failed messages from inflight messages metatadata dictionary. Fixes #191

## Release 2025-04-01 #2

### AWS.Messaging (0.20.0-preview)
* Update error message for handling scenario where subscriber mapping is not valid.
* Implement a start/stop mechanism for message consumption. (ISSUE 147)
* Update .NET target to .NET 8
* Add trimming support for Native AOT compatiblity
* Updated the .NET SDK dependencies to the latest version 4.0.0-preview.11
### AWS.Messaging.Lambda (0.20.0-preview)
* Update .NET target to .NET 8
* Add trimming support for Native AOT compatiblity
* Updated the .NET SDK dependencies to the latest version 4.0.0-preview.11
### AWS.Messaging.Telemetry.OpenTelemetry (0.20.0-preview)
* Update .NET target to .NET 8
* Add trimming support for Native AOT compatiblity
* Updated the .NET SDK dependencies to the latest version 4.0.0-preview.11

## Release 2025-03-12

### AWS.Messaging (0.9.5)
* Update error message for handling scenario where subscriber mapping is not valid.

## Release 2025-02-20

### AWS.Messaging (0.9.4)
* Fix issue with fifo when a message is failed to process the later messages are not retried
* Update User-Agent string
* Avoid logging error during shutdown
### AWS.Messaging.Lambda (0.10.1)
* Update AWS.Messaging dependency
* Update project dependencies
### AWS.Messaging.Telemetry.OpenTelemetry (0.9.2)
* Update project dependencies

## Release 2025-01-13

### AWS.Messaging (0.9.3)
* Removes references to SNS in the EventBridge publisher documentation
* Update logic to make DefaultMessageManager fail on InvalidMessageHandlerSignatureException

## Release 2024-08-15

### AWS.Messaging (0.9.2)
* Add support for AddAWSMessageBus being invoked multiple times against the same ServiceCollection. This allows different modules to register their own handlers rather than requiring a centralized registration.

## Release 2024-08-02

### AWS.Messaging.Lambda (0.10.0)
* Add default visibility timeout for failed partial batch response.

## Release 2024-04-22

### AWS.Messaging (0.9.1)
* Adding the response to the publish operation
* Update User-Agent string
### AWS.Messaging.Lambda (0.9.1)
* Update project dependencies
### AWS.Messaging.Telemetry.OpenTelemetry (0.9.1)
* Update project dependencies

## Release 2024-03-26

### AWS.Messaging (0.9.0)
* **AWS.Messaging** is now in _**Developer Preview**_
### AWS.Messaging.Lambda (0.9.0)
* **AWS.Messaging.Lambda** is now in _**Developer Preview**_
### AWS.Messaging.Telemetry.OpenTelemetry (0.9.0)
* **AWS.Messaging.Telemetry.OpenTelemetry** is now in _**Developer Preview**_

## Release 2024-03-20

### AWS.Messaging (0.3.0-beta)
* Added back-off logic to the SQS Poller that can perform Exponential, Interval or disable back-offs entirely. The SQS Poller will now back-off before attempting to reach SQS in case of an exception.
* Added support for SourceLink
### AWS.Messaging.Lambda (0.1.1-beta)
* Added support for SourceLink
### AWS.Messaging.Telemetry.OpenTelemetry (0.1.1-beta)
* Added support for SourceLink

## Release 2024-03-08
### AWS.Messaging (0.2.0-beta)
* BREAKING CHANGE: Message content is no longer included by default in logs or exceptions. Call `EnableDataMessageLogging` during setup to re-enable.
* BREAKING CHANGE: Replaced `IsSQSExceptionFatal` with `IsExceptionFatal` to allow classifying a broader range of exceptions. Expanded the default list of fatal exceptions.
* BREAKING CHANGE: Renamed `PublishAsync` to `SendAsync on the SQS-specific publisher, and create separate interface definitions to clarify "publishing" vs. "sending" depending on the destination service.
* Allow overriding the destination and AWS service client on the service-specific publishers. This allows you to set the destination and credentials on a per-message basis, which may be useful for multi-tenant applications.
* Improved validation on ECS task metadata when deriving the default value for the message source on ECS.
* Improved documentation and examples around `IMessagePublisher`

## Release 2023-12-08
### AWS.Messaging (0.1.0-beta)
* Initial _**beta**_ release.
### AWS.Messaging.Lambda (0.1.0-beta)
* Initial _**beta**_ release.
### AWS.Messaging.Telemetry.OpenTelemetry (0.1.0-beta)
* Initial _**beta**_ release.
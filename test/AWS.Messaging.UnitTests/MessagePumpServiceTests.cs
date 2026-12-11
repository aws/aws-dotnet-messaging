// Copyright Amazon.com, Inc. or its affiliates. All Rights Reserved.
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AWS.Messaging.Configuration;
using AWS.Messaging.Services;
using AWS.Messaging.Tests.Common;
using Moq;
using Xunit;
using Microsoft.Extensions.Logging.Abstractions;

namespace AWS.Messaging.UnitTests;

/// <summary>
/// Unit tests for <see cref="MessagePumpService"/>
/// </summary>
public class MessagePumpServiceTests
{
    /// <summary>
    /// Tests that <see cref="MessagePumpService"/> calls CreateMessagePoller
    /// for each configured <see cref="SQSMessagePollerConfiguration"/>
    /// </summary>
    [Fact]
    public async Task MessagePumpService_CreatesMessagePollers()
    {
        var queueA = new SQSMessagePollerConfiguration("queueA");
        var queueB = new SQSMessagePollerConfiguration("queueB");

        var configuration = new MessageConfiguration();
        configuration.MessagePollerConfigurations = new List<IMessagePollerConfiguration>() { queueA, queueB };

        var messagePollerFactoryMock = new Mock<IMessagePollerFactory>();
        messagePollerFactoryMock.Setup(x => x.CreateMessagePoller(It.IsAny<IMessagePollerConfiguration>()))
                                .Returns(new Mock<IMessagePoller>().Object);

        var messagePumpService = new MessagePumpService(new NullLogger<MessagePumpService>(), configuration, messagePollerFactoryMock.Object);

        await messagePumpService.StartAsync(new CancellationToken());

        // With Microsoft.Extensions.Hosting 10 and later, StartAsync returns before ExecuteAsync has run,
        // so wait until the pollers were created rather than expecting them right after it returns.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await AsyncTestUtilities.WaitUntilAsync(() => messagePollerFactoryMock.Invocations.Count >= 2, timeout.Token);

        messagePollerFactoryMock.Verify(x => x.CreateMessagePoller(It.IsAny<IMessagePollerConfiguration>()), Times.Exactly(2));
        messagePollerFactoryMock.Verify(x => x.CreateMessagePoller(queueA), Times.Once());
        messagePollerFactoryMock.Verify(x => x.CreateMessagePoller(queueB), Times.Once());
    }
}

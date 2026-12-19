// Copyright Amazon.com, Inc. or its affiliates. All Rights Reserved.
// SPDX-License-Identifier: Apache-2.0

namespace AWS.Messaging.SQS;

/// <summary>
/// Extends the visibility timeout of messages like <see cref="ISQSMessageCommunication.ExtendMessageVisibilityTimeoutAsync"/>,
/// and also reports which messages were not extended.
/// </summary>
/// <remarks>
/// This is separate from <see cref="ISQSMessageCommunication"/> because that interface is public, and changing it would break its implementers.
/// </remarks>
internal interface IMessageVisibilityExtender
{
    /// <summary>
    /// Extends the visibility timeout of the given messages.
    /// </summary>
    /// <param name="messages">The messages to extend their visibility timeout.</param>
    /// <param name="token">Optional token to cancel the visibility timeout extension.</param>
    /// <returns>
    /// The messages that were not extended and are worth retrying soon. Messages that SQS rejected because of
    /// their receipt handle are not included, since sending the same receipt handle again fails the same way.
    /// </returns>
    Task<IReadOnlySet<MessageEnvelope>> ExtendVisibilityTimeoutAndGetFailuresAsync(IEnumerable<MessageEnvelope> messages, CancellationToken token = default);
}

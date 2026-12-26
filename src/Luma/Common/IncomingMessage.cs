namespace Luma.Common;

using Apex.TypedIds;
using Entities;

public sealed record IncomingMessage(
    TypeId<Message> Id,
    TypeId<Conversation> ConversationId,
    TypeId<Participant> SenderId,
    TypeId<Participant> RecipientId,
    string Subject,
    string Body,
    DateTime CreatedAt);
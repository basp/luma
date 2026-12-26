namespace Luma.Common;

using Apex.TypedIds;
using Entities;

public sealed record HistoryEntry(
    TypeId<Message> MessageId,
    DateTime CreatedAt,
    TypeId<Participant> SenderId,
    TypeId<Participant> RecipientId,
    string SenderName,
    string Body);
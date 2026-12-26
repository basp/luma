namespace Luma.Common;

using Apex.TypedIds;
using Entities;

public sealed record HistoryEntry(
    TypeId<Message> Id,
    DateTime CreatedAt,
    string SenderName,
    string Body);
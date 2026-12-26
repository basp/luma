namespace Luma.Common;

using Apex.TypedIds;
using Entities;

public sealed record ResolvedRecipient(
    TypeId<Participant> RecipientId,
    string Name,
    string Model);
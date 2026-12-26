namespace Luma.Common;

using Apex.TypedIds;
using Entities;

public sealed record ResolvedRecipient(
    TypeId<Participant> ParticipantId,
    string Name,
    string Model);
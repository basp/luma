namespace Luma.Common;

using Apex.TypedIds;
using Entities;

public sealed record ResolvedRecipient(
    TypeId<Participant> Id,
    string Name,
    string Model);
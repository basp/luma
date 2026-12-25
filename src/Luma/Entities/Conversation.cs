namespace Luma.Entities;

using Apex.TypedIds;

public class Conversation
{
    public TypeId<Conversation> Id { get; } =
        TypeId.New<Conversation>();
    
    public required string Subject { get; init; }
    
    public required DateTimeOffset CreatedAt { get; init; } =
        DateTimeOffset.UtcNow;
}
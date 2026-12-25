namespace Luma.Entities;

using Apex.TypedIds;

public enum ParticipantKind
{
    Unknown,
    Human,
    Model,
}

public class Participant
{
    public TypeId<Participant> Id { get; } =
        TypeId.New<Participant>();

    public required string Name { get; init; }
    
    public required string Address { get; init; }

    public string? Model { get; init; }

    public required ParticipantKind Kind { get; init; } =
        ParticipantKind.Unknown;
    
    public ICollection<Message> Messages { get; init; } =
        new List<Message>();

    public ICollection<Message> Replies { get; init; } =
        new List<Message>();
}
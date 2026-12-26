namespace Luma.Entities;

using Apex.TypedIds;

public enum ProcessingStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
}

public class Message
{
    public static ProcessingStatus InitialStatus(
        ParticipantKind recipient) => recipient switch
    {
        ParticipantKind.AI => ProcessingStatus.Pending,
        ParticipantKind.Human => ProcessingStatus.Completed,
        _ => throw new ArgumentOutOfRangeException(nameof(recipient)),
    };
    
    public TypeId<Message> Id { get; } =
        TypeId.New<Message>();

    public required TypeId<Conversation> ConversationId { get; init; }

    public required TypeId<Participant> SenderId { get; init; }

    public required TypeId<Participant> RecipientId { get; init; }

    public TypeId<Message>? ReplyToId { get; init; }

    public required ProcessingStatus Status { get; set; } =
        ProcessingStatus.Pending;

    public string Body { get; init; } = string.Empty;

    public required DateTime CreatedAt { get; init; }

    public Conversation Conversation { get; init; } = null!;

    public Participant Sender { get; init; } = null!;

    public Participant Recipient { get; init; } = null!;

    public Message? ReplyTo { get; init; }

    public ICollection<Message> Replies { get; init; } =
        new List<Message>();
}
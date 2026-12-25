namespace Luma.Data.Configuration;

using Apex.TypedIds.EntityFrameworkCore;
using Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class MessageConfig : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasTypeIdToStringConversion();
        
        builder.Property(x => x.ConversationId)
            .HasColumnName("conversation_id")
            .HasTypeIdToStringConversion();

        builder.Property(x => x.SenderId)
            .HasColumnName("sender_id")
            .HasTypeIdToStringConversion();

        builder.Property(x => x.RecipientId)
            .HasColumnName("recipient_id")
            .HasTypeIdToStringConversion();
        
        builder.Property(x => x.ReplyToId)
            .HasColumnName("reply_to_id")
            .HasTypeIdToStringConversion();
        
        builder.Property(x => x.Status)
            .HasColumnName("status");
        
        builder.Property(x => x.Body)
            .HasColumnName("body")
            .HasMaxLength(8 * 1024);
        
        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasConversion(
                v => v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        
        builder.HasKey(x => x.Id);
        builder.HasOne(x => x.Sender);
        builder.HasOne(x => x.Recipient);
        builder.ToTable("messages");
    }
}
namespace Luma.Data.Configuration;

using Apex.TypedIds.EntityFrameworkCore;
using Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ParticipantConfig : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasTypeIdToStringConversion();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(200);
        
        builder.Property(x => x.Address)
            .HasColumnName("address")
            .HasMaxLength(200);
        
        builder.Property(x => x.Model)
            .HasColumnName("model")
            .HasMaxLength(200);
        
        builder.Property(x => x.Kind)
            .HasColumnName("kind");

        builder.HasKey(x => x.Id);

        // Where this participant is the recipient.
        builder.HasMany(x => x.Messages)
            .WithOne(x => x.Recipient)
            .HasForeignKey(x => x.RecipientId);
        
        // Where this participant is the sender.
        builder.HasMany(x => x.Replies)
            .WithOne(x => x.Sender)
            .HasForeignKey(x => x.SenderId);
        
        builder.HasIndex(x => x.Address).IsUnique();
        
        builder.ToTable("participants");
    }
}
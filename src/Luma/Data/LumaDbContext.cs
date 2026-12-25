namespace Luma.Data;

using Configuration;
using Entities;
using Microsoft.EntityFrameworkCore;

public class LumaDbContext(DbContextOptions<LumaDbContext> options) 
    : DbContext(options)
{
    public DbSet<Message> Messages { get; set; }
    
    public DbSet<Participant> Participants { get; set; }
    
    public DbSet<Conversation> Conversations { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new MessageConfig());
        modelBuilder.ApplyConfiguration(new ParticipantConfig());
        modelBuilder.ApplyConfiguration(new ConversationConfig());
    }
}
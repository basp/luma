namespace Luma.Commands.Participants;

using System.CommandLine;
using Data;
using Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public class Create : Command
{
    public Create(IHost host) : 
        base("create", "Create a new participant")
    {
        var nameArg = new Argument<string>("name");
        var kindOpt = new Option<ParticipantKind>("--kind")
        {
            Description = "The kind of participant",
            DefaultValueFactory = _ => ParticipantKind.Unknown,
        };

        this.Add(nameArg);
        this.Add(kindOpt);
        
        this.SetAction(async parseResult =>
        {
            var name = parseResult.GetRequiredValue(nameArg);
            var kind = parseResult.GetRequiredValue(kindOpt);

            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            var participant = new Participant
            {
                Name = name,
                Kind = kind,
            };
            
            await db.Participants.AddAsync(participant);
            await db.SaveChangesAsync();
            
            Console.WriteLine($"Created participant {participant.Id}.");
        });
    }
}
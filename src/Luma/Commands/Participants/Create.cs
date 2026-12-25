namespace Luma.Commands.Participants;

using System.CommandLine;
using Data;
using Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public class Create : Command
{
    private const string DefaultModel = "gemma4:e4b";
    private const ParticipantKind DefaultKind = ParticipantKind.AI;
    
    public Create(IHost host) : 
        base("create", "Create a new participant")
    {
        var nameArg = new Argument<string>("name");
        
        var addressArg = new Argument<string>("address");

        var modelArg = new Option<string>("--model")
        {
            DefaultValueFactory = _ => Create.DefaultModel,
        };
        
        var kindOpt = new Option<ParticipantKind>("--kind")
        {
            Description = "The kind of participant",
            DefaultValueFactory = _ => Create.DefaultKind,
        };

        this.Add(nameArg);
        this.Add(addressArg);
        this.Add(kindOpt);
        this.Add(modelArg);
        
        this.SetAction(async parseResult =>
        {
            var name = parseResult.GetRequiredValue(nameArg);
            var address = parseResult.GetRequiredValue(addressArg);
            var kind = parseResult.GetRequiredValue(kindOpt);
            var model = parseResult.GetRequiredValue(modelArg);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            var participant = new Participant
            {
                Name = name,
                Address = address,
                Kind = kind,
                Model = model,
            };
            
            await db.Participants.AddAsync(participant);
            await db.SaveChangesAsync();
            
            Console.WriteLine($"Created {nameof(Participant)} {participant.Id}.");
        });
    }
}
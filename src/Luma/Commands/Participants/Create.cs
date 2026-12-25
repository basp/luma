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

        var kindOpt = new Option<ParticipantKind>("--kind")
        {
            Description = "The kind of participa nt",
            Required = true,
        };

        var modelOpt = new Option<string>("--model");
        
        this.Add(nameArg);
        this.Add(addressArg);
        this.Add(kindOpt);
        this.Add(modelOpt);
        
        this.SetAction(async parseResult =>
        {
            var name = parseResult.GetRequiredValue(nameArg);
            var address = parseResult.GetRequiredValue(addressArg);
            var kind = parseResult.GetRequiredValue(kindOpt);
            var model = parseResult.GetValue(modelOpt);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            // Force model option for AI participants.
            if (kind == ParticipantKind.AI)
            {
                if (string.IsNullOrWhiteSpace(model))
                {
                    Console.Error.WriteLine($"--model is required for AI participants");
                    return 1;
                }
            }
            // Ensure model option is null for human participants.
            else if (kind == ParticipantKind.Human)
            {
                model = null;
            }
            else
            {
                Console.Error.Write("--kind must be human or AI.");
                return 1;
            }
            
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
            
            return 0;
        });
    }
}
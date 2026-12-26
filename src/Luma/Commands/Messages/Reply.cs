namespace Luma.Commands.Messages;

using System.CommandLine;
using System.Globalization;
using Activities;
using Apex.TypedIds;
using Data;
using Elsa.Workflows;
using Elsa.Workflows.Options;
using Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Workflows;

public class Reply : Command
{
    public Reply(IHost host) : 
        base("reply", "Generate and save one reply to a pending message.")
    {
        var messageArg = new Argument<string>("message-id");
        
        this.Add(messageArg);
        
        this.SetAction(async (parseResult, ct) =>
        {
            var value = parseResult.GetRequiredValue(messageArg);
            if (!TypeId.TryParse<Message>(value, out var messageId))
            {
                Console.Error.WriteLine($"Invalid message ID: {value}");
                return 1;
            }

            try
            {
                return await RunTurnAsync(host, messageId, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                Console.Error.WriteLine($"Cancelled. Inspect {messageId}.");
                return 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Inspect {messageId}: {ex.Message}");
                return 1;
            }
        });
    }

    private static async Task<int> RunTurnAsync(
        IHost host,
        TypeId<Message> messageId,
        CancellationToken ct)
    {
        var options = new RunWorkflowOptions
        {
            Input = new Dictionary<string, object>()
            {
                [ReplyToMessage.IncomingMessageId] = messageId,
            },
        };
        
        var runner = host.Services.GetRequiredService<IWorkflowRunner>();
        var result = await runner.RunAsync<ReplyToMessage>(options, ct);
        var state = result.WorkflowState;
        var claimed = state.Output.TryGetValue(ClaimMessage.Claimed, out var value)
                      && value is true;

        if (state.SubStatus != WorkflowSubStatus.Finished)
        {
            await Console.Error.WriteLineAsync($"ReplyToMessage: {state.SubStatus} for {messageId}", ct);
            foreach(var incident in state.Incidents)
            {
                await Console.Error.WriteLineAsync(incident.Message, ct);
            }

            if (claimed && state.SubStatus == WorkflowSubStatus.Faulted)
            {
                await MarkFailedAsync(host, messageId);
            }

            return 1;
        }

        if (!claimed
            || !state.Output.TryGetValue(ReplyToMessage.ReplyMessageId, out var rawId)
            || rawId is not TypeId<Message> replyId)
        {
            await Console.Error.WriteLineAsync(
                $"Expected a claim and a saved reply ID for {messageId}.", 
                ct);
            return 1;
        }
        
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();
        var saved = await db.Messages
            .AsNoTracking()
            .Include(x => x.ReplyTo)
            .Include(x => x.Sender)
            .SingleOrDefaultAsync(
                x => x.Id == replyId,
                ct);

        if (saved?.ReplyTo is not { } question
            || question.Id != messageId
            || question.Status != ProcessingStatus.Completed
            || saved.ConversationId != question.ConversationId
            || saved.SenderId != question.RecipientId
            || saved.RecipientId != question.SenderId
            || string.IsNullOrWhiteSpace(saved.Body))
        {
            
            await Console.Error.WriteLineAsync(
                $"Check reply {replyId} to {messageId}.", 
                ct);
            return 1;
        }

        await Console.Out.WriteLineAsync($"REPLY ID : {saved.Id}", ct);
        await Console.Out.WriteLineAsync($"[REPLY FROM {saved.Sender.Name}]", ct);
        await Console.Out.WriteLineAsync(saved.Body, ct);
        
        return 0;
    }

    private static async Task MarkFailedAsync(
        IHost host,
        TypeId<Message> messageId)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var updated = await db.Messages
            .Where(x => 
                x.Id == messageId
                && x.Status == ProcessingStatus.Processing)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    x => x.Status, ProcessingStatus.Failed), 
                cancellationToken: timeout.Token);

        await Console.Error.WriteLineAsync(
            updated == 1
                ? $"Marked {messageId} as failed."
                : $"Status changed; inspect {messageId}.", timeout.Token);
    }
}
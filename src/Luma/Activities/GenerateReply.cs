namespace Luma.Activities;

using System.Diagnostics;
using Common;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Microsoft.Extensions.AI;

public class GenerateReply : CodeActivity<GeneratedReply>
{
    public Input<ChatMessage[]> Prompt { get; init; } = null!;

    public Input<string> Model { get; init; } = null!;

    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var messages = context.Get(this.Prompt);
        var model = context.Get(this.Model);

        if (messages is not { Length: > 0 }
            || messages[^1].Role != ChatRole.User
            || messages.Any(m => m.Role == ChatRole.System))
        {
            throw new InvalidOperationException(
                "Expected a prompt ending with a user and no system messages.");
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException(
                "Expected a model for the recipient.");
        }
        
        var client = context.GetRequiredService<IChatClient>();
        var options = new ChatOptions
        {
            ModelId = model,
        };
        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetResponseAsync(
            messages,
            options,
            context.CancellationToken);
        stopwatch.Stop();

        var text = response.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                $"Model {model} returned no text.");
        }
        
        context.Set(
            this.Result,
            new GeneratedReply(text, stopwatch.Elapsed));
    }
}
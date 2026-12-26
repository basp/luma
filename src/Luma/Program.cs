using System.CommandLine;
using Apex.TypedIds;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Options;
using Luma.Activities;
using Luma.Common;
using Luma.Data;
using Luma.Entities;
using Luma.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OllamaSharp;


const string CliDescription = "Luma - your friendly CLI";
const string OllamaClientName = "Ollama";
const string OllamaBaseAddress = "http://localhost:11434";
const string LumaConnectionString = @"Data Source=D:\temp\luma.db";

var builder = Host.CreateApplicationBuilder();

builder.Services.AddDbContext<LumaDbContext>(ef =>
{
    ef.UseSqlite(LumaConnectionString);
});

builder.Services.AddHttpClient(OllamaClientName, client =>
{
    client.BaseAddress = new Uri(OllamaBaseAddress);
    client.Timeout = TimeSpan.FromMinutes(5);
});

builder.Services.AddScoped<IOllamaApiClient>(services =>
{
    var factory = services.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient(OllamaClientName);
    return new OllamaApiClient(client);
});

builder.Services.AddScoped<IChatClient>(services =>
{
    var factory = services.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient(OllamaClientName);
    return new OllamaApiClient(client);
});

builder.Services.AddElsa(elsa =>
{
    elsa.AddActivity<GenerateOllamaText>();
    elsa.AddActivity<LoadIncomingMessage>();
    elsa.AddActivity<ResolveRecipient>();
    elsa.AddActivity<LoadConversationHistory>();
    elsa.AddActivity<BuildPrompt>();
    elsa.AddActivity<ClaimMessage>();
    elsa.AddActivity<GenerateReply>();
    elsa.AddActivity<SaveReply>();
});

builder.Services.AddTransient<Luma.Commands.Main>();
builder.Services.AddTransient<Luma.Commands.Participants.Create>();
builder.Services.AddTransient<Luma.Commands.Participants.List>();
builder.Services.AddTransient<Luma.Commands.Participants.Get>();
builder.Services.AddTransient<Luma.Commands.Participants.Main>();

builder.Services.AddTransient<Luma.Commands.Conversations.Create>();
builder.Services.AddTransient<Luma.Commands.Conversations.List>();
builder.Services.AddTransient<Luma.Commands.Conversations.Get>();
builder.Services.AddTransient<Luma.Commands.Conversations.Main>();

builder.Services.AddTransient<Luma.Commands.Messages.Create>();
builder.Services.AddTransient<Luma.Commands.Messages.List>();
builder.Services.AddTransient<Luma.Commands.Messages.Get>();
builder.Services.AddTransient<Luma.Commands.Messages.Main>();

builder.Services.AddSingleton(sp =>
{
    var instance = new RootCommand(CliDescription)
    {
        sp.GetRequiredService<Luma.Commands.Main>(),
        sp.GetRequiredService<Luma.Commands.Participants.Main>(),
        sp.GetRequiredService<Luma.Commands.Conversations.Main>(),
        sp.GetRequiredService<Luma.Commands.Messages.Main>(),
    };

    return instance;
});

using var host = builder.Build();

if (args is ["test-reply", var id])
{
    var messageId = Apex.TypedIds.TypeId.Parse<Luma.Entities.Message>(id);
    var options = new RunWorkflowOptions
    {
        Input = new Dictionary<string, object>
        {
            [ReplyToMessage.IncomingMessageId] = messageId,
        },
    };

    var runner = host.Services.GetRequiredService<IWorkflowRunner>();
    var result = await runner.RunAsync<ReplyToMessage>(options);
    var state = result.WorkflowState;
    var claimed = state.Output.TryGetValue(
                      ClaimMessage.Claimed,
                      out var valueClaimed)
                  && valueClaimed is true;

    if (state.SubStatus != WorkflowSubStatus.Finished)
    {
        Console.Error.WriteLine($"ReplyToMessage: {state.SubStatus}");

        foreach (var incident in state.Incidents)
        {
            Console.Error.WriteLine(incident.Message);
        }

        if (claimed && state.SubStatus == WorkflowSubStatus.Faulted)
        {
            try
            {
                using var scope = host.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var changed = await db.Messages
                    .Where(x => x.Id == messageId
                                && x.Status == ProcessingStatus.Processing)
                    .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(x => x.Status, ProcessingStatus.Failed),
                        timeout.Token);

                Console.Error.WriteLine(changed == 1
                    ? $"Marked {messageId} as failed."
                    : $"Status changed; inspect {messageId}.");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    $"Could not mark {messageId} as failed: {ex.Message}");
            }
        }

        return 1;
    }

    if (!claimed)
    {
        Console.Error.WriteLine("Expected a successful claim.");
        return 1;
    }

    Console.WriteLine($"CLAIMED  : {messageId}");

    if (!state.Output.TryGetValue(ReplyToMessage.RecipientPreview, out var value)
        || value is not ResolvedRecipient preview)
    {
        Console.Error.WriteLine(
            "Expected a recipient preview.");
        return 1;
    }

    if (!state.Output.TryGetValue(ReplyToMessage.HistoryPreview, out var rawHistory)
        || rawHistory is not HistoryEntry[] history
        || history.Length == 0
        || history[^1].MessageId != messageId)
    {
        Console.Error.WriteLine(
            "Expected history ending with the incoming message.");
        return 1;
    }

    if (!state.Output.TryGetValue(ReplyToMessage.PromptPreview, out var rawPrompt)
        || rawPrompt is not ChatMessage[] prompt
        || prompt.Length != history.Length
        || prompt[^1].Role != ChatRole.User
        || prompt.Any(message => message.Role == ChatRole.System))
    {
        Console.Error.WriteLine(
            "Expected one chat message per entry, ending with a user.");
        return 1;
    }

    Console.WriteLine($"REPLY AS : {preview.Name}");
    Console.WriteLine($"MODEL    : {preview.Model}");
    foreach (var message in prompt)
    {
        Console.WriteLine();
        Console.WriteLine($"[{message.Role.Value.ToUpperInvariant()}]");
        Console.WriteLine(message.Text);
    }

    if (!state.Output.TryGetValue(ReplyToMessage.ReplyPreview, out var rawReply)
        || rawReply is not GeneratedReply reply
        || string.IsNullOrWhiteSpace(reply.Text))
    {
        Console.Error.WriteLine("Expected a reply with text.");
        return 1;
    }

    if (!state.Output.TryGetValue(ReplyToMessage.ReplyMessageId, out var rawReplyId)
        || rawReplyId is not TypeId<Message> replyId)
    {
        Console.Error.WriteLine("Expected a saved reply ID.");
        return 1;
    }

    using var readScope = host.Services.CreateScope();
    var reader = readScope.ServiceProvider.GetRequiredService<LumaDbContext>();
    var saved = await reader.Messages
        .AsNoTracking()
        .Include(m => m.ReplyTo)
        .SingleOrDefaultAsync(x => x.Id == replyId);

    if (saved?.ReplyTo is not { } question
        || question.Id != messageId
        || question.Status != ProcessingStatus.Completed
        || saved.ConversationId != question.ConversationId
        || saved.SenderId != question.RecipientId
        || saved.RecipientId != question.SenderId
        || saved.Body != reply.Text)
    {
        Console.Error.WriteLine($"Check reply {replyId} to {messageId}.");
        return 1;
    }

    Console.WriteLine();
    Console.WriteLine($"REPLY ID : {saved.Id}");
    Console.WriteLine($"[REPLY FROM {preview.Name}]");
    Console.WriteLine(saved.Body);
    Console.WriteLine();
    Console.WriteLine($"DURATION : {reply.Duration}");
    
    return 0;
}

var rootCommand = host.Services.GetRequiredService<RootCommand>();
var parseResult = rootCommand.Parse(args);
return await parseResult.InvokeAsync();

// var workflow = new TestGenerateOllamaText();
// var workflowRunner = host.Services.GetRequiredService<IWorkflowRunner>();
// await workflowRunner.RunAsync(workflow);

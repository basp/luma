using System.CommandLine;
using Elsa.Extensions;
using Luma.Activities;
using Luma.Data;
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
builder.Services.AddTransient<Luma.Commands.Messages.Reply>();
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
var rootCommand = host.Services.GetRequiredService<RootCommand>();
var parseResult = rootCommand.Parse(args);
return await parseResult.InvokeAsync();

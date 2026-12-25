namespace Luma.Activities;

using System.Diagnostics;
using System.Text;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using Microsoft.Extensions.Logging;
using OllamaSharp;
using OllamaSharp.Models;

[Activity(
    "Luma", 
    "AI", 
    "Generate text using Ollama")]
public class GenerateOllamaText : CodeActivity<GenerateOllamaTextResult>
{
    public Input<string> Prompt { get; set; } = new(string.Empty);

    public Input<string> Model { get; set; } = new("smollm2:360m");

    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var logger = context.GetRequiredService<ILogger<GenerateOllamaText>>();
        var ollama = context.GetRequiredService<IOllamaApiClient>();

        var model = context.Get(this.Model);
        var prompt = context.Get(this.Prompt);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Generating text using Ollama with model '{Model}' and prompt '{Prompt}'", 
                model, 
                prompt);
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException("Model is required");
        }
        
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new InvalidOperationException("Prompt is required");
        }
        
        var stopwatch = Stopwatch.StartNew();
        
        var request = new GenerateRequest
        {
            Model = model,
            Prompt = prompt,
            Stream = true,
        };

        var response = new StringBuilder();
        await foreach (var chunk in ollama.GenerateAsync(
                           request, 
                           context.CancellationToken))
        {
            if (chunk is not null)
            {
                response.Append(chunk.Response);
            }
        }
        
        var duration = stopwatch.Elapsed;
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "Generated text in {Duration} seconds: {Text}", 
                (int)duration.TotalSeconds, 
                response.ToString());
        }

        var result = new GenerateOllamaTextResult(
            response.ToString(),
            duration);

        context.Set(this.Result, result);
    }
}
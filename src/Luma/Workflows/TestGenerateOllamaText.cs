namespace Luma.Workflows;

using Activities;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;

public class TestGenerateOllamaText : WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        var result = new Variable<GenerateOllamaTextResult>();

        var generateOllamaText = new GenerateOllamaText()
        {
            Prompt = new Input<string>("Write a short story about a cat and a mouse. Limit to 50 words."),
            Model = new Input<string>("gemma4:e4b"),
            Result = new Output<GenerateOllamaTextResult>(result),
        };
        
        builder.Root = new Sequence
        {
            Variables =
            {
                result,  
            },
            Activities =
            {
                new WriteLine("=== Start generate Ollama text ==="),
                generateOllamaText,
                new WriteLine(context => result.Get(context)?.Text ?? string.Empty),
                new WriteLine("=== Finished generating Ollama text ==="),
            },
        };
    }
}
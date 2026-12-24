using OllamaSharp;
using OllamaSharp.Models.Chat;
using XenoAtom.Terminal;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Threading;

var ollama = new OllamaApiClient(
    new Uri("http://localhost:11434"),
    "smollm2:135m");

TerminalReadLineOptions terminalReadLineOptions = new()
{
    PromptMarkup = () => "[bold]>[/] ",
    ShowEllipsis = true,
};

State<string> status = new(string.Empty);
State<bool> isDone = new(false);

var prompt = await Terminal.ReadLineAsync(terminalReadLineOptions) ?? string.Empty;
var chat = new Chat(ollama);
var reply = chat.SendAsync(prompt);
await foreach (var chunk in reply)
{
    Terminal.Write(chunk);
}

// await Terminal.LiveAsync(
//     new Spinner(),
//     onUpdate: () => isDone.Value
//         ? TerminalLoopResult.StopAndKeepVisual
//         : TerminalLoopResult.Continue);
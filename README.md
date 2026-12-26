# Luma

Luma is a local creative simulator in which human and AI participants exchange
messages. Conversations are stored in SQLite, and each AI participant replies
through a local [Ollama](https://ollama.com) model. An AI participant's
personality comes from its custom Ollama model, so each participant is defined
by the model name it is configured with.

> **Status:** early development. The participant, conversation, and message
> CLI works. Automatic AI replies are not implemented yet. (Don't worry, the AI is busy thinking up the perfect witty response). See [TODO.md](TODO.md)
> for the roadmap.

## Goal

The first milestone is to send a stored message from a human to one AI
participant, run one workflow explicitly, and save and display the AI's reply.
# (In short: make the AI say something back.)

## Project layout

```text
luma.slnx                 Solution file
src/Luma/                 CLI application (System.CommandLine + Elsa + EF Core)
  Commands/               serve, participants, conversations, and messages commands
  Entities/               Participant, Conversation, and Message models
  Data/                   LumaDbContext, entity configuration, and migrations
  Activities/             Elsa activities, including the Ollama text generator
  Workflows/              Elsa workflow definitions
  Common/                 Shared message, recipient, and history records
src/Luma.Api/             ASP.NET Core API (currently a "Hello World" placeholder)
TODO.md                   Implementation plan and checklist
```

## Requirements

- [.NET SDK 11](https://dotnet.microsoft.com/) (`net11.0`)
- [Ollama](https://ollama.com) running at `http://localhost:11434`, with the
  models you intend to use installed

## Building

```bash
dotnet build luma.slnx
```

## Configuration

Settings are currently constants in `src/Luma/Program.cs`:

| Setting        | Default                         |
|----------------|---------------------------------|
| SQLite database | `Data Source=D:\temp\luma.db`  |
| Ollama URL      | `http://localhost:11434`       |
| Ollama timeout  | 5 minutes                      |

Move these into configuration as planned in `TODO.md`. The CLI does not apply
migrations at startup, so apply them to the database before first use (for
example with `dotnet ef database update` from `src/Luma`, if the EF Core tools
are installed).

## Usage

Run the CLI from `src/Luma` with `dotnet run -- <command>`.

### Local server

Run `dotnet run -- serve` to start `Luma.Api` at `http://localhost:5143`.
Use `dotnet run -- serve --port 8080` to choose another port. The server
runs in the foreground until you press Ctrl+C. Open `/` in a browser to
check that it returns `Hello World!`. The data commands are still CLI-only.

### Data commands

```bash
# Participants: AI participants require --model; human participants must not have one
dotnet run -- participants create "Ada" ada@example.com --kind AI --model my-ada-model
dotnet run -- participants create "Bas" bas@example.com --kind Human
dotnet run -- participants list
dotnet run -- participants get <participant-id>

# Conversations
dotnet run -- conversations create "Greetings"
dotnet run -- conversations list
dotnet run -- conversations get <conversation-id>

# Messages
dotnet run -- messages create <conversation-id> <from-id> <to-id> --body "Hello"
dotnet run -- messages create <conversation-id> <from-id> <to-id> --body "Hi" --reply-to <message-id>
dotnet run -- messages list
dotnet run -- messages get <message-id>
```

IDs are [TypeIds](https://github.com/jetify-com/typeid) (prefixed UUIDs), for
example `participant_...`.

### Preview a conversation

Run `dotnet run -- test-load <message-id>` for a message addressed to an
AI. The [Chapter 4 workflow](004.md) prints the recipient, model, and
history through that message. Ollama can stay stopped.

[Chapter 5](005.md) shows how to turn that history into a read-only chat
preview. The planned `messages reply` command will use OllamaSharp through
`Microsoft.Extensions.AI.IChatClient`, rebuilding each turn from SQLite.
The character's personality stays in its Ollama Modelfile. Luma supplies
conversation context in the first user message and sends no system message.

## Data model

- **Participant**: name, address (unique), kind (`Human` or `AI`), and an
  optional Ollama model name.
- **Conversation**: subject and creation time.
- **Message**: conversation, sender, recipient, optional reply-to message,
  body, processing status (`Pending`, `Processing`, `Completed`, `Failed`), and
  UTC creation time.

## License

MIT. See [LICENSE](LICENSE).

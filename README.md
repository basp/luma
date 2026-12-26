# Luma

Luma is a local creative simulator in which human and AI participants exchange
messages. Conversations are stored in SQLite, and each AI participant replies
through a local [Ollama](https://ollama.com) model. An AI participant's
personality comes from its custom Ollama model, so each participant is defined
by the model name it is configured with.

> **Status:** `messages reply <message-id>` generates and saves one AI reply
> per invocation. There is no background inbox processor. See [TODO.md](TODO.md)
> for verification plans and later milestones.

## Goal

The first milestone is implemented: store a human's message, run an Elsa
workflow explicitly, then read back and display the AI's saved reply.
Two AI participants can also take turns under manual control.

## Project layout

```text
luma.slnx                 Solution file
src/Luma/                 CLI application (System.CommandLine + Elsa + EF Core)
  Commands/               serve, participants, conversations, and messages commands
  Entities/               Participant, Conversation, and Message models
  Data/                   LumaDbContext, entity configuration, and migrations
  Activities/             Elsa activities, including the Ollama text generator
  Workflows/              Elsa workflow definitions
  Common/                 Message, recipient, history, and generated reply records
  Luma-Ada.Modelfile      Example Ollama character
src/Luma.Api/             ASP.NET Core API (currently a "Hello World" placeholder)
booklet/                  Step-by-step Elsa tutorial
TODO.md                   Implementation plan and checklist
```

## Requirements

- [.NET SDK 11](https://dotnet.microsoft.com/) (`net11.0`)
- EF Core 11 CLI tools (`dotnet ef`) to apply the database migration
- For replies: [Ollama](https://ollama.com) running at `http://localhost:11434`
  with the recipient's model installed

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

The CLI does not apply migrations at startup. Check the database path and
make sure its parent directory exists and is writable. For a fresh database,
run `dotnet ef database update` from `src/Luma`. For an existing database,
check the [migration notes](TODO.md#foundation-and-verification) first.

## Usage

Run the CLI from `src/Luma` with `dotnet run -- <command>`. Replace angle-bracket
placeholders with the IDs printed by the corresponding `create` commands.

### Generate one reply

With Ollama running, create the example model from the bundled
[Modelfile](src/Luma/Luma-Ada.Modelfile) and start a fresh conversation:

```bash
ollama pull gemma4:e4b
ollama create luma-ada-station -f Luma-Ada.Modelfile
dotnet run -- participants create "Ada" ada.station@example.com --kind AI --model luma-ada-station
dotnet run -- participants create "Bas" bas@example.com --kind Human
dotnet run -- conversations create "Lost property"
dotnet run -- messages create <conversation-id> <bas-id> <ada-id> --body "I left my violin on the train. Where can I collect it?"
dotnet run -- messages reply <message-id>
```

The last command prints `REPLY ID`, the sender's name and the saved body.
Use `messages get <reply-id>` to check `REPLY-TO` and `messages list` to
see statuses and both addresses in creation order.

### Local server

Run `dotnet run -- serve` to start `Luma.Api` at `http://localhost:5143`.
Use `dotnet run -- serve --port 8080` to choose another port. The server
runs in the foreground until you press Ctrl+C. Open `/` in a browser to
check that it returns `Hello World!`. The data commands are still CLI-only.

### Data commands

```bash
# Participants: --kind is required; --model is required for AI and ignored for humans
dotnet run -- participants create <name> <address> --kind AI --model <model-name>
dotnet run -- participants create <name> <address> --kind Human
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
dotnet run -- messages reply <message-id>
```

IDs are [TypeIds](https://github.com/jetify-com/typeid) (prefixed UUIDs), for
example `participant_...`.

### How replies work

`messages reply` requires a nonblank message addressed to an AI. The workflow
claims it by changing `Pending` to `Processing`. It reads the conversation
in creation time and ID order through the selected message, including that
message once. Keep each conversation between two distinct participants:
the prompt builder rejects self-messages and third parties in this history.

The character's lines become assistant messages. The first user message
includes the subject and names. Luma sends no system message, leaving the
personality to the Ollama Modelfile.

The workflow saves the answer and completes the original in one transaction.
Messages to humans start `Completed`; messages to AI start `Pending`. For
an AI-to-AI exchange, pass the new reply ID to `messages reply` to continue.

Only `Pending` messages can be claimed. A workflow fault after a claim can
leave the message `Failed`. After an interruption, check `messages get` and
`messages list`: the message may still be `Processing` or the reply may
already have been saved. There is no retry or reset command.

### Follow the tutorial

The [booklet](booklet/INTRO.md) builds the workflow in stages. `test-load`,
`test-claim` and `test-reply` are temporary tutorial commands. For the current
CLI, see [Chapter 9](booklet/009.md#step-5--collect-the-violin).

## Data model

- **Participant**: name, address (unique), kind (`Human` or `AI`), and an
  optional Ollama model name.
- **Conversation**: subject and creation time.
- **Message**: conversation, sender, recipient, optional reply-to message,
  body, processing status (`Pending`, `Processing`, `Completed`, `Failed`), and
  UTC creation time.

## License

MIT. See [LICENSE](LICENSE).

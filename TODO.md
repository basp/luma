# Luma: next steps

## Goal

Build a local creative simulator where human and AI participants exchange messages.
SQLite stores participants, conversations, and messages; Elsa coordinates each reply.
Each AI participant selects its personality through its custom Ollama model name.

**First milestone (implemented):** send a stored message from a human to one AI participant, run
one workflow explicitly, and save and display the AI's reply.

## Current status — 2026-12-26

**Next: [Verify the first complete turn](#7-verify-the-first-complete-turn).**
The solution builds cleanly. There is no automated test project yet.
Start with an isolated SQLite database and a deterministic `IChatClient`.

| Area | Available today | Still open |
|---|---|---|
| CLI | Create, list and inspect participants, conversations and messages. `messages reply <message-id>` runs one Elsa workflow, verifies the saved reply and prints its ID, sender and body. | Automated end-to-end coverage and consistent diagnostics. |
| Conversations | Human-to-AI and manually advanced AI-to-AI turns. History includes both participants' messages through the selected ID in chronological order. | Background inbox processing, group conversations and separate branch histories. |
| Recovery | Inspect statuses with `messages list` and reply links with `messages get`. A fault after a claim can mark the message `Failed`. | Explicit recovery for `Failed` and stranded `Processing` messages. |
| HTTP API | `serve` starts [Luma.Api](src/Luma.Api/Program.cs). `GET /` returns `Hello World!`. | All data operations remain CLI-only. |

### Documentation and walkthroughs

- [x] [README](README.md) covers setup, configuration and the current commands.
- [x] The [nine-chapter booklet](booklet/INTRO.md) builds the Elsa workflow
  through [the final CLI](booklet/009.md). Temporary preview commands are retired.
- [x] [The train that arrived twice](TUTORIAL.md) walks through the finished
  CLI, history cutoffs, reply links and AI-to-AI turns with PowerShell and SQLite.
- [x] Parsed all 22 PowerShell blocks and checked the history, ledger and
  playbill queries against sample rows in an in-memory SQLite database.
- [ ] Run the full tutorial against a development database and live Ollama.

<a id="final-foundation-review--2026-12-25"></a>

## Foundation and verification

- [x] `dotnet build luma.slnx --no-restore` passes with 0 warnings and 0 errors
  (rechecked 2026-12-26).
- [x] Participant creation accepts a human without a model and stores a null model.
- [x] Participant creation checks for a nonblank AI model and rejects unsupported kinds.
- [x] Message creation checks that the reply target exists and belongs to the same conversation.
- [x] Validation handlers return failure codes; `Program.cs` forwards the CLI exit code.
- [x] Entity timestamps and creation sites use UTC `DateTime`; EF restores UTC kind on reads.
- [x] The new initial migration contains `DateTime` timestamps and a unique address index.
- [x] Ollama generation receives the workflow cancellation token.
- [x] [Chapter 1](booklet/001.md) records `20261225185513_InitialCreate` as applied
  to the development database at `D:\temp\luma.db`.
- [x] Confirmed the root and `messages` help output. A malformed reply ID,
  missing AI model option and unsupported participant kind each returned exit code 1.
- [ ] Smoke-test missing recipients, missing and cross-conversation reply targets,
  UTC timestamp round-tripping and duplicate addresses against isolated SQLite.

Implementation checks below reflect source review. Verify each local database
with `dotnet ef migrations list` from `src/Luma` before applying migrations.
The replacement initial migration is for a fresh database; an older database needs
an explicit migration/reset decision before applying it.

## 1. Define the workflow contract

- [x] Implement `src/Luma/Workflows/ReplyToMessage.cs` as an Elsa `WorkflowBase`.
- [x] Accept `IncomingMessageId` as a `TypeId<Message>` and declare a
  `ReplyMessageId` output of the same type.
- [x] Publish `ClaimMessage.Claimed` after a successful claim and `ReplyMessageId`
  after the transaction commits. Keep previews out of the final workflow outputs.
- [x] Start with two-party conversations and one generated reply per invocation.
- [x] Define `src/Luma/Common/IncomingMessage.cs` with message, conversation,
  sender/recipient IDs, subject, body, and creation time. Recipient display/model
  information is separately represented by `ResolvedRecipient`.
- [x] Pass snapshots between the three read activities using Elsa `Sequence`
  variables. Each activity resolves `LumaDbContext` from the execution context
  and uses a no-tracking query.
- [x] Reload the original message for saving and use conditional status updates.

Flow for one complete turn:

```text
Incoming message ID
    -> LoadIncomingMessage
    -> ResolveRecipient
    -> ClaimMessage
    -> LoadConversationHistory
    -> BuildPrompt
    -> GenerateReply
    -> SaveReply
    -> Saved reply ID
```

Declare Elsa variables on the enclosing `Sequence`, bind activity outputs to those
variables, and read their values at execution time when supplying later inputs.
Use `CodeActivity<T>` for steps returning a result.

## 2. Load, validate, and claim one message

- [x] Implement `Activities/LoadIncomingMessage.cs` with a typed message-ID input
  and an incoming-message snapshot output. It reports a missing message clearly.
- [x] Implement `Activities/ResolveRecipient.cs`. It resolves by recipient ID,
  requires `Kind == AI` and a nonblank custom model name, and rejects humans.
- [x] Reject blank incoming text before claiming the message.
- [x] Claim only a `Pending` message by conditionally changing it to `Processing`.
  Check that exactly one row changed, so two command invocations cannot both
  claim the same message. Commit this short operation before calling Ollama.
- [x] `ClaimMessage` rejects `Processing`, `Completed` and `Failed` messages.
  Recipient validation runs first, so messages to humans never reach the claim.

## 3. Build the character's context

- [x] Define `HistoryEntry` with message ID, creation time, sender name, and body.
- [x] Implement `LoadConversationHistory` to stream the selected conversation
  in `CreatedAt`, then `Id` order. Return `HistoryEntry[]` immediately after
  including the incoming message. Fail if the query never reaches that ID.
- [ ] Automate the [Chapter 4 checks](booklet/004.md#step-5--go-back-to-the-first-message)
  against SQLite. Verify the first and last message cutoffs, exclusion of other
  conversations, rejection of a human recipient, and ordering for tied timestamps.
- [x] Project `SenderId` and `RecipientId` into `HistoryEntry`. Reject rows
  outside the two participants in the selected history.
- [x] Implement `BuildPrompt` as a deterministic `CodeActivity<ChatMessage[]>`.
  Map the character's lines to `Assistant` and the other participant's to
  `User`. Include each row once, in order, through the incoming message.
- [x] Prefix the first user message with the subject, character name, original
  sender's name, and a request for only the next reply body. Keep routing in C#.

SQLite supplies the history for each invocation. The custom Ollama Modelfile
supplies the entire personality. Omit system messages and system instructions
from the request to preserve the model's `SYSTEM` instruction.

## 4. Generate the reply

- [x] Implement `Activities/GenerateOllamaText.cs` and
  `GenerateOllamaTextResult` (`Text` and `Duration`); the activity passes its
  cancellation token to Ollama. The generator is registered with Elsa.
- [x] Keep `GenerateOllamaText` as a standalone example. Register OllamaSharp's
  `OllamaApiClient` as `Microsoft.Extensions.AI.IChatClient` using the existing
  named HTTP client. Retain `IOllamaApiClient` for the example.
- [x] Implement `GenerateReply` using `GetResponseAsync` with the `ChatMessage[]`,
  per-request `ChatOptions.ModelId` from the recipient, and Elsa's cancellation
  token. Return the complete text and duration. Defer streaming until needed.
- [x] Reject an empty or whitespace-only generated reply before saving it.
- [x] Pass the workflow cancellation token to all three database reads.
- [x] Pass it to the claim and persistence operations as well.

## 5. Persist the reply and finish processing

- [x] Implement `Activities/SaveReply.cs` with the original message ID and generated
  text as inputs, returning the new reply ID.
- [x] Reload the original message and check that it is still `Processing`.
- [x] Create the reply with:
  - `ConversationId` = original conversation ID.
  - `SenderId` = original recipient ID.
  - `RecipientId` = original sender ID.
  - `ReplyToId` = original message ID.
  - `Body` = generated text.
  - `CreatedAt` = `DateTime.UtcNow`.
- [x] Use `Message.InitialStatus` in `messages create` and `SaveReply`. Messages
  addressed to AI start `Pending`; messages to humans start `Completed`.
- [x] Wrap the conditional update to `Completed` and the reply insert in one
  explicit database transaction. Keep Ollama work outside the transaction.
- [x] Print workflow incidents. When Elsa returns `Faulted` and this run claimed
  the message, try to change `Processing` to `Failed` with a five-second timeout.
- [ ] Define recovery for cancellation or a process crash that leaves `Processing`
  behind. Start with explicit operator recovery; do not silently regenerate it.

## 6. Expose one turn through the CLI

- [x] Register [Reply.cs](src/Luma/Commands/Messages/Reply.cs) in `Program.cs`
  and `Commands/Messages/Main.cs` as `messages reply <message-id>`.
- [x] Register all seven activities and run `ReplyToMessage` through `IWorkflowRunner`.
- [x] Require `Finished`, a claim and a typed reply ID. Reload the saved reply
  and verify its parent, completed original, conversation, routing and nonblank body.
- [x] Print the saved reply ID, sender name and body after successful execution.
- [x] Return nonzero for invalid input, an ineligible message, or workflow failure.
- [x] Pass CLI cancellation to the runner and final read.
- [x] Show ID, status, sender and recipient addresses, and body in `messages list`,
  ordered by `CreatedAt` then `Id`. Show status and reply target in `messages get`.

Each invocation advances exactly one turn. An AI-to-AI reply is saved as another
pending message and can be selected explicitly for the next turn.

## 7. Verify the first complete turn

### Automated checks

- [ ] Add a test project to `luma.slnx`. Apply the migration to an isolated
  SQLite database and inject a fake `IChatClient` that records requests and
  returns a fixed answer. Keep tests independent of `D:\temp\luma.db` and Ollama.
- [ ] Reproduce the [violin exercise](booklet/009.md#step-5--collect-the-violin):
  create a human, an AI and a conversation, store the question and run one turn.
- [ ] Verify exactly one reply exists, routing is reversed, `ReplyToId` and
  `ConversationId` match, and the original message is `Completed`.
- [ ] Verify human-target messages do not invoke Ollama.
- [ ] Inspect the fake client's model ID, ordered roles, and absence of system messages.
- [ ] Verify history ordering, timestamp UTC kind after reloading, and that the
  incoming message appears once in the prompt.
- [ ] Reproduce [the locker clue](TUTORIAL.md#3-the-clue-from-the-future):
  send two notes linked to the same parent before answering either. Verify
  the first prompt excludes the second note and the second prompt excludes
  the answer written after it.
- [ ] Re-run the same message and verify no duplicate reply is generated.
- [ ] Verify two attempts to claim the same pending message have only one winner.
- [ ] Exercise missing IDs, invalid models, empty generation, unavailable Ollama,
  cancellation, and a persistence failure. Confirm useful errors and no partial reply.
- [ ] Verify an AI-to-AI answer starts `Pending` and the user and assistant
  roles reverse when the next recipient takes a turn.

### Live smoke test

Use the [tutorial](TUTORIAL.md) with Ollama running. Record the model names,
message IDs and observed statuses so failures can be investigated.

- [ ] Run `messages reply <message-id>` with `luma-ada-station`. Check the
  saved body against the CLI output and look for Ada's Modelfile sign-off.
- [ ] Repeat the command on the original ID. Confirm a nonzero exit code
  and exactly one linked answer.
- [ ] [Advance the two AI characters](TUTORIAL.md#5-let-the-characters-take-over)
  one reply at a time. Confirm only the final message in that scene is pending.

## Later milestones

- [ ] Explore adding memories and relationships to the situation while preserving
  the Modelfile personality.
- [ ] Add bounded inbox processing: select pending messages addressed to AI,
  process sequentially first, and cap turns/messages per run.
- [ ] Add pause/resume controls and a way for the human participant to intervene.
- [ ] Add failure details, explicit retry/recovery commands, and processing timestamps.
- [ ] Define multi-party visibility and branching-conversation behavior.
- [ ] Bound prompt history to each model's context capacity; consider summaries.
- [ ] Move the SQLite path, Ollama URL, and timeout from constants into configuration.
- [ ] Improve CLI diagnostics for missing foreign keys, duplicate addresses, and
  malformed IDs; use stderr consistently for errors.
- [ ] Decide address normalization/case-sensitivity before supporting lookup by address.
- [ ] Build inbox/conversation views through `Luma.Api` once the CLI workflow is reliable.

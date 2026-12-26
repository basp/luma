# Luma: next steps

## Goal

Build a local creative simulator where human and AI participants exchange messages.
SQLite stores participants, conversations, and messages; Elsa coordinates each reply.
Each AI participant selects its personality through its custom Ollama model name.

**First milestone:** send a stored message from a human to one AI participant, run
one workflow explicitly, and save and display the AI's reply.

## Current status — 2026-12-26

The data-entry CLI and [Chapter 4](004.md) history preview are implemented.
`test-load <message-id>` runs `ReplyToMessage` and prints the AI recipient,
model, and ordered transcript through the selected message. The workflow stops
at this read-only preview. It does not claim the message, build a prompt, call
Ollama, or save a reply.

**Next: [Chapter 5 — Construct the prompt](005.md).** Implement `BuildPrompt` and inspect
its output using the [Chapter 4 sample conversation](004.md#prepare-a-conversation-you-can-check-by-hand).
Then add the message claim before history loading in Chapter 6.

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
- [ ] Confirm the new migration has been applied to the intended SQLite database.
- [ ] Smoke-test the CLI validation paths, UTC timestamp round-tripping, and address uniqueness.

The checked items reflect a source review and successful build. Database contents,
applied migrations, and live Ollama behavior were not verified in this review.
The replacement initial migration is for a fresh database; an older database needs
an explicit migration/reset decision before applying it.

## 1. Define the workflow contract

- [x] Implement `src/Luma/Workflows/ReplyToMessage.cs` as an Elsa `WorkflowBase`.
- [x] Accept `IncomingMessageId` as a `TypeId<Message>` and declare a
  `ReplyMessageId` output of the same type.
- [x] Publish `RecipientPreview` and `HistoryPreview` for the temporary CLI check.
- [ ] Populate `ReplyMessageId` after saving the reply so the CLI can retrieve it.
- [ ] Start with two-party conversations and one generated reply per invocation.
- [x] Define `src/Luma/Common/IncomingMessage.cs` with message, conversation,
  sender/recipient IDs, subject, body, and creation time. Recipient display/model
  information is separately represented by `ResolvedRecipient`.
- [x] Pass snapshots between the three read activities using Elsa `Sequence`
  variables. Each activity resolves `LumaDbContext` from the execution context
  and uses a no-tracking query.
- [ ] Reload entities for updates instead of relying on tracking across activities.

Target flow for one complete turn:

```text
Incoming message ID
    -> LoadIncomingMessage
    -> ResolveRecipient
    -> Claim message for processing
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
- [ ] Validate that the message has usable body content before calling Ollama.
- [ ] Claim only a `Pending` message by conditionally changing it to `Processing`.
  Check that exactly one row changed, so two command invocations cannot both
  claim the same message. Commit this short operation before calling Ollama.
- [ ] Reject an already-processing message. For an already-completed message,
  return a clear "already handled" outcome or its existing reply rather than
  generating another response.
- [ ] Keep retries of `Failed` messages explicit for the first version.

The claim can be a small dedicated activity. Keep recipient validation before it
so messages addressed to humans are not accidentally claimed.

## 3. Build the character's context

- [x] Define `HistoryEntry` with message ID, creation time, sender name, and body.
- [x] Implement `LoadConversationHistory` to stream the selected conversation
  in `CreatedAt`, then `Id` order. Return `HistoryEntry[]` immediately after
  including the incoming message. Fail if the query never reaches that ID.
- [ ] Run the [Chapter 4 checks](004.md#step-5--go-back-to-the-first-message)
  against SQLite. Verify the first and last message cutoffs, exclusion of other
  conversations, rejection of a human recipient, and ordering for tied timestamps.
- [ ] Project `SenderId` and `RecipientId` into `HistoryEntry`. Reject rows
  outside the two participants in the selected history.
- [ ] Implement `BuildPrompt` as a deterministic `CodeActivity<ChatMessage[]>`.
  Map the character's lines to `Assistant` and the other participant's to
  `User`. Include each row once, in order, through the incoming message.
- [ ] Prefix the first user message with the subject, character name, original
  sender's name, and a request for only the next reply body. Keep routing in C#.
- [ ] Publish `PromptPreview` and inspect the roles and text using `test-load`.

SQLite supplies the history for each invocation. The custom Ollama Modelfile
supplies the entire personality. Omit system messages and system instructions
from the request to preserve the model's `SYSTEM` instruction.

## 4. Generate the reply

- [x] Implement `Activities/GenerateOllamaText.cs` and
  `GenerateOllamaTextResult` (`Text` and `Duration`); the activity passes its
  cancellation token to Ollama. The generator is registered with Elsa.
- [ ] Keep `GenerateOllamaText` as a standalone example. Register OllamaSharp's
  `OllamaApiClient` as `Microsoft.Extensions.AI.IChatClient` using the existing
  named HTTP client. Retain `IOllamaApiClient` for the example.
- [ ] Implement `GenerateReply` using `GetResponseAsync` with the `ChatMessage[]`,
  per-request `ChatOptions.ModelId` from the recipient, and Elsa's cancellation
  token. Return the complete text and duration. Defer streaming until needed.
- [ ] Reject an empty or whitespace-only generated reply before saving it.
- [x] Pass the workflow cancellation token to all three database reads.
- [ ] Pass it to the claim and persistence operations as well.

## 5. Persist the reply and finish processing

- [ ] Implement `Activities/SaveReply.cs` with the original message ID and generated
  text as inputs, returning the new reply ID (currently a comment-only placeholder).
- [ ] Reload the original message and check that it is still `Processing`.
- [ ] Create the reply with:
  - `ConversationId` = original conversation ID.
  - `SenderId` = original recipient ID.
  - `RecipientId` = original sender ID.
  - `ReplyToId` = original message ID.
  - `Body` = generated text.
  - `CreatedAt` = `DateTime.UtcNow`.
- [ ] Define `Status` as automatic-reply processing state, separate from read/unread.
  Suggested policy: replies addressed to AI become `Pending`; messages addressed
  to humans become `Completed` because no automatic reply is required.
  Apply the same policy in `messages create`, which currently sets every
  message to `Pending`.
- [ ] Save the reply and change the original message to `Completed` in one
  database transaction. A single `SaveChangesAsync` can cover both tracked changes.
- [ ] Keep all Ollama work outside the database transaction.
- [ ] On generation/persistence failure, leave no partial reply and record a useful
  diagnostic. Mark a claimed message `Failed` where possible.
- [ ] Define recovery for cancellation or a process crash that leaves `Processing`
  behind. Start with explicit operator recovery; do not silently regenerate it.

Follow the `test-load` check for `WorkflowSubStatus.Finished`. Before reporting
success, also verify that `ReplyMessageId` identifies a persisted reply.

## 6. Expose one turn through the CLI

- [ ] Add `src/Luma/Commands/Messages/Reply.cs`, exposed as `messages reply <message-id>`.
- [ ] Register it in `Program.cs` and add it to `Commands/Messages/Main.cs`.
- [x] Register `LoadIncomingMessage`, `ResolveRecipient`, `LoadConversationHistory`,
  and `GenerateOllamaText` with Elsa.
- [x] Run `ReplyToMessage` through `IWorkflowRunner` from `test-load`. Check for
  `Finished`, a recipient preview, and nonempty history ending at the selected ID.
- [ ] Register the remaining activities as they are implemented and run the
  complete workflow from `messages reply`.
- [ ] Print the saved reply ID and body after successful execution.
- [ ] Return nonzero for invalid input, an ineligible message, or workflow failure.
- [ ] Wire CLI cancellation into workflow execution.
- [ ] Add status, sender, and recipient information to message listings so the
  pending/completed messages are easy to inspect. `messages list` currently prints
  only each message ID and body.
- [ ] Keep `test-load` read-only or retire it before adding writes to
  `ReplyToMessage`. `Program.cs` now runs that workflow directly; the older
  `TestLoadIncomingMessage` class is unused by this path.

Each invocation advances exactly one turn. An AI-to-AI reply is saved as another
pending message and can be selected explicitly for the next turn.

## 7. Verify the first complete turn

Use an isolated SQLite database for automated persistence checks and a deterministic
fake `IChatClient` for workflow tests. Use a live Ollama smoke test to check
that the custom model retains its Modelfile personality.

- [ ] Create a human, an AI with an installed custom model, and a conversation.
- [ ] Store a human-to-AI message and invoke `messages reply <message-id>`.
- [ ] Verify exactly one reply exists, routing is reversed, `ReplyToId` and
  `ConversationId` match, and the original message is `Completed`.
- [ ] Verify human-target messages do not invoke Ollama.
- [ ] Inspect the fake client's model ID, ordered roles, and absence of system messages.
- [ ] Verify history ordering, timestamp UTC kind after reloading, and that the
  incoming message appears once in the prompt.
- [ ] Re-run the same message and verify no duplicate reply is generated.
- [ ] Verify two attempts to claim the same pending message have only one winner.
- [ ] Exercise missing IDs, invalid models, empty generation, unavailable Ollama,
  cancellation, and a persistence failure. Confirm useful errors and no partial reply.
- [ ] Add a second AI and manually advance two turns to demonstrate AI-to-AI exchange.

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

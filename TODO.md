# Luma: next steps

## Goal

Build a local creative simulator where human and AI participants exchange messages.
SQLite stores participants, conversations, and messages; Elsa coordinates each reply.
Each AI participant selects its personality through its custom Ollama model name.

**First milestone:** send a stored message from a human to one AI participant, run
one workflow explicitly, and save and display the AI's reply.

## Final foundation review — 2026-12-25

- [x] `dotnet build luma.slnx --no-restore` passes with 0 warnings and 0 errors.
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

- [ ] Create `src/Luma/Workflows/ReplyToMessage.cs`, following the `WorkflowBase`
  structure in `Workflows/TestGenerateOllamaText.cs`.
- [ ] Accept one incoming message ID as workflow input.
- [ ] Return the saved reply ID as workflow output so the CLI can retrieve it.
- [ ] Start with two-party conversations and one generated reply per invocation.
- [ ] Define small data records for values passed between activities. Start with
  `src/Luma/Common/IncomingMessage.cs`, which currently contains only a namespace.
  Include the message ID, conversation ID, sender/recipient IDs, body, and timestamp;
  include or separately load the subject and participant display information.
- [ ] Pass IDs and data snapshots between activities. Resolve `LumaDbContext`
  through the execution context when accessing the database, and reload entities
  for updates rather than relying on tracking across activity boundaries.

Suggested flow:

```text
Incoming message ID
    -> LoadIncomingMessage
    -> ResolveRecipient
    -> Claim message for processing
    -> LoadConversationHistory
    -> BuildPrompt
    -> GenerateOllamaText
    -> SaveReply
    -> Saved reply ID
```

Declare Elsa variables on the enclosing `Sequence`, bind activity outputs to those
variables, and read their values at execution time when supplying later inputs.
Use `CodeActivity<T>` for steps returning a result.

## 2. Load, validate, and claim one message

- [ ] Implement `Activities/LoadIncomingMessage.cs` with a typed message-ID input
  and an incoming-message snapshot output. Report a missing message clearly.
- [ ] Implement `Activities/ResolveRecipient.cs`. Resolve the recipient by
  `RecipientId`, require `Kind == AI`, and require a nonblank custom model name.
  A human recipient must not trigger generation.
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

- [ ] Implement `Activities/LoadConversationHistory.cs`.
  Load only the relevant conversation and order by `CreatedAt`, with `Id` as a
  deterministic tie-breaker. Verify the query against SQLite.
- [ ] Define history as the conversation up to the incoming message in that order.
  Include the incoming message exactly once and exclude later replies when
  handling an older message.
- [ ] For the first milestone, keep each conversation between the same two
  participants. Define visibility rules before introducing multi-party threads.
- [ ] Implement `Activities/BuildPrompt.cs` as a deterministic string-building step.
  Include the subject, responding character, original sender, and ordered transcript.
- [ ] Ask the model to write only the next reply body, in character, addressed to
  the original sender. Application code supplies IDs and routing information.
- [ ] Inspect a generated prompt before connecting this step to Ollama.

The Modelfile provides the personality. The prompt provides the current situation
and conversation history; independent generation requests do not remember earlier calls.

## 4. Generate the reply

- [ ] Reuse `Activities/GenerateOllamaText.cs`.
  Bind its `Model` input to the resolved participant's model and its `Prompt`
  input to `BuildPrompt`'s output.
- [ ] Consume the existing `GenerateOllamaTextResult.Text` and `.Duration`.
- [ ] Reject an empty or whitespace-only generated reply before saving it.
- [ ] Decide whether `Activities/GenerateReply.cs` has a distinct responsibility.
  The current placeholder is not needed to duplicate the existing Ollama call.
- [ ] Pass cancellation tokens to the new EF async calls as well.

## 5. Persist the reply and finish processing

- [ ] Implement `Activities/SaveReply.cs` with the original message ID and generated
  text as inputs, returning the new reply ID.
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
  Apply the same policy in CLI message creation.
- [ ] Save the reply and change the original message to `Completed` in one
  database transaction. A single `SaveChangesAsync` can cover both tracked changes.
- [ ] Keep all Ollama work outside the database transaction.
- [ ] On generation/persistence failure, leave no partial reply and record a useful
  diagnostic. Mark a claimed message `Failed` where possible.
- [ ] Define recovery for cancellation or a process crash that leaves `Processing`
  behind. Start with explicit operator recovery; do not silently regenerate it.

For fault handling, verify how Elsa 3.11 reports faults through `IWorkflowRunner`.
A returned runner call does not by itself prove the workflow succeeded: inspect
the execution result/state and ensure a persisted reply exists before reporting success.

## 6. Expose one turn through the CLI

- [ ] Add `src/Luma/Commands/Messages/Reply.cs`, exposed as `messages reply <message-id>`.
- [ ] Register it in `Program.cs` and add it to `Commands/Messages/Main.cs`.
- [ ] Register the implemented custom activities with Elsa.
- [ ] Run `ReplyToMessage` through `IWorkflowRunner`, supplying the selected message ID.
- [ ] Print the saved reply ID and body after successful execution.
- [ ] Return nonzero for invalid input, an ineligible message, or workflow failure.
- [ ] Wire CLI cancellation into workflow execution.
- [ ] Add status, sender, and recipient information to message listings so the
  pending/completed messages are easy to inspect.

Each invocation advances exactly one turn. An AI-to-AI reply is saved as another
pending message and can be selected explicitly for the next turn.

## 7. Verify the first complete turn

Use an isolated SQLite database for automated persistence checks and a deterministic
fake generation dependency for workflow tests. Reserve live Ollama for a manual smoke test.

- [ ] Create a human, an AI with an installed custom model, and a conversation.
- [ ] Store a human-to-AI message and invoke `messages reply <message-id>`.
- [ ] Verify exactly one reply exists, routing is reversed, `ReplyToId` and
  `ConversationId` match, and the original message is `Completed`.
- [ ] Verify human-target messages do not invoke Ollama.
- [ ] Verify history ordering, timestamp UTC kind after reloading, and that the
  incoming message appears once in the prompt.
- [ ] Re-run the same message and verify no duplicate reply is generated.
- [ ] Verify two attempts to claim the same pending message have only one winner.
- [ ] Exercise missing IDs, invalid models, empty generation, unavailable Ollama,
  cancellation, and a persistence failure. Confirm useful errors and no partial reply.
- [ ] Add a second AI and manually advance two turns to demonstrate AI-to-AI exchange.

## Later milestones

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

**Start here:** define the incoming-message record, implement `LoadIncomingMessage`,
and run a small workflow that prints the loaded subject/body. Then add recipient
resolution and prompt construction before connecting generation and saving.

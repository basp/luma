# Luma: building an AI reply with Elsa Workflows

Bas has left his violin on the train. He writes to Ada, a railway guard:
“Where can I collect it?”

By the end of this booklet, you'll be able to give Luma the ID of Bas's
message and run one command:

```powershell
dotnet run -- messages reply <message-id>
```

Luma will find Ada, read the conversation, ask her Ollama model for an
answer and save it in SQLite. Run the same command again and Luma will
tell you the question has already been handled. How does it know?

Over nine chapters, you'll build the Elsa workflow that makes those
decisions. You'll follow a message through the debugger and use the CLI
to check what changed in the database at each step.

## How to follow along

- **Build it yourself:** Start with [Chapter 1](001.md) in a separate working
  copy at revision `01fb6f3`. Each chapter names its starting revision so
  you can also join partway through. Use a development database: from
  Chapter 6 onward, the exercises change message status.
- **Explore the finished project:** Follow the [README setup](../README.md#requirements)
  and [generate one reply](../README.md#generate-one-reply). Then open
  [ReplyToMessage.cs](../src/Luma/Workflows/ReplyToMessage.cs) and use the
  chapter guide below to find the activity you're curious about.

The exercises use PowerShell and the .NET 11 SDK. You can leave Ollama
stopped until Chapter 7. The HTTP API can stay stopped throughout.
`test-load`, `test-claim` and `test-reply` are temporary commands you'll
encounter while building the workflow. Chapter 9 retires the last of them.

## Chapter guide

### Chapters 1–3: Find the message and its recipient

1. **[Load a stored message with Elsa Workflows](001.md)**  
   Build your first activity and run it twice. Learn when Elsa builds
   a workflow, when it reads SQLite and how a variable carries the result
   to the next activity.
2. **[Find the character](002.md)**  
   Follow the recipient ID to Ada's participant record and find her model.
   Reverse the message to see where the workflow stops when Bas is the recipient.
3. **[Define the workflow contract](003.md)**  
   Give `ReplyToMessage` a named input and typed outputs. Let the CLI
   inspect the workflow result and decide what to print.

### Chapters 4–6: Prepare a turn

4. **[Understand the conversation](004.md)**  
   Load the messages that give “Can we make it ten instead?” its meaning.
   Select an earlier message and check that Ada can't see what came later.
5. **[Construct the prompt](005.md)**  
   Map each line to a user or assistant message. Add the subject and names
   once, then inspect the prompt to see how Ada can tell who suggested nine.
6. **[Protect message processing](006.md)**  
   Try to answer the same question twice. Use a conditional database update
   to let one run claim it, then see how that run handles a fault. In the
   finished workflow, the claim comes **before** the history query.

### Chapters 7–9: Generate, save and display the answer

7. **[Give the character a voice](007.md)**  
   Call Ollama through `IChatClient`. Give Ada a platform number in the
   conversation and a favourite phrase in her Modelfile. Look for both
   in her reply, then try a missing model.
8. **[Save the reply](008.md)**  
   Save Ada's answer and complete Bas's question in one transaction.
   Interrupt the save to test rollback, then check that a saved answer
   appears in the next prompt.
9. **[Complete the CLI](009.md)**  
   Put the workflow behind `messages reply`, collect the violin and try
   answering the same question again. Introduce a second AI and use
   `messages list` to see whose turn it is after each command.

## Inside each chapter

Each chapter starts with the code and sample data you'll need, then poses
a question about the workflow. **Build the exercise** walks you through
the changes. **Explore the workflow in the debugger** gives you breakpoints,
experiments and a checklist. **What comes next** introduces the problem
you'll tackle in the following chapter.

After Chapter 9, the [verification plan](../TODO.md#7-verify-the-first-complete-turn)
shows how to turn the manual checks into repeatable tests with an isolated
SQLite database and a chat client that always gives the same answer.

# Luma after dark: The train that arrived twice

At 23:17, the last train rolls into Bellweather. A passenger hands you a
brass key and disappears into the fog.

At 23:24, **the same train rolls in again**.

You're Kit, the night clerk. Ada is the guard. Somewhere on the second
train is a passenger who knows what the key opens. You have a PowerShell
window, a local language model and the considerable advantage of being
able to read everybody's mail.

Tonight you'll play three parts:

| Your hat | Your assignment |
|---|---|
| Night clerk | Write to Ada, get a saved reply and try to get a second one from the same ticket. |
| Detective | Slip a clue into the record. Use SQLite to prove exactly when Ada could have seen it. |
| Director | Give two AI participants a scene and decide when to call curtain. |

This tour uses the finished CLI. Keep one **PowerShell 7** session open and
run the blocks in order. The commands write real records to your local
Luma database. All our direct SQLite queries open it read-only.

## 1. Open the station

Start at the repository root on Windows. You'll need the [.NET 11 SDK](https://dotnet.microsoft.com/download),
[EF Core 11 tools](https://learn.microsoft.com/ef/core/cli/dotnet),
[Ollama](https://ollama.com/download) and, for the detective work, the
[`sqlite3` shell](https://sqlite.org/download.html) on your `PATH`.

```powershell
dotnet --list-sdks
dotnet ef --version
Get-Command ollama, sqlite3
dotnet build .\luma.slnx
Set-Location .\src\Luma
dotnet run --no-build -- --help
```

The first `--` hands the remaining arguments to Luma. We'll use
`--no-build` throughout since we've already built the solution.

### Check the ledger before writing in it

[Program.cs](src/Luma/Program.cs) fixes the database location at
`D:\temp\luma.db`. You'll need a writable `D:` drive. `$db` below tells
**sqlite3** where to look; changing it won't redirect Luma.

```powershell
$db = 'D:\temp\luma.db'
New-Item -ItemType Directory -Force (Split-Path $db) | Out-Null
Test-Path $db
dotnet ef migrations list
```

- **Fresh database** (`Test-Path` returned `False`): run the update below.
  Luma doesn't migrate the database on startup.
- **Existing development database** with `20261225185513_InitialCreate`
  already applied: skip the update if you're happy to add fictional mail.
- **Older, unfamiliar or valuable database:** stop here. Check the
  [migration notes](TODO.md#foundation-and-verification) and back it up
  before deciding how to proceed. The current initial migration targets a
  fresh database.

```powershell
# Fresh database only
dotnet ef database update
```

Take a peek at the furniture:

```powershell
sqlite3 -readonly $db '.tables'
sqlite3 -readonly $db '.schema messages'
```

Find the foreign key that points from `messages` back to **itself**.
That's `reply_to_id`. Keep an eye on it. Later we'll catch it telling a
different story from the clock.

### Give Ada her voice

Start the Ollama desktop app, or run `ollama serve` in a second terminal
if there's no server running. Back in the first window:

```powershell
Invoke-RestMethod http://localhost:11434/api/version
Get-Content .\Luma-Ada.Modelfile
ollama pull gemma4:e4b
ollama create luma-ada-station -f .\Luma-Ada.Modelfile
ollama list
```

The pull can take a while. The create step defines a local model under
`luma-ada-station`; use a different name here and below if you already
have a custom model you want to keep under that name.

The [Modelfile](src/Luma/Luma-Ada.Modelfile) gives Ada a job, a tone and
a very particular sign-off. Look for **“Mind the gap!”** on a line of its
own. That's a request to the model. Luma saves whatever nonblank answer
it gets, so your dialogue may differ wildly from mine.

## 2. Work the night desk

Every participant, conversation and message gets a typed ID. You can
copy these by hand, or let PowerShell catch them as they fly past.
Paste this little helper once. It prints the CLI output and returns just
the ID for use in your next command.

```powershell
function Invoke-LumaId {
    $lines = dotnet run --no-build -- @args
    $code = $LASTEXITCODE
    $lines | Out-Host
    if ($code -ne 0) { throw "Luma exited with code $code. Inspect the output above." }
    foreach ($line in $lines) {
        if ($line -match '^(?:Created (?:Participant|Conversation|Message)|REPLY ID\s*:)\s+(\w+)') {
            return $Matches[1]
        }
    }
    throw 'No ID found. Check the list command before creating another record.'
}
```

For example, `Invoke-LumaId conversations create 'Night shift'` runs
`dotnet run --no-build -- conversations create 'Night shift'`. The helper
recognizes today's CLI output, including the period after a participant ID.
It lives only in this shell.

```powershell
$run = Get-Date -Format 'yyyyMMdd-HHmmss'
$kit = Invoke-LumaId participants create Kit "kit.$run@example.com" --kind Human
$ada = Invoke-LumaId participants create Ada "ada.$run@example.com" --kind AI --model luma-ada-station
$case = Invoke-LumaId conversations create "The train that arrived twice ($run)"

dotnet run --no-build -- participants get $ada
dotnet run --no-build -- conversations get $case
```

Addresses must be unique, hence the timestamp. They're local identifiers;
no email goes out. The subject gives the scene a title. The first message
will establish who's in it. **Keep each scene to two distinct people.**
The prompt builder checks every line in the selected history for that pair.

### Send a message. Then do absolutely nothing.

```powershell
$opening = 'The 23:17 arrived again at 23:24. A passenger gave me a brass key stamped K-41. What should I check first?'
$first = Invoke-LumaId messages create $case $kit $ada --body $opening
dotnet run --no-build -- messages get $first
```

Read the envelope: Kit sent it, Ada received it, `REPLY-TO` is empty,
and `STATUS` is `Pending`. Go make tea. It'll still be pending when
you get back. There's no background inbox processor.

```powershell
$answer = Invoke-LumaId messages reply $first
dotnet run --no-build -- messages get $first
dotnet run --no-build -- messages get $answer
```

You just ran an Elsa workflow. Check three things:

1. Kit's original changed to `Completed`.
2. Ada's answer has its **own** ID. Its `REPLY-TO` is `$first`.
3. The addresses swapped. The new recipient is human, so the answer
   started life `Completed`. Kit gets to write the next line.

Now try to punch the same ticket twice. Use the raw command so you can
inspect the expected failure directly:

```powershell
dotnet run --no-build -- messages reply $first
$LASTEXITCODE
sqlite3 -readonly $db "SELECT count(*) FROM messages WHERE reply_to_id = '$first';"
```

Expect a nonzero exit code and **one** linked answer. Only a `Pending`
message can be claimed. The check happens in a conditional database
update, so even two processes racing for the same message can't both
win the claim.

## 3. The clue from the future

Here's a trick you can do with a simulator that lets you choose when
time advances. Send **two** notes before asking Ada to answer either.
Address both to Ada and link both to her first answer.

```powershell
$question = Invoke-LumaId messages create $case $kit $ada --reply-to $answer --body 'What was stamped on the key? Do we know the locker number yet?'
$clue = Invoke-LumaId messages create $case $kit $ada --reply-to $answer --body 'Found a luggage receipt: locker 806. What should we do with the key now?'
```

Before you run the next block, place your bets. Can Ada see `K-41`?
Can she see `806`? Will the second note still be waiting after she
answers the first?

```powershell
$early = Invoke-LumaId messages reply $question
dotnet run --no-build -- messages get $clue
```

The key stamp was in the opening message. The locker number arrived too
late for this turn. `$clue` is still `Pending`. If Ada guessed a number,
we need a better witness than Ada.

### Ask the clock

Paste this function to reconstruct the rows available to the workflow
for a particular message. Its argument is a Luma-generated message ID.
The SQL compares pairs of values: creation time first, then ID to break
ties. The `<=` includes the selected message itself.

```powershell
function Show-History([string]$id) {
    if ($id -notmatch '^\w+$') { throw 'Expected a Luma ID' }
    $sql = @"
SELECT CASE WHEN m.sender_id = target.recipient_id
            THEN 'assistant' ELSE 'user' END AS role,
       p.name AS speaker, m.body
FROM messages AS target
JOIN messages AS m ON m.conversation_id = target.conversation_id
JOIN participants AS p ON p.id = m.sender_id
WHERE target.id = '$id'
  AND (m.created_at, m.id) <= (target.created_at, target.id)
ORDER BY m.created_at, m.id;
"@
    sqlite3 -readonly -line $db $sql
}

Show-History $question
Show-History $clue
```

Count the lines of dialogue: **three**, then **four**. The second
history contains both of Kit's notes. Where's the answer you just
generated? It was saved *after* the locker clue. Even though you can
read that answer on screen, Ada won't see it when she replies to `$clue`.

```powershell
$late = Invoke-LumaId messages reply $clue
```

### Ask the family tree

Now give every message a short number in chronological order. Join the
numbered rows back to themselves to see which line each one answers.

```powershell
$ledger = @"
WITH scene AS (
    SELECT row_number() OVER (ORDER BY m.created_at, m.id) AS n,
           m.id, m.reply_to_id, p.name, m.status, m.body
    FROM messages AS m
    JOIN participants AS p ON p.id = m.sender_id
    WHERE m.conversation_id = '$case'
)
SELECT s.n, s.name, parent.n AS answers,
       CASE s.status WHEN 0 THEN 'Pending' WHEN 1 THEN 'Processing'
                     WHEN 2 THEN 'Completed' WHEN 3 THEN 'Failed' END AS status,
       substr(replace(s.body, char(10), ' '), 1, 42) AS opening
FROM scene AS s
LEFT JOIN scene AS parent ON parent.id = s.reply_to_id
ORDER BY s.n;
"@
sqlite3 -readonly -header -column $db $ledger
```

Your dialogue is original. The seating plan should look familiar:

```text
n  name  answers  status
1  Kit            Completed
2  Ada   1        Completed
3  Kit   2        Completed
4  Kit   2        Completed
5  Ada   3        Completed
6  Ada   4        Completed
```

Lines 3 and 4 are siblings. Line 6 answers line 4, yet its history
includes line 3 and excludes line 5. **`reply_to_id` records which
message you're answering. Conversation order determines what you know.**
For a natural back-and-forth, wait for a reply before sending the next
note. For two independent endings, start two conversations.

## 4. Step into the projection booth

`Show-History` reconstructed the dialogue. There's one more ingredient.
For `$question`, [BuildPrompt](src/Luma/Activities/BuildPrompt.cs) puts
this introduction at the top of the **first user message**, followed by
a blank line and Kit's original words:

```text
Subject: The train that arrived twice (your timestamp)
Reply as Ada to Kit.
Write only the body of your next reply.
```

It appears once. Ada's previous lines get the `assistant` role. Kit's
lines get `user`. Luma supplies no system message; the railway job and
sign-off live in Ollama. Try finding the introduction in the stored
opening body with `dotnet run --no-build -- messages get $first`.
The extra text exists only while assembling the prompt.

Want to follow one turn through the source? Open
[ReplyToMessage](src/Luma/Workflows/ReplyToMessage.cs) and start at the
`Sequence` near the bottom. Read upward to see how its variables connect
these activities:

| Stop | What to look for |
|---|---|
| [LoadIncomingMessage](src/Luma/Activities/LoadIncomingMessage.cs) → [ResolveRecipient](src/Luma/Activities/ResolveRecipient.cs) | The incoming ID leads to the subject, body, recipient and ultimately the model name. |
| [ClaimMessage](src/Luma/Activities/ClaimMessage.cs) | The winning update moves `Pending` to `Processing` before history is read. |
| [LoadConversationHistory](src/Luma/Activities/LoadConversationHistory.cs) → [BuildPrompt](src/Luma/Activities/BuildPrompt.cs) | Find the early return that kept locker 806 out of the first answer. Then find the check that rejects a third speaker. |
| [GenerateReply](src/Luma/Activities/GenerateReply.cs) | `IChatClient` sends the role-labelled messages to the chosen Ollama model. |
| [SaveReply](src/Luma/Activities/SaveReply.cs) | One transaction completes the incoming message and inserts the answer. Find the line where the original sender's kind decides the new status. |
| [CLI reply command](src/Luma/Commands/Messages/Reply.cs) | The workflow publishes the saved ID. The command reads the reply back from SQLite before printing it. |

That last status decision is our ticket to the next performance.

## 5. Let the characters take over

Cast the base model you already downloaded as Moss, the mysterious
passenger. Ada keeps her custom model. Moss gets a name and a situation
from the scene; the base model has no special passenger instructions.
Give them a fresh conversation so Kit stays out of their history.

```powershell
$moss = Invoke-LumaId participants create Moss "moss.$run@example.com" --kind AI --model gemma4:e4b
$carriage = Invoke-LumaId conversations create "A guard and a passenger meet on the second train ($run)"
$seed = Invoke-LumaId messages create $carriage $moss $ada --body 'Ada, I am the passenger who gave Kit the key. Locker 806 contains a timetable for tomorrow. Why is my name on every departure?'
```

You wrote the opening line **as Moss**. Creating a message never calls
the sender's model. Now let Ada improvise:

```powershell
$toMoss = Invoke-LumaId messages reply $seed
dotnet run --no-build -- messages get $toMoss
Show-History $toMoss
```

Ada's answer is `Pending`! Its recipient is another AI. Look at the
roles, too: from Moss's seat, the line you wrote as Moss is `assistant`
and Ada's line is `user`. The roles turn around with the chair.

```powershell
$toAda = Invoke-LumaId messages reply $toMoss
Show-History $toAda
$curtain = Invoke-LumaId messages reply $toAda
dotnet run --no-build -- messages get $curtain
```

Three model calls, four lines of dialogue, one pending invitation.
Leave the last line unanswered for a cliffhanger. Or pass `$curtain`
to `messages reply` and keep the **new** ID each time.

### Print the playbill

This query follows the two participant foreign keys separately. Notice
which model is queued for the next turn.

```powershell
$playbill = @"
SELECT sender.name AS speaker, m.body AS dialogue,
       CASE WHEN m.status = 0 THEN recipient.model END AS up_next
FROM messages AS m
JOIN participants AS sender ON sender.id = m.sender_id
JOIN participants AS recipient ON recipient.id = m.recipient_id
WHERE m.conversation_id = '$carriage'
ORDER BY m.created_at, m.id;
"@
sqlite3 -readonly -line $db $playbill
```

**Director's challenge:** stage the scene again with a new subject,
“The last rehearsal of a railway comedy”. Keep the participants and
`$seed`'s opening words the same. Which details survive the change of
genre? Run the original setup a second time too, to get a feel for how
much the model varies even with the same prompt.

## 6. When the lights flicker

PowerShell variables disappear when the window closes. The mail stays
in SQLite. From `src/Luma`, recover your bearings with:

```powershell
dotnet run --no-build -- participants list
dotnet run --no-build -- conversations list
dotnet run --no-build -- messages list
```

`messages list` spans conversations. Copy a full ID and inspect it with
`messages get` to confirm the subject and recipient before continuing:

```powershell
$ticket = Read-Host 'Paste a message ID'
dotnet run --no-build -- messages get $ticket
```

| What you see | What to do |
|---|---|
| `Pending` | Check the body is nonblank and the recipient is the AI you intend. Check `ollama list` and `http://localhost:11434/api/version` before calling `messages reply`. |
| `Processing` | A run claimed the message. Check whether it's still running. The configured Ollama HTTP timeout is five minutes. An interruption can leave the claim behind. |
| `Completed` | Check the recipient. Mail to humans starts here. For a processed AI turn, look for the saved answer before issuing any more commands. |
| `Failed` | A fault after the claim can leave this status. Read the error, check the model name and service, and correct the cause. There's no retry or reset command. Once you've checked for an existing answer, you can start a fresh scene. |

If the terminal closed just as Ada was answering, here's how to look
for a saved reply. Paste only the message ID at the prompt above.

```powershell
$db = 'D:\temp\luma.db'
if ($ticket -notmatch '^\w+$') { throw 'Expected a Luma ID' }
sqlite3 -readonly -line $db "SELECT id, body FROM messages WHERE reply_to_id = '$ticket' ORDER BY created_at, id;"
```

One last door in the station: `dotnet run --no-build -- serve` launches
the local API in the foreground. In another terminal try
`Invoke-RestMethod http://localhost:5143/`. Today's entire greeting is
`Hello World!`. Press Ctrl+C in the server window to close it. All the
mail handling you've explored lives in the CLI.

## Last train home

For the command reference, keep the [README](README.md#data-commands)
handy. To build the workflow piece by piece, open the
[nine-chapter Elsa booklet](booklet/INTRO.md). If you're still thinking
about that locker, go straight to [Chapter 4](booklet/004.md) and watch
the history stop in the debugger.

And if Moss ever tells you what happens at 23:31, save the message ID.

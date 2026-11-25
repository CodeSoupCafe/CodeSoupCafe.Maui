---
status: in-progress
created: 2026-11-25
priority: high
tags:
- sample
- a2ui
- ag-ui
- chat
- automation
depends_on:
- 011-a2ui-renderer-core-and-maui-host
- 014-showcase-sample
- 015-surface-commit-signal-and-snapshot
- 016-read-only-surfaces
created_at: 2026-11-25T17:38:12.722311200Z
updated_at: 2026-11-25T19:19:54.891156700Z
transitions:
- status: in-progress
  at: 2026-11-25T19:19:54.891156700Z
---
# Chat A2UI demo in the sample - scripted AG-UI chat, scenario files, deep links, Android flow

## Problem

The sample (spec 014) shows one A2UI surface per page. It does not show A2UI as a chat shows it: many answers, each with text and a surface below it, in one scrolling history. free-friend's chat works this way (free-friend specs 337, 339, 340, 347). No page lets the user check that behavior on a device. Each check also needs flyout taps and fixed sleeps, so it is slow to automate.

## Goal

A Chat page in `samples/AgentUI.Sample` that shows every chat A2UI behavior. A scripted AG-UI agent plays each scenario from a file. A picker, a Shell route, or an Android deep link opens a scenario. An Android flow runs every scenario and takes screenshots.

## Non-goals

- No new library control and no new library API (user decision, 2026-11-25). The page fakes the chat look with existing MAUI views and the existing `A2UISurfaceView`.
- No separate project. The page lives in the sample.
- No live model and no network. The scripted agent plays the agent side.
- No headless xUnit run of every scenario (not picked by the user).
- A gap the page finds in the library goes to the spec of that part.

## Design

### Page structure

```mermaid
flowchart TD
  P[ChatPage] --> H[Scenario picker and status line]
  P --> T[Transcript: ScrollView over VerticalStackLayout]
  P --> C[Composer: Next turn, Send, Reload history, Restart]
  T --> U[User bubble: Border + Label, right side]
  T --> A[Assistant bubble: Border + Label + A2UISurfaceView]
  T --> E[Edit bubble: user-marked, from a surface commit]
  A --> S[One shared A2UISession]
  S --> X[AGUIA2UITransport]
  X --> G[ChatScenarioAgent]
```

- One `A2UISession` for the whole chat, as in free-friend. Each assistant bubble binds `SurfaceId` to the surface of its answer. An answer with no surface shows text only.
- The page reads every AG-UI event the agent emits. `TEXT_MESSAGE_START` adds an assistant bubble. `TEXT_MESSAGE_CONTENT` appends the delta to its text. The page passes the same event to `AGUIA2UITransport.ReceiveAsync`, which applies the `a2ui-surface` snapshots and ignores the text.
- Each answer's surface is one activity id. A later snapshot on the same activity id adds operations to that earlier surface. This is how the agent edits an earlier answer by `surface_id`.
- A two-way edit raises `Surface.ValueCommitted` (spec 015). The page adds a user-marked edit bubble with the path and the new value.
- A `functionCall` action goes through an `IActionGate` that asks in a dialog on the main thread. The page reuses the dialog gate of the A2UI pages; it moves to `Showcase/` so both use one copy.
- **Reload history** saves each surface with `Surface.ToSnapshot()`, starts a new session, posts the snapshots, and sets every surface except the last one read-only (spec 016). This is the chat history reload.
- A status line shows the scenario, the turn, and a done marker (for example "tasks - turn 2 of 3 done"). Flows wait for this text, not for a sleep.
- Every button has an `AutomationId`. All page text is in `SampleStrings.resx`.
- No timers. The agent acts only when the user sends a turn, taps an action, or the renderer sends a message.

### Scenario files

One file per scenario in `Resources/Raw/chat/<id>.json`. They are read-only bundled scripts, as the A2UI page streams are; they are not app storage. The script text (user and agent messages) is part of the script, as in spec 014, so it stays in the file.

```json
{
  "id": "tasks",
  "title": "Packing list you can edit",
  "turns": [
    {
      "user": "Make me a packing list for a beach trip.",
      "answer": {
        "text": "Here is a list. Tick what you packed.",
        "surface": "packing",
        "building": true,
        "operations": [ { "version": "v1.0", "createSurface": { "surfaceId": "packing", "catalogId": "..." } } ]
      }
    }
  ],
  "onAction": {
    "addItem": { "text": "Added sunscreen.", "surface": "packing", "operations": [] }
  },
  "onRendererMessage": { "text": "The renderer reported {code}: {message}" }
}
```

- `building: true` sends a `status: building` snapshot before the painted one.
- `onAction` keys are action event names. The answer can target an earlier surface.
- `onRendererMessage` answers an error or a function result that arrives as `forwardedProps.a2ui`.

### Scenarios

| Id | Shows |
| --- | --- |
| `text-only` | A text answer with no surface. |
| `streaming-card` | Building status, the painted surface, then a longer snapshot of the same activity. |
| `tasks` | CheckBox and TextField edits add edit bubbles. A Button event gets a new agent turn that adds a row to the same surface. |
| `history` | Three turns, three surfaces, a long scroll. The last turn edits the first turn's surface. |
| `gated-function` | A `functionCall` action through the dialog gate. One tap allows, one denies. The agent answers both. |
| `renderer-error` | An unknown component and a bad envelope. The renderer sends the error back, and the agent answers with its code. |
| `restore` | Two turns with edits, then Reload history. Old turns are read-only. The last turn stays editable. |
| `library-catalog` | VectorCanvas with `zoomToFit` from the agent, Calendar, Chips, Slider, and a Modal from a bubble. |

### Opening a scenario

- **Picker.** A `Picker` on the page lists the scenario files. A choice restarts the chat with that scenario.
- **Shell route.** `//Chat?scenario=tasks`. The page reads the query through `IQueryAttributable`.
- **Android deep link.** `MainActivity` gets an intent filter for `agentui-sample://chat/<id>`. `OnCreate` and `OnNewIntent` pass the link to the app, which goes to the Shell route on the main thread. `adb shell am start -W -a android.intent.action.VIEW -d agentui-sample://chat/tasks com.codesoupcafe.agentui.sample` opens it with no flyout taps.

### Android flow

`android-flows/chat-a2ui.json`, named `chat-a2ui` in `.android-device.json`. For each scenario: a `shell` step with the deep link, a `wait` on the status line, taps on Next turn and the surface actions, a `wait` on each done marker, and a `shot`. The gate scenario taps Allow, then Deny. The restore scenario taps Reload history and takes a shot of the read-only turns.

## Slices

1. **Agent and format.** `ChatScenario` (load and parse one file) and `ChatScenarioAgent` (AG-UI events: run, text message, activity snapshots, answers to actions and renderer messages). Code-level tests for both.
2. **Chat page.** Bubbles, the shared session, composer, edit bubbles, the shared dialog gate, Reload history, status line, Shell route, flyout entry, strings.
3. **Scenario files.** The eight scenarios above.
4. **Deep link.** Intent filter and link handling in `MainActivity` and `App`.
5. **Android flow.** `chat-a2ui.json` and the `.android-device.json` entry.

## Test plan

- Code: `ChatScenarioTests` (every bundled file parses; ids are unique) and `ChatScenarioAgentTests` (event order for a turn, an action answer that targets an earlier activity, a renderer error answer). Filtered runs only. The test project links the agent and the files, as it does for `ScriptedAGUIAgent`.
- Device: the user runs the `chat-a2ui` flow and checks each screenshot.

## Open questions

- None now.

## Progress

- 2026-11-25: Spec created at the user's request ("demonstrate chat a2ui fully in the sample app with samples configurable for easy testing automated"). Board and search: no chat spec; spec 011 deferred the chat view to a later spec. User decisions: inside the sample, no new library control, fake chat look over existing `A2UISurfaceView`; scripted AG-UI agent; scenario files with a picker, Shell route and deep link, Android flow; cover core turns, edits and actions, gate, errors and restore, and the library catalog in chat.
- 2026-11-25: All five slices built ("build a2ui sample"). The user added: use free-friend's chat look, with mock controls outside A2UI. Device run and sample build: not done yet (the user builds and runs the flow).
  - **Files.** `samples/AgentUI.Sample/Chat/`: `ChatScenario.cs` (format, source-generated JSON, `BundledIds`), `ChatScenarioAgent.cs`, `ChatLink.cs` (deep link to Shell route), `ChatMessageViews.cs`, `ChatPage.cs`. The gate is now `Showcase/DialogActionGate.cs`; the Actions page and the chat page use it. Scenarios: `Resources/Raw/chat/*.json`. Flow: `android-flows/chat-a2ui.json`.
  - **free-friend look.** The user bubble is green on the right (`#DCF8C6` / `#005C4B`). The answer bubble is grey on the left (`#F0F0F0` / `#2A2A2A`) with `MarkdownLabel` text. The A2UI surface sits below the answer bubble, as in free-friend. Status lines use a spinner, then a check ("Building the card…", then "Card ready"; "Updated a card in an earlier answer"). The composer is an `Editor` with a blue `SvgButton` send button. Notes (reload, declined) are blue pills in the middle.
  - **Format additions.** `moreOperations` sends a second, longer snapshot of the same activity (`streaming-card`). `messages` sends A2UI envelopes as CUSTOM `a2ui` events (the `zoomToFit` call in `library-catalog`). `functionValue` is the `agentFunctionResponse` value when the answer is to an agent function. `onAction` keys are event names or agent function names. `onDeclined` answers a call the user declined at the gate. `{name}` in a text takes a value from the action context, the function arguments, or the renderer message (`{code}`, `{message}`, `{value}`, `{functionCallId}`). Operations with no `surface` fail the parse.
  - **Agent.** One run at a time. A run that the transport starts during another run waits its turn; the page starts it on its own, so it never blocks the run in progress. A function call always gets its `agentFunctionResponse`. After Reload history, the agent starts new activity ids (`a2ui-surface-<id>-1`), so a later edit sends only its own operations to the restored surface.
  - **Gate.** `FunctionCallsOnly` lets events pass with no dialog. `Declined` tells the page; the page adds a note and the agent answers from `onDeclined`.
  - **Status line.** The text is exactly "`{id} - ready`" or "`{id} - step {n} done`". A second line names the step ("Turn 2 of 4", "Answered addItem", "History reloaded"). A step counter replaces "turn 2 of 3 done", because an Allow and a Decline of the same call would otherwise show the same text. The done marker is posted after the bubbles of the run. A surface can paint a moment later, so the flow also waits for a text inside the surface before a shot.
  - **Scenario changes.** `history` has four turns: three surfaces, then a fourth turn that edits the first surface. The gate buttons are "Allow" and "Decline" (the existing strings).
  - **Tests.** `ChatScenarioTests` (the folder matches `BundledIds`, ids unique, every file parses, bad files fail, deep link mapping) and `ChatScenarioAgentTests` (event order of a turn, an action answer on the earlier activity, the last turn edits the first surface, a bad envelope gets an error answer, an allowed call gets its response and a declined call gets an answer, new activity after reload, every scenario plays with no processor error). Filtered run: 35 passed, 0 failed (with `ScriptedAGUIAgentTests`).
  - **Windows UI test (user, 2026-11-25).** The user asked for the chat test on Windows over the mock chat page, with video; the choice was to drive the real Windows app. On a desktop the app takes the chat link as a start argument (`AgentUI.Sample.exe agentui-sample://chat/tasks`), through the same `ChatLink` and `App.OpenLink` as the Android link. `tests/AgentUI.Sample.WindowsUITests` (FlaUI 5) has one test per scenario with the same steps as `chat-a2ui`. Each test starts a new app process, maximizes it, and saves `NN-name.png` per checked step and `FAILED.png` on a failure. With `MAUI_TEST_RECORD=1` it records `<scenario>.mp4` with FlaUI's `VideoRecorder` and ffmpeg. The project is not in the solution, so a solution test run never starts the app. Run: `.\scripts\maui.ps1 test windows [test name] [--record]`. The maui-build driver gained `test windows` and `TEST_WINDOWS_PROJECT`. The test project compiles; the tests have not run on a desktop yet.
  - **Review fixes.** A failure or busy reset from a chat that Restart replaced no longer touches the chat on screen. A link that comes during the first load now queues behind it. An edit answer adds one "Updated a card" line per run. The JSON keys and the check mark are constants. Known limit: a surface view that attaches again (Reload history, or leaving and coming back to the page) makes a new renderer, so it reports a bad component to the agent again.

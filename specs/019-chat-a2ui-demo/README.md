---
status: planned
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
updated_at: 2026-11-25T17:38:12.722311200Z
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

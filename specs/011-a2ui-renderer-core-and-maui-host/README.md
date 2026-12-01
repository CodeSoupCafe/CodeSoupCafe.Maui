---
status: in-progress
created: 2026-11-22
priority: high
tags:
- a2ui
- agent-ui
- rendering
- catalog
depends_on:
- 002-library-baseline
- 004-svg-icon-and-snapshot-canvas
- 012-vector-canvas-view
created_at: 2026-11-22T01:07:30.769559100Z
updated_at: 2026-11-22T15:16:28.844769100Z
transitions:
- status: planned
  at: 2026-11-22T01:14:16.730102500Z
- status: in-progress
  at: 2026-11-22T15:16:28.844769100Z
---
# A2UI renderer for MAUI - Core library and MAUI host with an open catalog

## Problem

A2UI v1.0 is Google's declarative protocol for agent-described UI. An agent streams a flat list of components and a data model. The renderer draws them with native controls from an approved catalog and sends user actions back.

No MAUI renderer exists that any app can plug its own controls into:

- Syncfusion.Maui.A2UI targets A2UI v0.9 and draws only Syncfusion controls.
- Shiny.Maui.Controls.Agents targets v1.0 and draws only Shiny controls.
- A2UI.Blazor is web only (v0.9).

An app that adopts one of these replaces its controls. That loses behavior.

## Goal

Two libraries that let any MAUI app render A2UI v1.0 with zero loss of its own controls:

1. `CodeSoupCafe.A2UI.Core` - pure .NET. Parses the protocol, holds surface and data state, resolves bindings, builds outgoing messages. No MAUI reference. Fully unit tested against the spec's JSON examples.
2. `CodeSoupCafe.Maui.AgentUI` - the MAUI host control, the standard catalog on stock MAUI controls, CodeSoupCafe.Maui overrides, decorators, and transports.

The catalog is open. An app registers an adapter per component name. Existing controls are wrapped, never replaced.

## Non-goals

- No AG-UI chat view in this spec. That is a later spec on top of `AGUI.Abstractions`.
- No A2UI agent SDK (the agent side). Only the renderer side.
- No WebView. No HTML.
- No v0.9 compatibility. v1.0 only.

## Design

### Layers

```mermaid
flowchart LR
  T[IA2UITransport<br/>AG-UI events / in-process / replay] --> C[A2UI.Core<br/>parser, surface store, data model, bindings]
  C --> H[A2UISurfaceView<br/>MAUI host, Composite tree]
  H --> R[IComponentAdapterRegistry]
  R --> S[Standard catalog<br/>stock MAUI]
  R --> O[CodeSoupCafe overrides<br/>SvgIcon, CardToggleView; Slider on the library SliderView]
  R --> X[App components<br/>Skia chart, app cards]
  D[Decorators<br/>action gate, accessibility, ILogger] -. wrap .-> R
```

### Core (`CodeSoupCafe.A2UI.Core`)

Protocol scope, from the v1.0 specification:

- Agent to renderer: `createSurface`, `updateComponents`, `updateDataModel`, `deleteSurface`, `callRendererFunction`, `agentFunctionResponse`.
- Renderer to agent: `action`, `callAgentFunction`, `rendererFunctionResponse`, `error`.
- Component model: flat adjacency list. Components are stored in a map per surface. Rendering starts when `root` exists. Missing references render as placeholders. Updates before `root` are buffered.
- Data model: one JSON document per surface. Paths are JSON Pointer (RFC 6901). `updateDataModel` patches a path.
- Dynamic values: `DynamicString`, `DynamicNumber`, `DynamicBoolean`, `DynamicStringList`. Each is a literal, an `@path` binding, or an `@call` function call. `ChildList` is a static id array or a template with a `componentId` and a `path`.
- Functions: a registry. Ships `formatString` and the validation functions of the basic catalog. Apps add their own.
- Catalog schema: the registry emits the catalog JSON schema (`components`, `functions`, `$defs/anyComponent`, `$defs/anyFunction`) from what is registered. This feeds the capabilities exchange and constrained decoding.
- Serialization: System.Text.Json with source generation. No reflection.

Core types:

- `A2UIProcessor` - takes one envelope, mutates state, raises change notifications.
- `SurfaceStore` - surfaces by id, each with a component map and a data model.
- `DataModel` - reactive JSON Pointer store. A path change notifies its subscribers only.
- `BindingScope` - resolves relative paths inside a `ChildList` template.
- `IFunctionRegistry` / `IRendererFunction` - `@call` targets.
- `ActionBuilder` - builds `action` messages with resolved `context`, ISO 8601 UTC `timestamp`, and the optional data model when `sendDataModel` is on.
- `CatalogSchemaWriter` - the catalog JSON schema from the registry.

### MAUI host (`CodeSoupCafe.Maui.AgentUI`)

- `A2UISurfaceView : ContentView` - the Facade. One bindable `SurfaceId`, one `Processor`. Builds the Composite tree from the store. Marshals every change to the main thread.
- `IComponentAdapter` - the Adapter. `View Create(ComponentNode node, BindingScope scope)` and `void Update(View view, ComponentNode node, BindingScope scope)`. One per catalog name.
- `IComponentAdapterRegistry` - name to adapter. The app registers in `MauiProgram`. Later registrations override earlier ones.
- Decorators wrap any adapter:
  - `ActionGateDecorator` - an `IActionGate` decides per action. The host app plugs its approval flow in. This keeps human-in-the-loop out of the controls.
  - `AccessibilityDecorator` - maps `@accessibility` to `SemanticProperties`.
  - `DiagnosticsDecorator` - `ILogger` per create, update, and action.
- Standard catalog on stock MAUI: Text, Image, Icon, Video, AudioPlayer, Row, Column, List, Card, Tabs, Divider, Modal, Button, CheckBox, TextField, DateTimeInput, ChoicePicker, Slider.
- CodeSoupCafe overrides, registered by `UseCodeSoupCafeCatalog()`: Icon to `SvgIcon`, the Tabs title row to `CardToggleView`, Text to the shared markdown label once it moves into the library.
- Transports (Bridge): `IA2UITransport` with `IAsyncEnumerable<AgentToRendererEnvelope> ReadAsync` and `Task SendAsync(RendererToAgentEnvelope)`. Ships: AG-UI custom events through `AGUI.Abstractions`, in-process delegate, JSONL file replay.

### VectorCanvas component

A2UI v1.0 lets a renderer support several catalogs on one surface (mixable catalogs). A component picks its catalog with `@catalogId`. The renderer lists the catalog in `supportedCatalogIds`, or sends it in `inlineCatalogs` when the agent accepts inline catalogs.

`VectorCanvas` in the `codesoupcafe.maui/1.0` catalog:

| Property | A2UI type | Maps to |
| --- | --- | --- |
| `source` | `DynamicString` | `VectorCanvasView.Source` through the app's `IVectorSourceResolver` |
| `viewport` | two-way binding, object `{scale, centerX, centerY, rotation}` | `VectorViewport`, in picture space |
| `selectedElementId` | two-way binding, `DynamicString` | `VectorCanvasView.SelectedElementId` |
| `gestures` | `DynamicStringList` | the gesture chain, by registered gesture name |
| `minimap` | `DynamicBoolean` | `ShowMinimap` |
| `minScale`, `maxScale` | `DynamicNumber` | viewport limits |
| `action` | action | sent on `ElementTapped`, `context` gets `elementId` and the picture point |

Renderer functions the agent can call with `callRendererFunction`: `zoomToFit`, `zoomToElement(elementId)`, `zoomToRect(x, y, width, height)`. Each also takes `surfaceId` and `componentId`, because `callRendererFunction` names no surface.

The binding follows the A2UI two-way rule for input components: a pan or pinch writes the viewport path, and a tap writes the selection path. A later `action` carries both values in its `context`. So the agent always knows what the user looks at.

### Ordering and concurrency

The agent pipeline runs one step at a time (chain of thought), but surfaces still change at the same time:

- A tool result opens a surface while the model streams the next step.
- The user pans or types on a surface while the agent sends `updateDataModel` to it.
- Another agent run (scheduled or background) updates its own surface on another page.

Rules:

- Each surface has one ordered queue (a single-reader channel). Its envelopes apply in arrival order, as the A2UI transport contract requires.
- Different surfaces do not wait for each other. There is no lock across surfaces.
- All view changes go to the main thread. Each surface marks what changed and posts one dispatch. A new change while a dispatch is pending joins that dispatch. So a fast token stream draws at most once per main-thread turn. This is event-driven: no timer and no fixed rate.
- User input and agent writes to the same data path apply in queue order. The last write wins.
- A gesture owns its value until release. Agent writes to the `VectorCanvas` viewport during a pinch or pan wait, and apply on the touch release event.

### Patterns and what each protects

| Pattern | Where | Protects |
| --- | --- | --- |
| Adapter | `IComponentAdapter` | Existing controls wrapped as-is |
| Decorator | Action gate, accessibility, logging | Cross-cutting rules stay out of controls |
| Composite | Surface tree from the flat list | Progressive rendering with placeholders |
| Strategy | Function registry, binding resolver | Apps extend without touching Core |
| Observer | ReactiveUI data model | A patch updates one bound view, no rebuild |
| Bridge | `IA2UITransport` | Renderer never sees HTTP or a model |
| Facade | `A2UISurfaceView` | One control to drop in |

### Rules from the shared harness that apply

- Data-driven rendering. No "Kind" enum switch. The registry maps names to adapters.
- ILogger only.
- No sync foreground checks. Core raises changes; the host subscribes and hops to the main thread.
- Explicit enum values. No abbreviations in identifiers. Timestamps UTC round-trip.
- Prefer a maintained package: `AGUI.Abstractions` for AG-UI types, Markdig for markdown parsing.

## Slices

1. **Core protocol and state.** Envelope models, `A2UIProcessor`, `SurfaceStore`, `DataModel`, JSON Pointer, `@path`, `@call`, `formatString`, `ChildList` templates, `ActionBuilder`, `error`. Tests: every JSON example in the v1.0 spec parses and produces the expected state. Out-of-order `updateComponents` before `root` buffers. Missing child reference yields a placeholder node.
2. **MAUI host and standard catalog.** `A2UISurfaceView`, registry, Composite build, the 18 basic components on stock MAUI, in-process transport, JSONL replay transport. Sample page that replays a recorded stream.
3. **Decorators and catalog schema.** `ActionGateDecorator`, `AccessibilityDecorator`, `DiagnosticsDecorator`, `CatalogSchemaWriter`, capabilities payload.
4. **CodeSoupCafe catalog.** `UseCodeSoupCafeCatalog()` registers two things:
    - Overrides of basic components: Icon to `SvgIcon`, the Tabs title row to `CardToggleView`.
    - A second, mixable catalog `codesoupcafe.maui/1.0` with the `VectorCanvas` component on `VectorCanvasView` from spec 012, and `ToggleTabs` (tabs with icons, Shrink or Scroll by user preference). VectorCanvas is the reference for app-defined components. See "VectorCanvas component" above.
5. **AG-UI transport.** `AGUI.Abstractions` custom events carry A2UI envelopes. Renderer functions and agent functions round trip.
6. **Adoption in a host app** (separate spec in that app's repo): register an app card view as a catalog component, feed the catalog schema into the app's structured output reader as the output format, dedupe `SvgButton` and `ActionMenuOverlay`.

## Test plan

- Core: xUnit, no MAUI. Fixtures are the spec's own JSON examples plus recorded JSONL streams.
- Host: a headless test for registry resolution, decorator order, and placeholder rendering. Device checks are the user's.
- Schema: the emitted catalog schema validates the spec's basic catalog examples.

## Open questions

None. The three earlier questions are closed in Progress (Core needs no Rx; Modal is a page popup; Video and AudioPlayer open with Launcher).

## Progress

- 2026-11-21: Spec created after board and search. No prior A2UI or agent-UI spec in this repo. Related: 002 (baseline), 004 (SVG icon and snapshot canvas), 006 (adopt in apps).
- 2026-11-21: Slice 4 now adds the `VectorCanvas` component in a mixable `codesoupcafe.maui/1.0` catalog. The view itself is spec 012. Slice 4 depends on 012.
- 2026-11-22: Slice 1 done. The project is `A2UI/CodeSoupCafe.A2UI.Core` (net10.0, AOT compatible). Tests are in `tests/CodeSoupCafe.A2UI.Core.Tests` (63 pass). Both projects are in the solution. The library csproj excludes `A2UI\**`. Decisions:
  - Open question closed: Core has no Rx and no ReactiveUI. `DataModel.Subscribe(path, callback)` calls back for the path, its parents, and its children. `Surface.ComponentsChanged` and `SurfaceStore.SurfaceCreated` / `SurfaceDeleted` are plain events. The host turns them into ReactiveUI pushes on the main thread.
  - Serialization uses a System.Text.Json source-generated context. `updateDataModel.value` and `agentFunctionResponse.value` are `JsonElement`, so a JSON null (remove the key) is told apart from a missing value (rejected).
  - The processor is a Visitor over the six agent messages. It does not switch on a message kind. Each call returns at most one reply envelope.
  - A component with a bad id (UAX #31) is rejected in one `VALIDATION_FAILED` error. The valid components in the same message still apply.
  - Functions are keyed by catalog id and name. A catalog that extends the basic catalog calls `AddBasicFunctions(itsId)`. `FunctionCallers` is a flags enum: `rendererOnly` = Renderer, `agentOnly` = Agent, `rendererOrAgent` = both.
  - `ResolutionContext.ReadPaths` collects every data path a resolution reads, so the host subscribes to exactly those paths and one patch updates one view.
  - `formatString` supports `${/abs}`, `${relative}`, `\${`, and `${name(key:value, ...)}` with nested `${...}`. Positional arguments (`${upper(${now()})}`) are rejected with `EXPRESSION_ERROR` until the catalog schema gives the argument names (slice 3).
  - A JSON Pointer through a string or number fails with `VALIDATION_FAILED`; it never overwrites the value.
  - `ActionBuilder.Execute` handles both action forms: `event` becomes an `action` message (timestamp UTC "O"); `functionCall` runs on the renderer with user activation. With `sendDataModel` on, the envelope carries a data model snapshot for the transport metadata, not in the JSON body.
  - `CallAgentFunction` returns the request and a task that the matching `agentFunctionResponse` completes or fails.
- 2026-11-22: Gaps for later slices:
  - The validation functions (`required`, `regex`, `length`, `numeric`, `email`) and `and` / `or` / `not` need their argument schemas from the basic `catalog.json`. They move to slice 3 with `CatalogSchemaWriter`.
  - `DynamicBoolean` coercion covers booleans, `ValidationResult`, and null. Strings, numbers, objects, and arrays fail with `EXPRESSION_ERROR` until the spec coercion table is checked in slice 3.
  - The rule that picks a local function or a `callAgentFunction` for an action is not built. Today a `functionCall` runs locally only.
  - Slice 2 adds the per-surface ordered queue and the main-thread dispatch.
  - The long contact form example stream is not a fixture yet. Slice 2 adds it as a recorded JSONL file for the replay transport.
- 2026-11-22: User decisions for slice 2:
  - Modal opens its content in a CommunityToolkit.Maui popup on the page, so a surface in a chat bubble or card never clips it.
  - Video and AudioPlayer open the URL with `Launcher`. No MediaElement dependency. The A2UI `AudioPlayer` has only `url` and `description`, so it cannot ask for a segment. A host app audio player (clip and zoom to play segments) comes later as an app adapter that replaces the basic one, in slice 4 or the host app adoption spec.
  - A named Icon draws with a stock MAUI `Path`. The 59 Material Symbols Outlined paths (Apache 2.0) are code constants. `play` uses `play_arrow`, `rewind` uses `fast_rewind`; `favorite` and `star` are the filled glyphs, `favoriteOff` and `starOff` the outlines.
  - The device sample is a new app, `samples/AgentUI.Sample`, with project references.
- 2026-11-22: Slice 2 done. Project `A2UI/CodeSoupCafe.Maui.AgentUI` (MAUI library, same targets as the main library). Tests in `tests/CodeSoupCafe.Maui.AgentUI.Tests` (14 pass). Both are in the solution, and so is the sample. Decisions:
  - Core change: `IAgentMessage.TargetSurfaceId` (null for the two function messages) and `AgentToRendererEnvelope.TargetSurfaceId`. The session routes by it with no type switch.
  - `A2UISession` holds the processor, the registry, and one ordered queue per surface (a single-reader channel). Function messages share one more queue. `RunAsync(transport)` reads to the end and returns when every read envelope is applied. `ApplyAsync(envelope)` returns when that envelope is applied. `MessageSent` reports every message to the agent.
  - `A2UISurfaceView` binds `Session` and `SurfaceId` (the spec said `Processor`; the session also owns the queues and the transport). Many views can show one surface id; each has its own view tree over the one shared state. A view off screen drops its subscriptions.
  - `SurfaceRenderer` is the Composite builder. Entries are keyed by `ResolvedChild.Key`, so a template item keeps its view. Surface changes and data callbacks from any thread mark ids or keys and post one main-thread flush; a change while a flush is pending joins it. Parents update before children. A child with a new component type is created again; a child that a parent no longer lists is disposed with its subscriptions.
  - Each component subscribes to exactly the paths its last render read (`ResolutionContext.ReadPaths`), so a patch updates only the bound views.
  - The adapter contract is `Create(ComponentContext)` and `Update(View, ComponentContext)`, not `(node, scope)`. The context lives as long as the view, so event handlers read the latest node. It resolves values, renders children (`Child`, `ChildOf`, `Children`), writes two-way input (`Write`), and runs actions (`RunAction`). A write while the host applies the model is dropped, so a control never echoes the model back.
  - User input writes the data model at once, on the main thread. An action that runs next resolves its context from the new value. The data model lock serializes it with agent patches: the last write wins.
  - Missing child: a grey placeholder until the component arrives. Unknown component or a component that contains itself: a placeholder and one `VALIDATION_FAILED` error per distinct message. An adapter that throws: a placeholder and `EXECUTION_ERROR`.
  - Row and Column are `FlexLayout`, so justify, align, and `weight` (flex-grow) map one to one. List is a `ScrollView` over a `StackLayout`. Card is a `Border`. Tabs keep the selected index as view state. Button is a `Border` with a tap and the `IActivatableView` capability; Modal opens on `Activated`, or on a tap for any other trigger.
  - Text renders the basic catalog's simple Markdown (headings, emphasis, code, lists) with Markdig 1.0.1 into spans. Links, images, and HTML are not drawn.
  - DateTimeInput writes an ISO 8601 wall-clock value with no offset: `yyyy-MM-dd`, `HH:mm:ss`, or both. With neither `enableDate` nor `enableTime`, both pickers show.
  - Theme colors are code constants in `BasicTheme` with light and dark values, because v1.0 sends no theme.
  - Transports: `InProcessA2UITransport` (post envelopes; replies go to a delegate) and `JsonlReplayA2UITransport` (a bad line stops the replay with its line number; replies are kept). The contact form stream from the v1.0 specification is `tests/CodeSoupCafe.Maui.AgentUI.Tests/Fixtures/contact_form.jsonl` (4 envelopes). The sample plays its first 3, because the 4th deletes the surface.
  - No DI extension: an app writes `new ComponentAdapterRegistry().AddBasicCatalog()` and registers its own adapters after it.
- 2026-11-22: Gaps found in slice 2:
  - The contact form button calls `formatDate`. Core has only `formatString`, so a tap on it sends an error. `formatDate`, `formatNumber`, `formatCurrency`, `pluralize`, and `openUrl` need their argument schemas, so they join the slice 3 function work.
  - `@checks` (TextField and Button validation) is not read. Slice 3.
  - Accessibility: Button is a `Border`, so a screen reader does not call it a button. `AccessibilityDecorator` in slice 3.
  - The sample app is not compiled yet. The user builds and deploys it.
- 2026-11-22: Code review fixes in slice 2 (18 host tests pass):
  - A component that contains itself is caught by key before reuse, so it never takes an ancestor's view. It draws a placeholder and sends one error.
  - A child that moves to a new parent belongs to it; the old parent disposes only children it still owns.
  - New data subscriptions start before the old ones stop. A root-path watch counts patches, so a patch between a read and its subscription draws on the next flush.
  - A component whose adapter throws in Create is marked failed and is created again when its component changes.
  - A surface queue logs a failure and goes on. Every queued envelope completes, even when the send to the agent throws.
  - `A2UISurfaceView` attaches only while it has a handler. It keeps the surface id and the main dispatcher, so store events from queue threads read no bindable property.
  - Media opens only http and https URLs. An image is an http or https URL or a bare app image name; any other absolute URI draws nothing.
  - Button looks are a lookup by variant. TimeSpan formats use `hh\:mm\:ss`. The date range sets the maximum first when it moves up.
  - Not changed (noted): a surface queue stays after `deleteSurface` (it waits on its channel and uses no CPU); `SetChildren` clears and adds on any change, so a focused Entry in a changed list loses focus; an open Modal stays open after its surface is disposed.
- 2026-11-22: Device fix after the first Windows run of the sample:
  - Row and Column collapsed into overlapping lines. MAUI merges a `FlexLayout` that is a direct child of another `FlexLayout` into the parent's flex tree, and nested items shrink to zero height. Each Row and Column is now a `FlexLayout` inside `FlexAdapter.FlexView` (a `ContentView`), so each one measures by itself.
  - A child with a weight starts at basis 0 (CSS `flex: N`), so weighted children split the free space by weight. Before, the name row pushed Last Name off the edge.
- 2026-11-22: Slice 3 is split into parts. 3a (functions) done. 3b `@checks`, 3c `CatalogSchemaWriter` and capabilities, 3d decorators, 3e the local-or-agent rule for a `functionCall`.
- 2026-11-22: Slice 3a done (Core 103 filtered tests pass, host 20 pass). Decisions:
  - The official v1.0 basic catalog (`basic_catalog.json`, Apache 2.0) is embedded in Core as it was published. `BasicCatalogDocument` reads it. Each basic function takes its definition and its `requiresUserActivation` flag from it, so the schema and the code cannot drift. `IRendererFunction.Definition` is new and required.
  - All 14 basic functions are registered: `required`, `regex`, `length`, `numeric`, `email`, `formatString`, `formatNumber`, `formatCurrency`, `formatDate`, `pluralize`, `openUrl`, `and`, `or`, `not`. `@index` takes `offset`.
  - `regex` uses a parser for the A2UI dialect (ECMAScript u-mode subset), the four static safety rules, and the 256 / 4,096 code point limits. It emits an equivalent .NET pattern (`\A`, `\z`, ASCII `\d \w \b`, the ECMAScript `\s` set, whole code points for astral characters). No match timeout: the safety check is the guard.
  - `formatDate` writes TR35 fields one by one (`y Y M L d D E a h H K k m s S`, quotes). Any other letter fails with `EXPRESSION_ERROR`. A value with an offset or `Z` shows in local time; a wall-clock value shows as written; a number is Unix milliseconds.
  - `formatNumber` and `formatCurrency` use the current culture and round half away from zero, as `Intl` does. The currency symbol and default digits come from the culture of the ISO 4217 code. An unknown well-formed code shows as the code.
  - `pluralize` uses the `MessageFormat` 8.0.0 package (CLDR plural rules). A plural pattern whose branches echo their category names gives the category.
  - `DynamicBoolean` follows the spec coercion table (strings "true"/"false" in any case, 0 is false, other values false). Array items in a dynamic value resolve, so `and` / `or` take nested calls.
  - `formatString` also takes double-quoted strings and `null` as literals.
  - `openUrl` opens only absolute http and https URLs through `IUrlOpener`. The host ships `LauncherUrlOpener`. Without an opener, `openUrl` fails with `EXECUTION_ERROR`.
  - The contact form Send Message button now sends `submitContactForm` with a formatted `rendererTime`.
- 2026-11-22: Slice 3b (`@checks`) done (Core checks and functions 80 filtered tests pass, host 22 pass). Decisions:
  - Core `CheckEvaluator` applies coercion rule 2: `true` is valid; `false` takes the rule `message` and severity error; a `ValidationResult` keeps its own message, severity, and code, and falls back to the rule message. `CheckOutcome.FirstFailure` is the one to show.
  - The renderer evaluates `@checks` inside the same render as the adapter, so the paths the checks read are subscribed and a data patch or a keystroke re-runs them.
  - A view opts in with `ICheckableView.ShowChecks`. No wrapper view, so the view tree and app controls keep their types. A component with `@checks` whose view does not implement it logs a warning.
  - Button: a failed check disables it (`IsEnabled` false, half opacity) and `Activate` does nothing. TextField, CheckBox, ChoicePicker, Slider, and DateTimeInput show the first failed message under the control in a `CheckMessageLabel` (error red, warning amber, info muted). CheckBox is now a vertical stack: the box line, then the message.
  - Messages show as soon as a check fails, also before the first edit. The spec does not define a touched state.
  - Checks that cannot run (a bad expression) report the error to the agent and count as failed, so a gated button stays disabled.
- 2026-11-22: Slice 3c (catalog schema and capabilities) done (Core 84 filtered tests pass, host 24 pass). Decisions:
  - `IComponentAdapter.Schema` is new. `ComponentAdapter<TView>` returns the basic schema for a basic component name, because a replacement keeps the basic contract. An app component with its own name must override it; otherwise writing its catalog throws.
  - `IComponentAdapterRegistry.Registered` and `IFunctionRegistry.Registered` list every registration.
  - `CatalogSchemaWriter.Write(CatalogContent)` writes `$schema`, `$id`, `protocolVersion`, `catalogId`, optional title, description and instructions, `components`, `functions`, and `$defs` (`anyComponent` with the `component` discriminator, `anyFunction`, and any other local `$defs` an entry uses, taken from the basic catalog). An unknown local `$defs` reference throws. Each function gets `allowedCallers` (`rendererOnly`, `agentOnly`, `rendererOrAgent`).
  - The basic registrations write the official basic catalog: the components and the functions (without `allowedCallers`) are equal to the published document. This stands in for JSON Schema validation of the examples; no validator package is added.
  - Under a catalog id other than the basic one, `common_types.json#` refs become the absolute `https://a2ui.org/specification/v1_0/common_types.json#`, because a relative path from another `$id` does not resolve (the path under `catalogs/basic/` is a 404).
  - `RendererCapabilities.Build` writes `{"1.0": {"supportedCatalogIds": [...], "inlineCatalogs": [...]}}`.
- 2026-11-22: Slice 3d (decorators) and 3e (function routing for actions) done (Core action and binding 14 filtered tests pass, host 30 pass). Decisions:
  - An adapter decorator cannot see actions, because a view starts its action through `ComponentContext.RunAction`. So actions have their own chain. `ActionBuilder.Prepare` resolves the context or the arguments at the gesture, with no side effects; `RunLocal` runs a local call later. `IActionHandler` is the chain: `ActionDiagnosticsDecorator`, then `ActionGateDecorator` when the app passes an `IActionGate` to `A2UISession`, then the session handler that runs, sends, or calls the agent. The gate sees the resolved action, so an approval dialog can show what will be sent.
  - Adapter decorators: `IComponentAdapterRegistry.AddDecorator` wraps every adapter, now and later, in the order added. `AccessibilityDecorator` is always the first wrap, because the spec makes `@accessibility` a must. `DiagnosticsDecorator` logs each create and update; an app adds it.
  - Accessibility: `label` goes to `SemanticProperties.Description`, `description` to `SemanticProperties.Hint`, `hidden` to `AutomationProperties.IsInAccessibleTree` and `ExcludedWithChildren` (only when the agent sends it, so layouts never become focus stops). `live` other than `off` announces a changed accessible text through `SemanticScreenReader`, not the first render. A value the agent removes is cleared, but an adapter's inferred value stays. Inferred defaults: Button takes its child text; TextField puts its label on the input, and the input is the accessibility target. MAUI has no button role, so a screen reader does not say "button".
  - Function routing for an action `functionCall`: a system function (`@index`) or one the renderer implements runs locally; any other goes to the agent as `callAgentFunction` with the resolved arguments and the resolved `catalogId`. A new call is sent for each action. A failed answer is logged.
- 2026-11-22: Code review fixes in slice 3 (Core 122 filtered tests pass, host 31 pass):
  - `ActionBuilder.Prepare` resolves without user activation, so a nested `openUrl` in an event context or in call arguments fails with `EXPRESSION_ERROR` and cannot run before the gate. Only the local call itself runs with activation, in `RunLocal`.
  - Any function fault other than a protocol fault becomes `EXPRESSION_ERROR`, so a bad pattern or a huge date in a check no longer turns its component into a placeholder. The dialect parser also rejects repeat counts that overflow and lone surrogates.
  - A pattern with no lookahead and no `\b` / `\B` runs on the .NET `NonBacktracking` engine (linear time). Bounded nested repeats that the four spec rules allow, such as `(a?){30}a{30}`, cannot blow up. A pattern with lookarounds keeps the backtracking engine and relies on the safety rules. Compiled patterns are cached by source text.
  - An astral range emits at most three surrogate-pair parts, and the BMP class comes first, so `\S` or `.` is small and fast.
  - A disabled Button inside a Modal trigger no longer opens the popup. `hidden: false` leaves the tree flags at the platform default.
  - `formatNumber` and `formatCurrency` round the decimal text (`1.005` gives `1.01`). The currency table skips cultures without a region and prefers the code's home region (US for USD).
  - The message shown is the first failed check that has a message. The missing `ICheckableView` warning logs once per component.
  - A weighted child starts at basis 0 only in a Row. In a Column it keeps its content height, because MAUI has no min-content floor and a column in a scroll view would collapse it.
  - Kept as designed: any failed check disables a Button, also a warning (the spec says "if any check fails"); a literal boolean `condition` is rejected (the schema allows only a binding or a call).
- 2026-11-22: Open gaps after slice 3:
  - When the send of a `callAgentFunction` fails, its pending entry stays in the processor until the session ends.
  - `A2UIRegexDialect.cs` and `InputAdapters.cs` are large; a split is a later cleanup.
  - Agent function routing for bindings and checks (reactive calls) is not built. It needs an async per-surface cache that shares an in-flight call and re-renders on the answer. Today such a call fails with `EXPRESSION_ERROR` ("No function").
  - A catalog cannot declare a schema-only agent function yet, so the `agentOnly` and `requiresUserActivation` boundaries of declared-but-unimplemented functions, and their argument validation, are not applied before routing.
  - A Button's inferred label is taken when the Button renders; a later change of only the child text does not update it. `A2UISession.Capabilities(agentAcceptsInlineCatalogs)` lists every registered catalog id and sends catalogs other than the basic one inline only when the agent accepts inline catalogs. `A2UISession.CatalogSchema(catalogId)` gives one catalog for constrained decoding.
- 2026-11-22: User decisions for slice 4 (they replace the override list in the slice 4 line):
  - Card stays the basic box. "Card to CardToggleView" was a wrong mapping: `CardToggleView` is the segmented tab switch (as on the sample Icons and Buttons page), and it cannot hold a Card's one child.
  - Basic `Tabs` gets a `CardToggleView` title row (one `ToggleIconButton` per tab). Basic tabs have no icons, so the titles always show and the row scrolls when it is narrow.
  - A new `ToggleTabs` component in `codesoupcafe.maui/1.0` adds an optional icon per tab (a Material name or an SVG path, as in Icon). The app sets the title fit from the user's preference: Shrink (icons only when there is no room) or Scroll (titles always, in a row that scrolls).
  - No Slider override. The library has no live `SliderView` (only in `archive/`), and the theme already styles the stock `Slider` that the basic adapter uses.
  - Icon goes to `SvgIcon`.
- 2026-11-22: Slice 4 done (host 45 filtered tests pass: 31 earlier and 14 new in `CodeSoupCafeCatalogTests`). Code in `A2UI/CodeSoupCafe.Maui.AgentUI/Catalog/Library/`. Decisions:
  - `CodeSoupCafe.Maui.AgentUI` now references `CodeSoupCafe.Maui`, as the Goal says. The folder and namespace are `Library`, because a `CodeSoupCafe` namespace segment would hide the root namespace.
  - `registry.AddBasicCatalog().UseCodeSoupCafeCatalog(functions, options)` registers Icon (`SvgIconAdapter`) and Tabs (`CardToggleTabsAdapter`) in the basic catalog, then `VectorCanvas`, `ToggleTabs`, and the three zoom functions in `codesoupcafe.maui/1.0`. `CodeSoupCafeCatalogOptions.TitleFit` is a function, read each time a ToggleTabs renders, so it follows the user's preference. `SourceResolver` decides the VectorCanvas source forms (no network by default).
  - `SvgIcon` now also takes inline SVG markup (`InlineSvgSourceForm.IsMarkup`, shared with the vector resolver). `IconSvg` turns a Material name (the same path constants as the basic Icon, view box `0 -960 960 960`) or an `svgPath` (view box = the path's tight bounds) into markup.
  - Tabs and ToggleTabs share `ToggleTabsView`. Shrink applies only when every tab has an icon; otherwise the titles show and the row scrolls. A tab with no icon gets icon size 0. The `ToggleTabs` schema is the basic Tabs definition plus an `icon` per tab (the basic Icon `name` schema), so the two cannot drift.
  - VectorCanvas: `source`, `minimap`, `gestures`, `minScale`, `maxScale` are one-way. `viewport` (a data binding to `{scale, centerX, centerY, rotation}`) and `selectedElementId` are two-way. The view keeps the last viewport it wrote or applied, so the model never echoes a gesture back; an agent write during a gesture applies on release through the viewport lease. The canvas is 320 units high, because a canvas has no content height.
  - Gesture names: `pinch`, `rotate`, `tapZoom`, `pan`, `doubleTapZoom`, `wheelZoom`, `tapSelect`, by a name-to-factory table. Each canvas gets new instances. An unknown name is logged and left out. The chain is rebuilt only when the names change.
  - A tap on an element runs `action`. `ComponentContext.RunAction(property, gestureContext)` is new: an event action also gets `elementId`, `pictureX`, `pictureY`; a key the agent set keeps the agent's value.
  - `callRendererFunction` names no surface, so `zoomToFit`, `zoomToElement`, and `zoomToRect` take `surfaceId` and `componentId` (a component on the same surface may leave out `surfaceId`). They are `rendererOrAgent` and return a boolean: true when a canvas zoomed. `VectorCanvasViewRegistry` finds the live views by weak reference. The agent path runs each view on its own main thread; the renderer path fails loudly off the main thread. A bad argument answers `INVALID_FUNCTION_CALL`.
  - The sample replay page uses the CodeSoupCafe catalog, so its header icon is an `SvgIcon`.
- 2026-11-22: User decision for slice 5 (replaces "custom events carry A2UI envelopes"). The real AG-UI binding (`@ag-ui/a2ui-middleware`, `AGUI.A2UI.Toolkit` in the AG-UI .NET SDK, CopilotKit) is: agent to renderer, an `ACTIVITY_SNAPSHOT` with `activityType: "a2ui-surface"` and content `{"a2ui_operations": [...]}` (`replace: true`, the whole surface each time; a `status` of building, retrying, or failed before the paint); renderer to agent, a new run with `forwardedProps.a2uiAction.userAction`. It has no path for function calls, function answers, or errors. The transport follows the standard, and carries the rest as AG-UI events named `a2ui`.
- 2026-11-22: Slice 5 done (`AGUIA2UITransportTests`, 11 pass). `Transports/AGUIA2UITransport.cs`, on `AGUI.Abstractions` 1.0.1 (AG-UI Protocol, verified on nuget.org). Decisions:
  - The app owns the AG-UI client. It feeds every event of every run to `ReceiveAsync` in order, and gives the transport a `startRun(forwardedProps)` delegate; the app adds its thread, messages, and the catalog context. The renderer still never sees HTTP.
  - In: an `ACTIVITY_SNAPSHOT` with `activityType` `a2ui-surface` yields the envelopes in `a2ui_operations`. A snapshot holds the whole surface each time, so the transport keeps the operations it applied per activity message id: a repeat yields nothing, a longer one yields only the new operations, and one that changes an earlier operation yields `deleteSurface` for the surfaces it made, then all operations. `replace: false` on a seen id is ignored. A `status` content (building, retrying, failed) is logged only. A `CUSTOM` event named `a2ui` carries any other envelope, such as `callRendererFunction` or `agentFunctionResponse`.
  - Out: a client cannot send AG-UI events, so every renderer message starts a run. A user action goes as `forwardedProps.a2uiAction.userAction` (the A2UI action, as the middleware expects), with `dataModel` beside it when `sendDataModel` is on. Every other message (function call, function answer, error) goes as `forwardedProps.a2ui` with the whole envelope.
  - A bad operation (for example a v0.9 envelope) is skipped and reported to the agent as an error, so one bad operation never stops the stream.
  - `AGUIA2UIBinding.SchemaContextDescription` and `SchemaContextValue(catalog)` give the run context entry that tells the middleware and the model the catalog. The value is the catalog JSON from `A2UISession.CatalogSchema`, which has `protocolVersion: "1.0"`, so the middleware speaks v1.0.
- 2026-11-22: Open after slice 5:
  - `ACTIVITY_DELTA` (JSON Patch on an a2ui-surface activity) is logged as an error and dropped. The middleware paints with snapshots; a delta needs an RFC 6902 package.
  - The building / retrying / failed status is not shown to the user yet.
  - No live run against an AG-UI agent yet. The middleware's `forwardedProps.a2ui` reading for non-action messages is our convention; a standard agent ignores it.
- 2026-11-22: For spec 013, `codesoupcafe.maui/1.0` also has a `Calendar` component, and `ComponentContext.ReportError(code, message)` lets an adapter report a bad item. The showcase sample (spec 014) shows every component of both catalogs.
- 2026-11-22: Open after slice 4:
  - No device check yet of Tabs, ToggleTabs Shrink, or VectorCanvas inside a surface.
  - The Text override (shared markdown label) waits until that label moves into the library.
- 2026-11-24: Device checks done (user). All checks of this spec pass.
- 2026-11-25: The `Text` override is built (with the host app adoption work, not committed). The shared `MarkdownLabel`, `SelectableLabel`, and `MarkdownFormatter` are in `Controls/Text` of the core library, and Markdig moved there from AgentUI. The basic `Text` uses `MarkdownFormatter` on a stock `Label`; the old `MarkdownText` class is gone. `UseCodeSoupCafeCatalog` registers `MarkdownTextAdapter`: `Text` on `MarkdownLabel`, with selection off, because an adapter does not know if its parent takes taps. Heading sizes now follow the label font (1.35, 1.2, 1.1 times), not fixed sizes. Filtered tests: `CodeSoupCafeCatalogTests`, `SurfaceRendererTests`, `CommonControlAdapterTests`, `SampleStreamTests` 119 of 119. Device check is the user's.
- 2026-11-25: User decision: A2UI `Text` selection is off by default and on by a flag, `CodeSoupCafeCatalogOptions.IsTextSelectable`. A per-component property would change the basic catalog schema, so there is none. Open: `ReadOnly_VectorCanvas_PansAndZoomsWithoutWriting_AndATapSelectsNothing` fails in a full `CodeSoupCafeCatalogTests` run and passes alone; a late fit viewport write (scale 1, center 50,50) reaches the data model.
- 2026-11-25: Diagnosed, not fixed: that failure is a timing race in the test, not a library defect. `host.Render()` starts the real SVG load on a task, and the test does not wait for it. With no dispatcher in a test, the end of the load runs on a different thread. When the load ends before the test sets read-only, the canvas fits the picture and the adapter writes that viewport to the model, so the "no viewport written" check fails. A scratch test with a gated source resolver proved both directions (6 of 6 runs each): load first gives the exact failure value; load held gives a pass. The test and the canvas code are the same as the last commit. Class-only runs: 13 failures in 14 runs with the new `Text` tests, 1 in 54 without them; why the `Text` tests change the timing is not known. `ZoomToFit_FromTheAgent_FitsTheCanvasAndAnswersTrue` failed 2 times in 54 runs (it found scale 4, center 10,10); the same late load on a second thread explains it, from the code only. `ScriptedAGUIAgentTests.ZoomCall_ReachesTheCanvasAndTheAnswerComesBackAsARun` has the same shape. Proposed fix, waits for the user: a gated `SourceResolver` in the test `Host`, opened when the host is disposed, so no load ends inside a test body.
- 2026-11-25: Fixed in the tests (user approved). New `tests/CodeSoupCafe.Maui.AgentUI.Tests/GatedVectorSourceResolver.cs` holds every canvas load until `Open`. The `Host` in `CodeSoupCafeCatalogTests` and the `Host` in `ScriptedAGUIAgentTests` pass it as `SourceResolver` and open it in `DisposeAsync`. No library code and no assertion changed. Both classes (22 tests): 50 of 50 runs pass.
- 2026-11-25: Decoder form for a host app tool that shows a surface, user decision: inline the common types in the library writer. Built, not committed.
  - `Catalogs/common_types.json` is the official v1.0 file, embedded as published (`CommonTypesDocument`, the same pattern as `BasicCatalogDocument`).
  - `CatalogSchemaWriter.WriteDecoderDefinitions(catalogs)` writes one self-contained `$defs` map: `anyComponent`, `anyFunction`, each component and renderer-callable function by name, and every common type they use. Each component gets `id` (required, first) and `@accessibility`. `FunctionCall` is a `oneOf` of `anyFunction` and `IndexSystemFunction`, because llama.cpp's grammar converter merges only `anyOf` inside an `allOf`. `unevaluatedProperties` becomes `additionalProperties`. `not`, `propertyNames`, `if`, `then`, `else`, `discriminator`, `returnType`, `requiresUserActivation`, `allowedCallers`, and `allowedParents` go; the processor still checks what they meant. A name used twice or a reference that does not resolve fails loudly.
  - `A2UISession.ContentOf(catalogId)` and `A2UISession.DecoderDefinitions()`. `CatalogSchema` now uses `ContentOf`.
  - Filtered tests: `CatalogSchemaWriterTests` 11 of 11 (7 new), `CodeSoupCafeCatalogTests` 20 of 20 (1 new: 25 components, no external reference).
  - Two more rules from the structured output reader in the host app contract tests: every `allOf` merges into one object (the reader takes `allOf` with one schema only; a member that names an object type such as `Checkable` brings its properties), and a function argument takes a literal or a binding, not a further call (`DynamicStringArgument` and the other argument forms), because the reader inlines references and A2UI is recursive. A component property still takes a call. `CatalogSchemaWriterTests` 12 of 12 (new: no reference cycle; Button is one object with `@checks`).
- 2026-11-25: Base form for the two decode passes of that host app tool (user decision). `CatalogSchemaWriter.WriteBaseDefinitions`: each component with its id and its required properties only, no notes, no functions, each dynamic value as a literal or a binding. It shares one private writer with `WriteDecoderDefinitions`. `A2UISession.BaseDefinitions()`. A review fix in the same pass: a merged component keeps no borrowed description, and `const`, `default`, `examples`, and `enum` values are not read as schemas. `CatalogSchemaWriterTests` 14 of 14 (new: base keeps the required properties only; base is under a third of the detail).

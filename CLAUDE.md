# CLAUDE.md

This file provides guidance to Claude Code when working inside the StreamAlerts repository.

## Project Overview

StreamAlerts is a fully local Twitch overlay system designed for OBS Studio.

No external backend, framework, build step, bundler, npm dependency, or cloud service is required.

Main flow:

```text
Twitch → Streamer.bot → JSON files / WebSocket → Overlay → OBS Browser Source
```

The overlay is served locally by XAMPP:

* Overlay URL: `http://localhost/StreamAlerts/overlay/`
* Config panel URL: `http://localhost/StreamAlerts/config/`
* Main dashboard URL: `http://localhost/StreamAlerts/`

---

## Technical Constraints

* Vanilla HTML / CSS / JavaScript only
* No ES modules (`import` / `export`)
* No bundler
* No PHP
* No npm packages
* No JavaScript Vanilla / Vue / framework
* Global classes exposed through `window.*`
* Must remain compatible with OBS Chromium engine (Chromium 90+)
* Avoid unsupported syntax such as:

  * `??=`
  * `structuredClone()`
  * decorators
  * top-level await
  * private class fields (`#field`)

Always favor broad compatibility and defensive coding.

---

## Repository Structure

```text
StreamAlerts/
├── index.html
├── README.md
├── CLAUDE.md
├── config/
├── streamerbot/
└── overlay/
```

### `config/`

Contains the OBS dock configuration UI.

* `index.html` → config UI
* `api.php` → reads/writes JSON files (whitelist des noms sans extension dans la constante `ALLOWED` — à garder alignée avec les fichiers réellement utilisés sous `overlay/data/`, voir aussi l’arborescence dans `README.md`)

### `streamerbot/`

Contains C# scripts to paste into Streamer.bot.

Each script writes JSON files into:

```text
overlay/data/
```

These scripts may contain hardcoded absolute Windows paths.

### `overlay/`

Contains the full OBS overlay.

```text
overlay/
├── index.html
├── script.js
├── styles/           ← CSS global (main.css) + un fichier par composant
├── core/
├── services/
├── utils/
├── components/
├── dev/
├── assets/
└── data/
```

---

## Overlay Boot Sequence

Script loading order in `overlay/index.html` is critical.

Always preserve this order:

```text
core/ → utils/ → services/ → components/ → dev/ → script.js
```

Reason:

* `window.Log`, `window.Bus`, `window.Config`, `window.Store` must exist before components initialize
* components depend on `BaseComponent`
* debug tools depend on all other globals
* `script.js` is the final bootstrap layer

Never move `script.js` before the other scripts.

---

## Core Globals

The project relies on globally exposed singletons.

### `window.Log`

Defined in `core/logger.js`.

Use:

```js
Log.debug('chat', 'message received');
Log.info('poller', 'registered', id);
Log.warn('ws', 'connection lost');
Log.error('alerts', err);
```

Rules:

* Prefer `Log.info/warn/error/debug` over `console.log`
* `debug` logs should only be visible when `?debug=1` is enabled
* Never leave raw `console.log()` calls in production code

### `window.Bus`

Defined in `core/event-bus.js`.

Global pub/sub event system.

Common events:

```text
config:loaded
component:ready
ws:connected
ws:disconnected
ws:message
chat:message
chat:clear
visibility:cmd
visibility:changed
scene:changed
log:entry
```

### `window.Store`

Shared runtime state.

Use for temporary state only.

Do not use Store as a replacement for JSON persistence.

### `window.Config`

Loads `overlay/data/config.json` merged with defaults.

Use:

```js
Config.get('chat.maxMessages');
Config.isEnabled('goal');
```

### `window.Poller`

Centralized polling manager.

All JSON polling must go through Poller.

Never create ad hoc `setInterval()` loops inside components unless absolutely necessary.

### `window.WSManager`

Single WebSocket connection to Streamer.bot.

Responsibilities:

* connect
* authenticate
* subscribe
* reconnect
* emit bus events

### `window.Visibility`

Handles visibility state and `!show` / `!hide` / `!toggle` commands.

### `window.SceneManager`

Defined in `services/scene-manager.js`.

Detects the active OBS scene and applies CSS classes on `body` (prefix `scene-`).

Two modes:
* `window.obsstudio` API if available inside the Browser Source
* fallback polling of `data/current-scene.json` (`timestamp` field required)

API: `init`, `getScene`, `getProfile`, `onChange`, `isScene`, `isProfile`.

---

## Component Pattern

Every overlay widget must extend `BaseComponent`.

Example:

```js
class ExampleWidget extends BaseComponent {
  constructor() {
    super({
      name: 'example',
      zoneId: 'zone-example',
      dataFile: 'example.json',
      pollInterval: 2000,
      testKey: 'x'
    });
  }

  setup(cfg) {
    // optional initialization
  }

  onData(data) {
    // update DOM here
  }

  test() {
    // optional fake test data
  }
}

window.ExampleWidget = new ExampleWidget();
```

### Required Rules

* Always call `super()` in the constructor
* Always expose the instance globally through `window.*`
* Every component must have a unique `name`
* Every component must have a unique DOM zone ID
* Every component must safely handle missing or invalid JSON
* Every component should fail gracefully without breaking the rest of the overlay

---

## Creating a New Component

When creating a new overlay component:

1. Create a new file in `overlay/components/`
2. Extend `BaseComponent`
3. Expose the instance via `window.MyComponent`
4. Add the script include in `overlay/index.html`
5. Add the component entry in `COMPONENTS` inside `script.js`
6. Add the zone definition in `ZONE_DEFS`
7. Add default configuration in `config-manager.js`
8. Add visibility support if needed
9. Add a keyboard test shortcut in `keyboard-tester.js`
10. Add corresponding JSON file support in `overlay/data/`
11. Add documentation in `README.md`

---

## JSON Rules

All JSON files written by Streamer.bot must contain:

```json
{
  "timestamp": 1710000000000
}
```

Rules:

* `timestamp` is required
* must be Unix milliseconds
* Poller uses timestamp-based deduplication
* if timestamp does not change, component updates will be ignored
* invalid JSON should never crash the overlay
* always wrap parsing in `try/catch`

Recommended pattern:

```js
try {
  var data = JSON.parse(text);
} catch (err) {
  Log.error('component-name', err);
  return;
}
```

---

## Security Rules

User-generated content comes from Twitch chat, usernames, donations, predictions, poll titles, etc.

Treat all incoming data as unsafe.

### XSS Protection

Always escape user content before inserting it into the DOM.

Use:

```js
esc(username)
esc(message)
esc(title)
```

Never do:

```js
element.innerHTML = data.message;
```

Only use `innerHTML` with already escaped content.

Preferred safer pattern:

```js
element.textContent = data.message;
```

### Never Trust

* Twitch usernames
* chat messages
* donation messages
* poll labels
* prediction titles
* song titles
* queue usernames

---

## DOM and Rendering Rules

OBS Browser Sources are performance-sensitive.

### Prefer

* `transform`
* `opacity`
* CSS transitions
* lightweight DOM updates
* reusing existing DOM nodes

### Avoid

* large `box-shadow`
* excessive `filter: blur()`
* frequent layout thrashing
* rebuilding entire HTML trees every poll
* unnecessary timers
* animating width/height/top/left when transform is possible

### Good Pattern

```js
element.style.transform = 'translateY(0px)';
element.style.opacity = '1';
```

### Avoid

```js
element.style.top = '300px';
element.style.left = '500px';
```

for repeated animations.

---

## Polling Rules

All polling must be centralized.

Use:

```js
Poller.register({
  id: 'goal',
  file: 'goal.json',
  interval: 2000,
  onData: function(data) {
    // ...
  }
});
```

Rules:

* First fetch should happen immediately
* Avoid polling intervals under 500ms
* Chat should use WebSocket first, polling only as fallback
* Never create duplicate pollers for the same file

---

## WebSocket Rules

The WebSocket connection is the preferred real-time source.

Expected flow:

```text
Connect → Hello → Authenticate → Subscribe → Receive Events
```

Rules:

* Reconnect automatically after disconnect
* Use exponential or fixed reconnect delay
* Never spam reconnection attempts
* Emit status changes through Bus
* Keep WebSocket logic inside `websocket-manager.js`
* Components should not open their own WebSocket connections

---

## Visibility Rules

Visibility is controlled by:

* `overlay/data/visibility.json`
* chat commands
* config panel

If a component has:

```json
"enabled": false
```

inside `config.json`, it is permanently disabled and cannot be shown via chat commands.

Components must respect both:

* config enabled state
* runtime visibility state

---

## Naming Conventions

### Files

Use kebab-case:

```text
last-follower.js
websocket-manager.js
visibility-manager.js
```

### Classes

Use PascalCase:

```js
class LastFollower extends BaseComponent {}
class WebSocketManager {}
```

### Globals

Use PascalCase on `window.*`:

```js
window.LastFollower
window.WSManager
window.Visibility
```

### Config Keys

Use camelCase:

```json
{
  "lastFollower": {},
  "lastSubscriber": {},
  "maxMessages": 20
}
```

---

## Local Development & Testing

There is no build step, package manager, linter, or automated test runner in this repository (no `package.json`). "Running" the project means serving it through XAMPP and exercising it in a browser:

* Start Apache in the XAMPP control panel.
* Overlay: `http://localhost/StreamAlerts/overlay/` — press keyboard shortcuts (see `overlay/dev/keyboard-tester.js`) to inject fake data per component.
* Debug overlay: `http://localhost/StreamAlerts/overlay/?debug=1` — shows WebSocket state, active pollers, live logs.
* Config panel: `http://localhost/StreamAlerts/config/`
* Health/diagnostics: `http://localhost/StreamAlerts/health/` (add `?format=json` for a machine-readable status of every JSON file: exists / valid / fresh).

There is no unit or e2e test suite checked into the repo. Validation is manual: walk through `docs/testing-checklist.md` (startup, debug panel, each widget's keyboard shortcut, missing/malformed JSON, WebSocket disconnect, OBS reload) after any change. `docs/json-contracts.md` is the source of truth for the required/optional fields of every file under `overlay/data/`; update it whenever a JSON contract changes.

Note: `.claude/agents/qa.md` and `.claude/agents/dev.md` describe a generic stack (Vitest, Playwright, ES modules, DDD folder layout, ESLint/Prettier, npm scripts) that does **not** exist in and does not apply to this repo. Where those agent definitions conflict with the constraints in this file, this file (and the actual codebase) wins — this is a vanilla, moduleless, dependency-free project.

---

## Task Workflow (`Tasks/`)

Feature work is tracked as Markdown files that move between folders instead of an external issue tracker:

```text
Tasks/backlog/   → not started
Tasks/running/   → in progress
Tasks/review/    → awaiting Tech Lead approval
Tasks/done/      → completed
Tasks/archive/   → archived
```

The filesystem location of a task file *is* its status — moving the file is how status changes. Custom slash commands drive this: `/add-task` creates a backlog entry, `/start-task` (PO) picks the next task and moves it to `running`, `/update-task` edits/re-files an existing task. Roles are split across agents in `.claude/agents/` (and mirrored in `.ai/agents/`):

* **po** — grooms `Tasks/`, starts the next task, decides if a review pass is required.
* **dev** — implements the task, then moves it to `Tasks/review/` (if review requested) or `Tasks/done/`.
* **tech-lead** — only acts on tasks in `Tasks/review/`; approves to `Tasks/done/` or bounces back to `Tasks/running/` with concrete corrections.
* **qa** — writes/runs tests and records results on the task file (see caveat above: no test runner is actually wired up yet).

`Tasks/rebuild-from-zero/` is a separate, numbered reference set of specs describing how to reconstruct the whole overlay from scratch feature-by-feature — treat it as historical/architectural reference, not an active backlog.

---

## Debug Mode

Debug mode is enabled via:

```text
?debug=1
```

Example:

```text
http://localhost/StreamAlerts/overlay/?debug=1
```

When debug mode is active:

* show debug panel
* enable debug logs
* show active pollers
* show websocket state
* show component initialization status

Debug mode should never affect production behavior.

---

## Before Finishing Any Task

Always verify:

1. No raw `console.log()` remains
2. No unsafe `innerHTML` with unescaped user data
3. No duplicate polling loops
4. Component still works if JSON file is missing
5. Component still works if JSON is malformed
6. Component still works if WebSocket disconnects
7. Code is compatible with Chromium 90
8. New files are referenced in `index.html`
9. New config keys have defaults
10. README, CLAUDE.md and GEMINI.md stay consistent

---

## Typical Mistakes To Avoid

* Forgetting to expose a component via `window.*`
* Forgetting to add the component to `script.js`
* Using unsupported modern JS syntax
* Using `innerHTML` with Twitch data
* Creating independent `setInterval()` loops
* Forgetting `timestamp` in JSON
* Breaking load order in `index.html`
* Hardcoding dimensions without respecting config
* Rebuilding large DOM trees every second
* Not handling WebSocket disconnects
* Forgetting to keep OBS performance in mind
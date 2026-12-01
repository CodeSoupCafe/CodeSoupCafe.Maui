# Copilot Instructions

## Project: CodeSoupCafe.Maui

This file contains repository-wide instructions that apply to every interaction.

---

## Critical Rules (Always Active)

**These rules apply to EVERY interaction. No exceptions.**

### 1. ASK BEFORE CHANGES

Before making ANY code changes, file edits, or implementations:

1. **ASK THE USER FIRST** - Describe the problem you found and the fix you propose
2. **WAIT FOR CONFIRMATION** - Get explicit approval before proceeding
3. **NO ASSUMPTIONS** - Never assume you understand the issue from limited information
4. **GATHER CONTEXT** - Ask clarifying questions about the crash, error, or behavior

**Only exceptions:**

- Creating new files when explicitly requested by user with clear intent
- Following step-by-step instructions the user has already approved

**If you see an error or crash:**

- Read error logs/stack traces
- Ask: "What's the exact error message?" "When does it occur?" "What changed?"
- Propose a fix and wait for approval
- DO NOT just implement something that "might work"

### 2. CHECK CONTEXT FIRST

Before any spec work:

1. **Discover context** - Use `board` tool to see project state
2. **Search for related work** - Use `search` tool before creating new specs
3. **Never create files manually** - Always use `create` tool for new specs

### 3. USE LEANSPEC TOOLING

When the user says "create a spec" or asks for a specification:

1. **USE THE `lean-spec create` COMMAND** - NEVER create spec files manually
2. **Follow LeanSpec format** - Use the template from `lean-spec create`
3. **Keep it LEAN** - Under 2,000 tokens optimal, NEVER over 5,000

---

## Quick Reference: Core Rules

| Rule              | Summary                                                                                   |
| ----------------- | ----------------------------------------------------------------------------------------- |
| NO UNDERSCORES    | Use `camelCase` for fields, `PascalCase` for types (exceptions: test methods, unused `_`) |
| NO ABBREVIATIONS  | `cancellationToken` not `ct`, `deviceName` not `devName`                                  |
| NO MAGIC STRINGS  | UI text to RESX, code strings to Constants.cs                                             |
| ENUMS NOT STRINGS | `ConnectionStatus.Connected` not `"connected"`                                            |
| PATTERN NAMES     | `BleGateway` not `BleService`, `AudioProcessorChain` not `AudioManager`                   |
| MERMAID ONLY      | No ASCII box art for diagrams                                                             |
| BORDER NOT FRAME  | Always use Border in XAML                                                                 |

---

## On-Demand Skill Loading

**DO NOT load skills by default.** Only load when the task context requires it.

### Skills

| Skill                | Path                                         | When to Load                               |
| -------------------- | -------------------------------------------- | ------------------------------------------ |
| `leanspec`           | `.github/skills/leanspec/SKILL.md`           | Creating, updating, or managing specs      |
| `diagrams`           | `.github/skills/diagrams/SKILL.md`           | Creating architecture diagrams, flowcharts |
| `naming-conventions` | `.github/skills/naming-conventions/SKILL.md` | Writing new code, naming identifiers       |
| `gof-patterns`       | `.github/skills/gof-patterns/SKILL.md`       | Designing classes, choosing patterns       |
| `reactiveui`         | `.github/skills/reactiveui/SKILL.md`         | Working with ViewModels, MVVM              |
| `maui-ui`            | `.github/skills/maui-ui/SKILL.md`            | Writing XAML, UI components                |

### Agents

For complex multi-skill workflows:

| Agent           | Path                              | Purpose                                                  |
| --------------- | --------------------------------- | -------------------------------------------------------- |
| `code-reviewer` | `.github/agents/code-reviewer.md` | Reviews code for naming, patterns, ReactiveUI compliance |
| `spec-writer`   | `.github/agents/spec-writer.md`   | Orchestrates LeanSpec workflow                           |

### How to Load

- **GitHub Copilot**: Skills auto-load based on context description match
- **Claude Code**: Read the skill file before starting the relevant task

Example for Claude Code:

```
Task: "Create a new ViewModel"
Action: Read .github/skills/reactiveui/SKILL.md first
```

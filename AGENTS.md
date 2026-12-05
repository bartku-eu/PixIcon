# AGENTS.md — Pixicon working agreement

This is the entry point for agents working on Pixicon. Read it first, then follow
the linked universal standards and the project-specific specification.

## 1. Universal standards (source of truth)

The universal standards live outside this repository:

```
/workspace/Projects/Agents Standard Developement Workflow/
├── 1.START-PROJECT.md
├── 2.AGENTS.md
├── 3.Project.md
├── 4.Release.md
├── 5.Structure.md
├── 6.Github.md
└── 7.Design.md
```

Read them completely before taking action. Do not duplicate their rules here.
If a referenced file is missing, report it. Do not silently invent replacement rules.

This file (`AGENTS.md`) contains only Pixicon-specific additions and deviations.

## 2. Project-specific specification

- `Project.md` — Pixicon specification (to be kept up to date).
- `README.md` — user-facing overview.
- `docs/` — technical documentation, screenshots, handoff notes.

## 3. Pixicon identity

- Application name: Pixicon.
- Short description: desktop image-to-icon converter (C#, .NET 10, Avalonia).
- Primary UI: Avalonia 12, Light/Dark/System themes, PL/EN localization.
- Development environment: Windows 11 (Linux used for headless verification).
- Targets: Windows x64 (primary), Linux (Debian/Fedora) subject to verification.

## 4. Pixicon-specific rules

- Do not change accepted functionality or approved requirements without permission.
- Do not push to the remote without explicit owner approval.
- Do not publish releases without explicit owner approval.
- Keep `Releases/` out of Git (see `.gitignore`).
- Package layout follows `Structure.md`: EXE at package root, no `App/` wrapper,
  framework-dependent for development/RC, self-contained only for RTM portable.
- ICO entries below 256 px use PNG payloads with full alpha; entry order is
  largest-first for Explorer thumbnails.
- Per-size ICO files and `report.txt` are generated for every package.
- Version is authoritative in `src/Pixicon.Desktop/Pixicon.Desktop.csproj`.

## 5. Known project-specific constraints

- Avalonia assets are embedded (`avares://`); runtime assets live in
  `src/Pixicon.Desktop/Assets/`. Repo-level `assets/icons/` holds the source/supplied icon.
- Localization files are in `src/Pixicon.Desktop/Resources/Languages` (framework-native).
- `tests/` and `tools/` folders created; migration of test/tool code is pending.
- `handoff/` moved to `docs/handoff/`.

## 6. Deviations from universal standards

Recorded deviations (see `Project.md` section 15 for rationale):

| Area | Standard | Current Pixicon | Status |
|---|---|---|---|
| Standard docs | six files in root | none existed | being added |
| `tests/` | under `tests/` | external (`/tmp`) | folders created; migration pending |
| `tools/` | scripts under `tools/` | scripts in `.github/workflows` | folders created; migration pending |
| Package layout | EXE in root, no `App/` | `App/` wrapper + ZIP | **migrated** (EXE at root, `lang/`) |
| `.gitignore` | ignore `Releases/` | not ignored | **fixed** |
| Design dimensions | 640×420 min, 40 title bar, 20/16 padding | 800×560, 44, 14/4 | documented exception (150% DPI) |
| Versioning | pre-RTM towards 1.0.0 | 1.1.5-rc.1 (post-1.0) | 1.0.0 already shipped |

Any new deviation must be documented in `Project.md` and approved by the owner.
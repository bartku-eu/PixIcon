# Structure.md — Pixicon repository and distribution layout

> Universal layout rules: `/workspace/Projects/Agents Standard Developement Workflow/5.Structure.md`.
> This file records only Pixicon-specific decisions and deviations.

## 1. Repository root

```text
Pixicon/
├── AGENTS.md
├── Project.md
├── Structure.md
├── Release.md
├── Github.md
├── Design.md
├── START-PROJECT.prompt.md
├── README.md
├── .gitignore
├── Pixicon.sln
├── assets/
│   └── icon.png
├── docs/
│   ├── screenshots/
│   └── handoff/
├── src/
│   └── Pixicon.Desktop/
├── tests/               # planned (not yet present)
├── tools/               # planned (not yet present)
└── Releases/            # untracked by default
```

## 2. Source layout

- Application source: `src/Pixicon.Desktop/`.
- Avalonia resources: `src/Pixicon.Desktop/Assets/` (`pixicon.ico`, `pixicon.png`).
- Localization: `src/Pixicon.Desktop/Resources/Languages/` (framework-native Avalonia
  resources). Standard suggests `localization/` in root; Avalonia's `avares://` and
  `CopyToOutputDirectory` make the current location safer and more maintainable.
  **Deviation accepted.**
- Tests: currently external (`/tmp/pixvm`, `/tmp/pixshot`). Planned migration to
  `tests/` (see `Project.md` section 14).
- Tools: currently ad-hoc. Planned migration to `tools/`.

## 3. Assets

- Supplied project icon: `assets/icons/icon.png` (256×256).
- Source icon set (external): `/workspace/Projects/Icons/ico/pixicon*.ico`,
  `/workspace/Projects/Icons/png/pixicon-*.png`.
- Avoid duplicate copies; `pixicon.ico` and `pixicon.png` in `src/Pixicon.Desktop/`
  are the runtime copies required by Avalonia resources.

## 4. Published application folder

Current layout (dev/RC):

```text
Releases/Pixicon-<Version>/
├── App/
│   ├── Pixicon.Desktop.exe
│   ├── Pixicon.Desktop.dll
│   ├── ... runtime files
│   └── Resources/Languages/
├── Start Pixicon.cmd
├── README-RC.txt
└── (optional) Pixicon.lnk
```

**Deviation from standard:** the standard prefers EXE at package root without an
`App/` wrapper. Pixicon currently uses the wrapper because of the established
publish procedure and the `.lnk` target. Migration to root-level EXE is planned
(see `Project.md` section 14 and the migration plan).

Target layout (after migration):

```text
Releases/Pixicon-<Version>/
├── Pixicon.Desktop.exe
├── Pixicon.Desktop.dll
├── ... runtime files
├── Resources/Languages/
├── Start Pixicon.cmd
└── README-RC.txt
```

Language resources stay in `Resources/Languages` (framework-native). No `lib/`,
`assets/` or `config/` folders are needed because Avalonia embeds assets and
user settings live in `%APPDATA%/Pixicon/`.

## 5. Configuration and user data

- User settings: `%APPDATA%/Pixicon/settings.json` (JSON, indented).
- No portable mode; no secrets.
- Packaged templates: none.

## 6. Git exclusions

See `.gitignore`. Currently excluded: `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`,
`*.suo`, `*.log`, `publish/`, `/artifacts/`.

**To be added:** `Releases/`, `desktop.ini`, `handoff/` (if retained).

## 7. Naming and consistency

- Application name: Pixicon (consistent across project, assembly, package).
- Paths use forward/backward slashes compatible with Windows; Avalonia `avares://`
  URIs require consistent casing.
- Verify relative asset paths from the published application, not only from the
  development working directory.
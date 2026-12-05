# Pixicon tools

- `build.ps1` — build the solution in Release.
- `publish.ps1` — publish the Windows x64 framework-dependent package to `Releases/Pixicon-<Version>/`.
- `capture-screenshots.ps1` — run the Avalonia.Headless screenshot harness.
- `verify-ico.ps1 <file.ico>` — list the entries in an ICO file.

Run all scripts from the repository root or let them resolve the root via `$PSScriptRoot`.

Planned migration:
- `tests/Pixicon.Desktop.Tests` — functional and file-level tests.
- `tests/Pixicon.UiTests` — headless UI tests and screenshots.

Do not store secrets or machine-specific paths in committed scripts.
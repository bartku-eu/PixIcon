# Pixicon tests

This folder will contain automated tests for Pixicon.

Planned contents:
- `Pixicon.Desktop.Tests` — unit and service tests (icon export, batch export,
  preferences migration, single-save mode).
- `Pixicon.UiTests` — Avalonia.Headless UI tests and screenshot capture.

Current test harnesses live outside the repository (`/tmp/pixvm`, `/tmp/pixshot`)
and are being migrated here. Do not add generated test output (`bin/`, `obj/`,
screenshots) to version control.

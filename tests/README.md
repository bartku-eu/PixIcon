# Pixicon tests

- `Pixicon.Desktop.Tests/` — functional, file-level and migration tests.
  Run: `dotnet run --project tests/Pixicon.Desktop.Tests/Pixicon.Desktop.Tests.csproj`
- `Pixicon.UiTests/` — Avalonia.Headless screenshot harness.
  Run: `dotnet run --project tests/Pixicon.UiTests/Pixicon.UiTests.csproj`

Both projects reference `src/Pixicon.Desktop/Pixicon.Desktop.csproj`.

Do not commit generated output (`bin/`, `obj/`, screenshots) — see `.gitignore`.
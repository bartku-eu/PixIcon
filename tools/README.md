# Pixicon tools

- `allocate_build_id.py` — allocate the next project-wide `YYMMDDNNN` Build ID
  and persist it atomically to tracked `build-state.json` under an exclusive
  lock (`build-state.lock` is ignored). Stops on missing, malformed or
  inconsistent state. Requires Python 3.10+.
- `build.ps1` — allocate a Build ID before compiling, build `Pixicon.sln` in
  Release with that ID and phase, update `build-state.json` result and append to
  `artifacts/build-log.txt`. Parameters: `-Phase RC` (default), `-Configuration
  Release`, optional `-BuildId <ID>` when an ID was already allocated.
- `publish.ps1` — allocate a Build ID (or accept `-BuildId`) before publishing
  `src/Pixicon.Desktop` to `artifacts/Pixicon-<Phase>-<BuildID>/` for Windows
  x64 framework-dependent output; pass `-SelfContained` for the
  `...-self-contained/` sibling folder. Removes `.pdb` files, verifies required
  files, refuses to overwrite an existing artifact and logs the result to
  `artifacts/build-log.txt`. After a successful publish it rotates local
  build folders, keeping the current Build ID and two previous ones.
- `rotate_artifacts.py` — keep local `artifacts/` tidy: retain the newest
  Build IDs (default `--keep 3`), count `-self-contained` variants as part of
  the same Build ID, and support `--dry-run` and `--protect <BuildID>`.
  Only matching local build folders are touched; `build-log.txt`, unrelated
  items and `artifacts/milestones/` are never removed.
- `capture-screenshots.ps1` — run the Avalonia.Headless screenshot harness.
- `verify-ico.ps1 <file.ico>` — list the entries in an ICO file.

Run all scripts from the repository root or let them resolve the root via
`$PSScriptRoot`.

Related commands:

```powershell
python tools/allocate_build_id.py --phase RC
dotnet build Pixicon.sln -c Release
dotnet run --project tests/Pixicon.Desktop.Tests/Pixicon.Desktop.Tests.csproj -c Release --no-build
dotnet run --project tests/Pixicon.UiTests/Pixicon.UiTests.csproj -c Release --no-build
```

Direct `dotnet build`/`dotnet publish` invocations allocate a Build ID through
the `AllocateBuildId` MSBuild target when `BuildId` is not supplied, but use the
scripts for normal builds so the result is recorded. `artifacts/` is ignored by
Git. There is no `Releases/` folder; already allocated IDs are never reused.
Only the latest three local Build IDs are retained; approved milestone
packages, when authorized, are kept separately under `artifacts/milestones/`
and are excluded from rotation.
Do not store secrets or machine-specific paths in committed scripts.

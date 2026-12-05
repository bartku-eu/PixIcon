# Release.md — Pixicon development phases, versioning and releases

> Universal rules: `/workspace/Projects/Agents Standard Developement Workflow/4.Release.md`.
> This file records only Pixicon-specific phases, versions and packaging notes.

## 1. Current phase and version

- **Phase:** RC (Release Candidate).
- **Version:** 1.1.5-rc.1.
- **Status:** Production testing candidate (Windows x64, framework-dependent).

## 2. Versioning

- Pixicon shipped 1.0.0 and is now in the 1.1.x line.
- Pre-release identifiers use SemVer: `1.1.5-rc.1`.
- One authoritative version source: `src/Pixicon.Desktop/Pixicon.Desktop.csproj`
  (`<Version>`), with fallback in `MainWindowViewModel.GetVersion()`.
- Do not reset or invent versions; continue the existing 1.1.x line.

## 3. Stage packages

Development and RC packages:

- Windows x64, Release, framework-dependent.
- Placed under `Releases/<AppName>-<Version>/`.
- Currently uses an `App/` wrapper and a `.zip` archive (owner-requested for
  testing). Standard prefers EXE at package root and no ZIP for RC by default;
  migration to root-level layout is planned.
- `.lnk` shortcut is included for local convenience; its absolute path is only
  valid on the developer machine.

## 4. RC platform selection

Owner selected: **Windows only**, framework-dependent.

## 5. RTM (not started)

- Scope, installer format and portable ZIP decisions are pending owner approval.
- RTM requires explicit owner approval before publication.

## 6. Packaging procedure (current)

1. `dotnet publish src/Pixicon.Desktop/Pixicon.Desktop.csproj -c Release -r win-x64 --self-contained false -p:ApplicationIcon=pixicon.ico -o Releases/Pixicon-<Version>/App`
2. Remove native `.pdb` files (`libSkiaSharp.pdb`, `libHarfBuzzSharp.pdb`).
3. Create `Start Pixicon.cmd` and `README-RC.txt` in the package root.
4. Verify EXE icon (`wrestool`), deps version, runtime config, languages.
5. Run headless screenshot suite.
6. Prepare ZIP if requested by owner.

## 7. Cleanup

- Remove only regenerable temporary files and stale outputs.
- Keep the latest useful local test package.
- Never delete the current package under test.
- Do not delete global SDKs or NuGet caches.
- Preserve final RTM assets when created.

## 8. Release report

Every completed stage report includes: phase and version, selected platforms and
formats, implemented work, acceptance criteria, build/test results, screenshots,
known issues, package paths, Git status and whether owner acceptance is pending.
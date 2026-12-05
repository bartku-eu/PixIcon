# Github.md — Pixicon repository, commit and publication rules

> Universal rules: `/workspace/Projects/Agents Standard Developement Workflow/6.Github.md`.
> This file records only Pixicon-specific repository details.

## 1. Repository

- Remote: `https://github.com/baciany/PixIcon.git`.
- Branch: `main`.
- Visibility: not verified; assumed private per standard.
- Do not make public, transfer or change access without explicit approval.

## 2. Branching and local work

- Use `main` as the primary branch.
- Keep incremental work local while a stage is in progress.
- Do not push every small fix or incomplete intermediate change.
- Do not force-push, rewrite shared history or delete remote branches without
  explicit approval.

## 3. Stage acceptance, commit and push

- Owner approval is required before committing a stage as accepted.
- After approval: inspect `git status`, review the full diff, ensure no secrets,
  `bin/`, `obj/`, cache, user data or release output are included.
- Create a coherent commit; push to `origin/main`; verify push result.
- Only after successful push verification may the next stage begin.
- If the owner instructs not to push, keep commits local and report that.

## 4. Commit quality

- Use meaningful, focused commit messages.
- Do not include secrets, local configuration, temporary screenshots or build
  output.
- Do not amend or rewrite already-pushed commits without explicit authorisation.

## 5. Tags and GitHub Releases

- Do not create GitHub Releases or upload binaries automatically.
- Create and publish the final RTM GitHub Release only after explicit owner
  approval.
- Keep tags consistent with the application version.

## 6. README structure

Current README includes: logo/title, screenshots, features, run, build/publish.
At RC/RTM, add: current phase/status/version, concise prerequisites and downloads,
documentation and support links when real destinations are supplied.

## 7. Safety checklist before push

- [ ] Owner accepted the stage.
- [ ] `git status` inspected.
- [ ] Diff reviewed.
- [ ] Correct branch and remote confirmed.
- [ ] No secrets or credentials included.
- [ ] No unintended `bin`, `obj`, cache, user data or release output included.
- [ ] Relevant build/tests completed and reported.
- [ ] Commit message accurately describes the stage.
- [ ] Push result verified (when pushing).
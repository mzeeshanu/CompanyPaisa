# Development Workflow & Release Drill

This document defines the standard engineering workflow for **CompanyPaisa** across **Lauhati** (`gondal-labs` / `CP`) and **GitHub**.

## 1. Planning & Board Hygiene (Lauhati)
- Every multi-ticket initiative is tracked as an **Epic** (`CP-<N>`) with focused child **Stories**, **Tasks**, or **Bugs** linked via `parent`.
- Assign each ticket to its accountable owner (`Zeeshan Umar`) and set `working_bot` when an assistant executes the work.
- Keep board columns accurate:
  - **To Do** → ready to pick up
  - **In Progress** → actively being implemented on the Epic branch
  - **Review** → implemented, locally verified, and included in an open PR
  - **Done** → merged into `main` and verified green

## 2. Branching Strategy (One Feature Branch per Epic)
- Always branch from an up-to-date `main`:
  ```bash
  git checkout -b epic/cp-<epic-number>-<short-slug> main
  ```
- **All child tickets under an Epic are committed onto that single Epic feature branch**—one clean, focused commit per ticket (referencing the ticket key in the commit message, e.g. `Build minimalistic full-width Landing Page (CP-135)`).
- Do **not** push or open a PR mid-Epic; wait until **every ticket under the Epic is implemented and committed**.

## 3. Local Verification & Self-Review (Before Pushing)
Before pushing an Epic branch to GitHub:
1. **Self-review the full diff** (`git diff main...HEAD`) for correctness, accessibility, responsive layout, dead code, and unintended changes.
2. **Run the exact CI checks locally**:
   ```bash
   # .NET tests
   dotnet test CompanyPaisa.slnx -c Release -p:SkipSpaBuild=true

   # React / TypeScript production build
   cd src/CompanyPaisa.Web && npm run build
   ```
3. Verify zero TypeScript errors, zero failing tests, and clean `git status`.

## 4. Pull Request, CI & Deployment
- Once all tickets under the Epic are complete and local verification passes:
  1. Push the Epic branch to `origin`:
     ```bash
     git push -u origin epic/cp-<epic-number>-<short-slug>
     ```
  2. Open **one Pull Request** into `main` summarizing the Epic, listing every child ticket (`CP-...`), and recording local verification results.
  3. Link the PR URL to the Epic and all child tickets in Lauhati and move them to **Review**.
  4. Wait for **GitHub Actions CI** (`.github/workflows/ci.yml`) to pass (when GitHub Actions budget permits).
  5. **Only after self-review and all CI checks are green**, merge to `main` **without squashing the PR** (`gh pr merge --merge --delete-branch`) so every ticket's individual commit stays preserved in `main`'s git history (only squash multiple fixup commits belonging to the *same* ticket before pushing). Merging triggers Railway deployment; then move the Epic + child tickets to **Done**.

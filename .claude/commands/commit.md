---
description: Propose a conventional commit for the current changes; commit only on the developer's explicit say-so
argument-hint: [scope or hint]
---

Only commit when the developer has explicitly asked for a commit. Otherwise stop after step 4 and present the
proposal. Never push unless separately asked.

1. Run `git status` and `git diff --staged`. If nothing is staged, show `git diff --stat` and propose what to stage.
2. Stage **by path** (`git add apps/api/src/... docs/...`), never `git add -A` or `git add .`: another session may
   be working in the same tree. Leave unrelated changes unstaged and say so.
3. Check the staged set: no `.env`, no credentials, no generated output (`bin/`, `obj/`, `dist/`), no stray debug code.
4. Write the message:
   - Subject: `type(scope): imperative summary`, lowercase, at most ~72 characters.
     Types: `feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `build`, `ci`, `chore`.
     Scopes: `api`, `admin`, `api-client`, `notes` or another feature name, `ai`, `deploy`, `ci`, `docs`, `template`.
   - Body only when the reason is not obvious from the subject: 1–4 short lines saying what was wrong and what
     changed. No file lists, no test tallies, no narration of how you found it.
   - No AI attribution of any kind: no `Co-Authored-By` trailer, no "Generated with" footer.
5. After approval, `git commit -m "<subject>" [-m "<body>"]`. The commit hook builds and tests what the commit
   touches and blocks on failure; fix the cause, never bypass it (`--no-verify` is blocked).
6. Report the commit hash and subject.

---
name: open-pr
description: Open a pull request the PaperMath way, with a review of the diff, evidence for each "Done when" item, a correct title and green checks. Use when asked to open, create or raise a pull request.
argument-hint: PPM-12
---

# Open a pull request

The process is in `docs/sdlc.md`. A pull request is public, so open one only when the owner asked for it. Never merge it.

## 1. Review the change

Read `git diff origin/main...HEAD` as if another person wrote it:

- Does each change belong to this issue? Move the rest to another branch.
- Is it still small? If it is over the limit in `docs/sdlc.md`, tell the owner how it can be split.
- Does new logic have tests? Are the docs up to date in the same change?
- Does it follow "Rules for AI coding assistants" in `AGENTS.md`? Look for a correct answer that comes from AI, and for a name, photo or secret.

For a change with logic, use the `code-review` skill too. Fix what you find.

## 2. Collect evidence

Use the `evidence` skill. If an item is not done, stop and ask the owner.

## 3. Write

Commit everything first. Then fill in `.github/pull_request_template.md` and save it as `.sdlc/pr/<KEY>.md`. Git ignores this folder.

- Write for a reader who cannot open Jira.
- Put the evidence table under "How it was tested".
- Tick a box only if it is true.

## 4. Open

Push the branch. Then run this alone, in this form. The hook stops other forms, because it cannot check them:

```bash
gh pr create --title "feat(api): add worksheet endpoint (PPM-12)" --body-file .sdlc/pr/PPM-12.md
```

A hook checks the title, the evidence and the branch, and runs `pnpm check`. This can take some minutes. If it stops you, fix the cause. Do not look for a way around it.

## 5. After

- Give the owner the link. If there are files in `.sdlc/evidence/<KEY>/`, give their paths too, because the owner must add them to the pull request in the browser.
- Move the Jira issue to In Review.
- Suggest that the owner types `/steward`, which is built into Claude Code. It watches the pull request and fixes failed checks and review comments. Only the owner can start it. If a fix changes what was tested, update the evidence table.
- Ask the owner to tell you when it is merged, and then use the `after-merge` skill.

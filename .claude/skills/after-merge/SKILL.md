---
name: after-merge
description: Finish an issue after its pull request is merged, by checking the result on main, updating the Jira issue, and finding docs that are now out of date. Use when the owner says that a pull request is merged, or asks to close or finish a PPM issue.
argument-hint: PPM-12
---

# Finish an issue after the merge

The process is in `docs/sdlc.md`. The aim is that the code, the docs and Jira say the same thing.

Issue: $ARGUMENTS. If this is empty, use the key in the branch name.

## 1. Check the merge

- Run `gh pr list --state all --search "<KEY> in:title" --json number,title,state,mergedAt,url`. If a pull request for this issue is not merged, say so and stop. Never merge it.
- Run `git fetch`, and check that CI on `main` is green for the merge commit. If it is red, tell the owner first. That is more important than the rest.

## 2. Update Jira

Read the "Done when" list again, and compare it with the evidence in the pull request and with `main`.

- **Every item is done:** move the issue to Done. Add a short comment with the link to the pull request, and anything that is different from the plan.
- **An item is not done:** leave the status as it is, and tell the owner which item is missing. The owner decides if it stays here or becomes a new issue.
- **The screen is different from the agreed wireframe:** tell the owner. Do not change the wireframe to hide it.

Then look at the other issues:

- Does an issue that waited for this one have the right text and order? Say what should change.
- Did the work or the review leave something for later? Propose an issue for it.
- Was this the last open issue in the epic? Say that the phase can end, and remind the owner of the "Learn" step.

The status and the comment are part of this skill. Ask before you create an issue or change the text of one.

## 3. Update the docs

Most docs change in the same pull request as the code. This step finds what became out of date because of the merge. Search `AGENTS.md`, `README.md` and `docs/` for:

- the key of the issue
- words such as "planned", "not built yet", "exist today" and "nothing is deployed yet"
- the roadmap in `AGENTS.md` and the phases in `docs/plan.md`, if the phase ended

If nothing is out of date, say so and do not change a file. If something is, make a branch from `origin/main`, such as `docs/PPM-12-after-merge`, fix only that, and use the `open-pr` skill when the owner agrees. Use the same Jira key. The issue can stay in Done.

## 4. Clean up

Ask the owner before you remove the worktree and the local branch. Leave the worktree first, and remove it without `--force`. If Git stops, show the owner what is not committed. Look in its `.sdlc/evidence/` too, because Git does not warn about ignored files. A squash merge makes new commits, so `git branch -d` can say that the branch is not merged. Before you use `-D`, check that the branch has no commit that was made after the merge.

## 5. Report

Say in a few lines: the status in Jira, which docs changed or that none had to, and the next issue that is ready to start.

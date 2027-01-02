# How we build PaperMath

This page shows how an idea becomes a release. It is made for a very small team: one person, with help from AI coding assistants ([ADR 0002](adr/0002-ai-assisted-development.md)).

## Where things live

Each fact has one home. Other places link to it and do not copy it.

| Place                                                                            | What it holds                                                                                | Question it answers                          |
| -------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------- | -------------------------------------------- |
| [Jira project `PPM`](https://nedduong.atlassian.net/jira/software/projects/PPM/) | Epics, stories, tasks and bugs, with their wireframes and status                             | What is next?                                |
| This repository                                                                  | Code, tests, the [plan](plan.md), design, research, test results, ADRs and this process page | What do we build, why, and how does it work? |
| GitHub                                                                           | Pull requests, checks and releases                                                           | Is this change correct?                      |

Jira is private, so its links need an invitation. This repository is public. Do not copy private notes into it, and explain each change in the pull request so that it makes sense without Jira.

## The steps

1. **Plan.** The [PaperMath plan](plan.md) has Phase 0 for the setup and six product phases. Each phase is an epic in Jira.
2. **Define.** Write a story or task under the epic, with a "Done when" list. If it changes a screen or a printed page, add a wireframe to the issue and discuss it there. If a bigger design is not clear, such as login, write a page in `docs/design/` first and link it.
3. **Build.** Move the issue to In Progress. Make a branch from `main` with the Jira key in its name, in its own [worktree](#one-worktree-for-each-issue).
4. **Check.** Open a pull request and move the issue to In Review. CI runs, and the owner reviews the change, also when an AI assistant wrote it.
5. **Merge.** The owner squash merges when the checks are green. Then move the issue to Done, and check that the docs and the other issues are still correct. A docs fix after the merge is a small pull request with the same Jira key.
6. **Release.** Deploy to Azure from GitHub Actions, with approval for production. _Planned in [PPM-32](https://nedduong.atlassian.net/browse/PPM-32) and [PPM-17](https://nedduong.atlassian.net/browse/PPM-17)._
7. **Learn.** At the end of a phase, write the result in `docs/` and update the plan. A problem on the live site becomes a bug in Jira.

Write detailed stories only for the current phase and the next one. Later phases stay as epics.

## Branches and environments

`main` is the only long-lived branch. There are no `develop`, `staging` or `production` branches. An environment is a place we deploy to, not a branch.

_This is the plan for [PPM-32](https://nedduong.atlassian.net/browse/PPM-32) and [PPM-17](https://nedduong.atlassian.net/browse/PPM-17). Nothing is deployed yet._

| Environment | What runs there                           | When it changes          |
| ----------- | ----------------------------------------- | ------------------------ |
| Development | Your branch, in the dev container         | While you work           |
| Staging     | The image built from `main`               | After each merge         |
| Production  | The same image that was tested in staging | After approval in GitHub |

- **One image:** build it once from `main` and move the same image to the next environment. Do not build it again for production.
- **Production first:** the first deployment has only production, and the approval is there from the first day. Add staging before the app stores the progress of real children.
- **Test data:** staging has only made-up data. Never copy production data to it.
- **Infrastructure:** the same Bicep files create each environment, with different settings.
- **Rollback:** deploy the previous image again. A database change must also work with the previous image.
- **Urgent fix:** use a `fix/…` branch and a pull request, as for any other change.

## One worktree for each issue

A Git worktree is a second folder of the same repository, with its own branch. Code for an issue is written in its own worktree by default, so two issues cannot change the same files at the same time. A small change to the docs can stay in the main folder.

```bash
git fetch
git worktree add -b feat/PPM-12-worksheet-endpoint .claude/worktrees/PPM-12 origin/main
cd .claude/worktrees/PPM-12 && pnpm install
```

- **Place:** always `.claude/worktrees/<KEY>`. Git ignores this folder. A folder outside the repository is lost when the dev container is rebuilt.
- **Notes:** each worktree has its own `.sdlc/` folder.
- **After the merge:** remove it with `git worktree remove .claude/worktrees/<KEY>`. Git stops if there are changes that are not committed. Do not use `--force`.

A worktree separates files, packages and build results. It does not separate ports, databases or Azure. When the app has them, each worktree needs its own ports and its own database, and local work uses a fake AI service.

## The Jira key connects everything

Use the key of the issue in these places:

| Where              | Example                                      |
| ------------------ | -------------------------------------------- |
| Branch             | `feat/PPM-12-worksheet-endpoint`             |
| Pull request title | `feat(api): add worksheet endpoint (PPM-12)` |
| ADR                | a link to the issue, if there is one         |

The pull request title becomes the commit message on `main`. A check fails if the key is missing. Small jobs need an issue too, but one line is enough.

## Issue types

| Type  | Use it for                                |
| ----- | ----------------------------------------- |
| Epic  | One phase of the plan                     |
| Story | Something a parent or child can do or see |
| Task  | Work that users do not see, such as CI    |
| Bug   | Something that does not work as it should |

We do not use the Feature type, because a story does the same job.

## Status

| Status      | Meaning                                           |
| ----------- | ------------------------------------------------- |
| Draft       | An idea. It has no "Done when" list yet           |
| To Do       | Defined with a "Done when" list, but not started  |
| In Progress | Someone is working on it. Keep this to one or two |
| In Review   | There is an open pull request                     |
| Done        | Merged, and the "Done when" list is complete      |
| Closed      | We decided not to do it. A comment says why       |

## Ready and done

An issue is **ready to start** when:

- it has a "Done when" list, and a person can check each item
- nothing blocks it
- it is small
- it has a wireframe that the owner agreed to, if it changes a screen or a printed page
- it says which AI test must pass, if it changes how AI reads or writes

**Small** means one pull request with one result that can be merged alone. Most changes are about 100 lines of code, and about 300 is the most. Tests, docs and generated files do not count. As a guide, it also has at most five "Done when" items and one day of work. If it is bigger, split it. The owner can accept a bigger issue, with a reason.

An issue is **done** when:

- the "Done when" list is complete
- the checks are green and the change is on `main`
- new logic has tests
- the pull request has evidence for each item in the list
- the docs are up to date in the same pull request
- after the site is live: the change works there

## Evidence

Under "How it was tested", the pull request has one row for each "Done when" item: what proves it, and the result. A test, a screenshot and real output are evidence. "It should work" is not.

- **Unit tests** run before every pull request.
- **End to end tests** run before a pull request that changes the app, and again after the merge. They cover the full loop, so a new feature cannot break an old one without notice. _They start with the first screen._
- **An item that is not finished** stays in the table, marked as not done.

Evidence uses only made-up data.

## Automatic help

Claude Code helps with these rules. This is called harness engineering: rules, tools and checks around an AI assistant, so that its work is reliable. The rules are on this page, and the files in `.claude/` only apply them. Another tool, or a person, follows the same rules by hand.

| Step   | Help                       | What it does                                                                                        |
| ------ | -------------------------- | --------------------------------------------------------------------------------------------------- |
| Define | Skill `/ticket-ready`      | Checks that an issue is ready and small, and proposes a split                                       |
| Define | Skill `/wireframe`         | Draws the screen or the printed page in the Jira issue                                              |
| Build  | Hook before a code edit    | Stops the edit if the branch has no Jira key or the issue has no readiness check                    |
| Check  | `pnpm check`               | Runs all checks in one command, for people too                                                      |
| Check  | Skill `/evidence`          | Finds or writes the proof for each "Done when" item                                                 |
| Check  | Skill `/open-pr`           | Reviews the change, collects the evidence and opens the pull request                                |
| Check  | Hook before `gh pr create` | Stops the pull request if the title, the branch, the evidence or a check in `pnpm check` is wrong   |
| Check  | Built-in `/steward`        | Watches the open pull request and fixes failed checks and review comments. Only the owner starts it |
| Merge  | Skill `/after-merge`       | Checks `main`, updates the Jira issue and finds docs that are out of date                           |

The hooks are a reminder, not a lock: they see only what Claude Code does. CI and the review by the owner are still the real checks.

Notes about an issue that is in progress are in `.sdlc/`, which Git ignores.

## Privacy

Never put a child's name, a worksheet photo or a secret in Jira or GitHub.

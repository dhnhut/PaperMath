# How we build PaperMath

This page shows how an idea becomes a release. It is made for a very small team: one person, with help from AI coding assistants ([ADR 0002](adr/0002-ai-assisted-development.md)).

## Where things live

Each fact has one home. Other places link to it and do not copy it.

| Place                                                                            | What it holds                                                                                | Question it answers                          |
| -------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------- | -------------------------------------------- |
| [Jira project `PPM`](https://nedduong.atlassian.net/jira/software/projects/PPM/) | Epics, stories, tasks and bugs, with their status                                            | What is next?                                |
| This repository                                                                  | Code, tests, the [plan](plan.md), design, research, test results, ADRs and this process page | What do we build, why, and how does it work? |
| GitHub                                                                           | Pull requests, checks and releases                                                           | Is this change correct?                      |

Jira is private, so its links need an invitation. This repository is public. Do not copy private notes into it, and explain each change in the pull request so that it makes sense without Jira.

## The steps

1. **Plan.** The [PaperMath plan](plan.md) has Phase 0 for the setup and six product phases. Each phase is an epic in Jira.
2. **Define.** Write a story or task under the epic, with a "Done when" list. If the design is not clear, write a page in `docs/design/` first and link it.
3. **Build.** Move the issue to In Progress. Make a branch from `main` with the Jira key in its name.
4. **Check.** Open a pull request and move the issue to In Review. CI runs, and the owner reviews the change, also when an AI assistant wrote it.
5. **Merge.** Squash merge when the checks are green, and move the issue to Done.
6. **Release.** Deploy to Azure from GitHub Actions, with approval for production. _Planned in [PPM-17](https://nedduong.atlassian.net/browse/PPM-17)._
7. **Learn.** At the end of a phase, write the result in `docs/` and update the plan. A problem on the live site becomes a bug in Jira.

Write detailed stories only for the current phase and the next one. Later phases stay as epics.

## Branches and environments

`main` is the only long-lived branch. There are no `develop`, `staging` or `production` branches. An environment is a place we deploy to, not a branch.

_This is the plan for [PPM-17](https://nedduong.atlassian.net/browse/PPM-17). Nothing is deployed yet._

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

An issue is **ready to start** when it has a "Done when" list and nothing blocks it.

An issue is **done** when:

- the "Done when" list is complete
- the checks are green and the change is on `main`
- new logic has tests
- the docs are up to date in the same pull request
- after the site is live: the change works there

## Privacy

Never put a child's name, a worksheet photo or a secret in Jira or GitHub.

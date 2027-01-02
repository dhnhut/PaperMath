---
name: evidence
description: Prove that a change does what its Jira issue says and breaks nothing else, with unit tests, end to end tests, screenshots or real output for each "Done when" item. Use after the code is written and before a pull request, or when asked to verify, show proof or run the end to end tests.
argument-hint: PPM-12
---

# Collect evidence

The rules are in `docs/sdlc.md`, under "Evidence". The result is a table with one row for each "Done when" item.

Issue: $ARGUMENTS. If this is empty, use the key in the branch name.

## 1. List

Read the "Done when" list in Jira again, because it can be different from your note in `.sdlc/ready/`. Use the words from the list, also for the items that are not finished.

## 2. Choose the proof

Use the first one that fits:

| The item is about                           | Proof                                                            |
| ------------------------------------------- | ---------------------------------------------------------------- |
| Numbers, answer keys or scoring             | A unit test in `tests/`                                          |
| Something a parent or child does in the app | An end to end test, and a screenshot of the last step            |
| A printed page                              | The real PDF, made by the program. Open it and look at each page |
| How well AI reads or writes                 | The result of the AI test, before and after the change           |
| Setup, CI or docs                           | The command and its real output                                  |

A test must check the result that the item describes, not only that the page opens. To be sure that it can fail, break the code for a moment, see the test fail, and put the code back.

If an item has no test and can have one, write it now.

## 3. Run

1. Run `pnpm check`. It runs every check. It also runs the end to end tests when the root `package.json` has an `e2e` script and the app changed.
2. The end to end tests must cover the full loop, not only the new part: choose, print, scan, score, next step. This shows that the flow still works.
3. Save screenshots and PDFs in `.sdlc/evidence/<KEY>/`. Git ignores this folder. Open each one and look at it before you use it as proof.

If there is no `e2e` script yet, write "no end to end tests yet" and do not claim that the flow was tested. The first issue that adds a screen must add Playwright and this script.

Use only made-up data. Never use a real child's name, page or photo.

## 4. Report

```markdown
| Done when                                        | Evidence                                             |
| ------------------------------------------------ | ---------------------------------------------------- |
| An answer with low confidence goes to the parent | The test `Low_confidence_asks_the_parent` passes     |
| The PDF is clear in black and white              | I looked at all 4 pages of the PDF. Screenshot below |
| The site is private                              | **Not done:** nothing is deployed yet                |
```

Say what you ran and what you saw. If something failed or was not run, write that in its row. Never write "passes" for a test that you did not run on this version of the code.

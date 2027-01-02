# ADR 0002: Build with AI coding assistants

- **Status:** accepted
- **Date:** 2027-01-02
- **Jira:** [PPM-29](https://nedduong.atlassian.net/browse/PPM-29)

## Context

One person builds PaperMath, with help from AI coding assistants. An assistant writes code quickly, but the code can be wrong and still look right. The repository is public, and the app will hold data about children.

This page is about how we build the app. How the app itself uses AI is in the [guiding principles](../../AGENTS.md#guiding-principles).

## Decision

- AI assistants may write code, tests and docs.
- Their work follows the same [process](../sdlc.md) as all other work. There is no shortcut for AI.
- The owner reviews every pull request and decides when to merge it.
- The rules for assistants are in [AGENTS.md](../../AGENTS.md#rules-for-ai-coding-assistants), not in the settings of one tool. Claude Code is the tool we use now.

## Why

- One process is simpler than two, and every change has the same history.
- Small pull requests and automatic checks make mistakes easier to find.
- Rules in the repository are reviewed like code, and we can change the tool and keep them.

## Results of this choice

- Work is slower than letting an assistant change `main` directly.
- `AGENTS.md` must stay correct, because assistants follow it.
- **Risk:** the owner is the only human reviewer, so a mistake can pass both the assistant and the review. Tests and small changes make this less likely, but do not remove it.

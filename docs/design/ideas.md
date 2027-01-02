# Ideas for later

These are ideas, not decisions. Nothing here is built. When we choose one, it gets a Jira issue and moves to the [plan](../plan.md) or its own design page.

## Choose the next topic (phase 2 or later)

The first version can simply show the weak topics. A better version could:

- Estimate the child's level in each skill, with Elo or Bayesian Knowledge Tracing. Both are plain code, cheap to run and possible to explain to a parent.
- Pick questions that the child gets right about 70 to 80% of the time.
- Bring back old skills for review after some time.

This belongs in `PaperMath.Core`, because it needs no AI.

## Hints in three levels (phase 4)

The parent reads the hints to the child. A hint never gives the final answer.

1. A small nudge.
2. The strategy.
3. A worked example with different numbers.

## Hint safety (phase 4)

- Code checks each hint before the parent sees it. The hint must not contain the answer, also not in another form, such as 0.5 and 1/2.
- If a hint fails the check, the app shows a safe hint from a template.
- A test set checks the hints after every prompt change, also for reading level and tone.

## Mistake patterns (phase 4)

Rules in code find common mistakes, such as forgetting to carry. AI can then explain the pattern to the parent in plain words. The parent learns why the answers are wrong, not only how many.

## AI quality numbers (phase 3 or later)

Track these numbers for each release, next to the reading accuracy from the [reading test](reading-test.md):

- cost for each worksheet
- response time (p95)
- how often a hint gives away the answer, before and after the safety check

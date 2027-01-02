// Before `gh pr create`: the title, the branch, the evidence and all checks.
// The rules are in docs/sdlc.md. CI is still the final check.
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import {
  currentBranch,
  deny,
  git,
  isThisProject,
  jiraKey,
  readInput,
  runScript,
} from './lib.mjs';

const LIMIT = 14 * 60 * 1000; // Less than the limit in settings.json.
const FORM = 'gh pr create --title "<title>" --body-file <file>';

/** The command at the start of a line, after an operator or after a keyword. */
const CREATE =
  /(?:^|[\n;&|({`!]|\b(?:then|do|else|time|command|env|exec)\s)\s*(?:\w+=\S*\s+)*gh\s+(?:-\S+\s+(?:(?!pr\s)\S+\s+)?)*pr\s+(?:-\S+\s+(?:(?!(?:create|new)\b)\S+\s+)?)*(?:create|new)\b/;

/** Hides text that only mentions a command: files, comments and strings. */
function hideText(command) {
  const hide = (text) => 'x'.repeat(text.length);
  return command
    .replace(
      /(<<-?\s*(['"]?)(\w+)\2[^\n]*\n)((?:[\s\S]*?\n)?\s*\3(?![^\s)]))/g,
      (_, start, _quote, _word, text) => start + hide(text),
    )
    .replace(
      /(?<![^\s;&|()])#[^\n]*|\\[\s\S]|"(?:[^"\\]|\\[\s\S])*"|'[^']*'/g,
      (text) =>
        // A command in "$(…)" runs, so it is not only text.
        text[0] === '"' && /(?:\$\(|`)\s*gh\s/.test(text) ? text : hide(text),
    );
}

/** Reads the options, or returns undefined if the command has another form. */
function readOptions(command) {
  const start = /^\s*gh\s+pr\s+create(?=\s|$)/.exec(command);
  if (!start) return undefined;
  const option =
    /\s+(?:(--title|-t|--body-file|-F)(?:=|\s+)(?:"([^"\\$`]*)"|'([^']*)'|([^\s"'\\$`;&|<>()]+))|--draft|-d)(?=\s|$)/y;
  option.lastIndex = start[0].length;
  const options = {};
  let end = option.lastIndex;
  for (let match; (match = option.exec(command)); end = option.lastIndex) {
    const value = match[2] ?? match[3] ?? match[4];
    if (match[1]) options[/t/.test(match[1]) ? 'title' : 'file'] = value;
  }
  return command.slice(end).trim() === '' ? options : undefined;
}

/** True when each row of the table, or the text, has evidence. */
function hasEvidence(body) {
  const section = body
    .replace(/<!--[\s\S]*?-->/g, '')
    .split(/^## /m)
    .find((part) => part.startsWith('How it was tested'));
  const lines = (section ?? '')
    .split('\n')
    .slice(1)
    .map((line) => line.trim())
    .filter((line) => /\w/.test(line) && !/^\|\s*Done when\s*\|/.test(line));
  const rows = lines.filter((line) => line.startsWith('|'));
  return (
    lines.length > 0 &&
    rows.every((row) => /\w/.test(row.split(/(?<!\\)\|/)[2] ?? ''))
  );
}

function findProblems({ title = '', file }, cwd, root) {
  const problems = [];
  const branch = currentBranch(root);

  // The title rule has one home: the workflow that checks it on GitHub.
  const workflow = readFileSync(
    join(root, '.github/workflows/pr-title.yml'),
    'utf8',
  );
  const rule = new RegExp(/pattern='(.+)'/.exec(workflow)[1]);
  if (!rule.test(title)) {
    problems.push(
      `The title "${title}" is not correct. Use a title like: feat(api): add worksheet endpoint (PPM-12)`,
    );
  } else if (jiraKey(branch) !== jiraKey(title.slice(title.lastIndexOf('(')))) {
    problems.push(
      `The branch "${branch}" and the title "${title}" must have the same Jira key.`,
    );
  }

  let body;
  try {
    body = readFileSync(resolve(cwd, file ?? ''), 'utf8');
  } catch {
    problems.push(`Cannot read the body file "${file ?? ''}".`);
  }
  if (body !== undefined && !hasEvidence(body)) {
    problems.push(
      'The section "## How it was tested" needs evidence in each row. Use the evidence skill.',
    );
  }

  if (git(root, 'status', '--porcelain')) {
    problems.push(
      'There are changes that are not committed, so the checks would not test what is in the pull request. Commit or remove them first.',
    );
  }
  return problems;
}

async function check(command, cwd) {
  const options = readOptions(command);
  if (!options) {
    return [
      `Run the command alone, in this form, with --draft if you need it: ${FORM}\n` +
        'If your command only mentions it in a text, write the text to a file with the Write tool.',
    ];
  }

  const root = git(cwd, 'rev-parse', '--show-toplevel');
  const problems = findProblems(options, cwd, root);
  if (problems.length > 0) return problems;

  // The checks are slow, so run them only when the rest is correct.
  const checks = await runScript('scripts/check.sh', root, LIMIT);
  if (checks.passed) return [];
  const reason = checks.timedOut
    ? 'pnpm check took too long and was stopped. Find the slow step.'
    : 'pnpm check did not pass. Fix the cause, and do not skip a test.';
  return [`${reason}\n${checks.output.split('\n').slice(-60).join('\n')}`];
}

const input = readInput();
// A command can continue on the next line.
const command = (input.tool_input.command ?? '').replace(/\\\n/g, '  ');

if (CREATE.test(hideText(command)) && isThisProject(input.cwd, input)) {
  try {
    const problems = await check(command, input.cwd);
    if (problems.length > 0) {
      deny(`No pull request yet:\n- ${problems.join('\n- ')}`);
    }
  } catch (error) {
    deny(`The pull request check has an error, so it stopped: ${error}`);
  }
}

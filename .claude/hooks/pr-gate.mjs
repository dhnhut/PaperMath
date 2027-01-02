// Before `gh pr create`: the title, the branch, the evidence and all checks.
// The rules are in docs/sdlc.md. CI is still the final check.
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { deny, git, jiraKey, readInput } from './lib.mjs';

const CREATE = /(?:^|[\n;&|(])\s*(?:\w+=\S*\s+)*gh\s+pr\s+create\b/;

/**
 * Hides text that is not a command, such as a file or a commit message that
 * only mentions the command. The length stays the same.
 */
function hideText(command) {
  const hide = (text) => 'x'.repeat(text.length);
  return command
    .replace(
      /(<<-?\s*(['"]?)(\w+)\2[^\n]*\n)((?:[\s\S]*?\n)?\s*\3(?![^\s)]))/g,
      (_, start, _quote, _word, text) => start + hide(text),
    )
    .replace(/"(?:[^"\\]|\\.)*"|'[^']*'/g, hide);
}

/** The value of a command line option, with or without quotes. */
function option(command, names) {
  const pattern = new RegExp(
    `\\s(?:${names})(?:=|\\s+)(?:"((?:[^"\\\\]|\\\\.)*)"|'([^']*)'|(\\S+))`,
  );
  const match = pattern.exec(command);
  return match && (match[1] ?? match[2] ?? match[3]);
}

/** True when "How it was tested" says more than the empty template. */
function hasEvidence(body) {
  const section = body
    .replace(/<!--[\s\S]*?-->/g, '')
    .split(/^## /m)
    .find((part) => part.startsWith('How it was tested'));
  return (section ?? '')
    .split('\n')
    .slice(1)
    .some((line) => /\w/.test(line) && !/^\|\s*Done when\s*\|/.test(line));
}

function findProblems(command, cwd, root) {
  const problems = [];
  const title = option(command, '--title|-t') ?? '';
  const branch = git(root, 'branch', '--show-current');

  // The title rule has one home: the workflow that checks it on GitHub.
  const workflow = readFileSync(
    join(root, '.github/workflows/pr-title.yml'),
    'utf8',
  );
  const rule = new RegExp(/pattern='(.+)'/.exec(workflow)[1]);
  if (!rule.test(title)) {
    problems.push(
      `The title "${title}" is not correct. Use --title with a title like: feat(api): add worksheet endpoint (PPM-12)`,
    );
  } else if (jiraKey(branch) !== jiraKey(title.slice(title.lastIndexOf('(')))) {
    problems.push(
      `The branch "${branch}" and the title "${title}" must have the same Jira key.`,
    );
  }

  let body = command;
  const bodyFile = option(command, '--body-file|-F');
  if (bodyFile && bodyFile !== '-') {
    try {
      body = readFileSync(resolve(cwd, bodyFile), 'utf8');
    } catch {
      problems.push(
        `Cannot read ${bodyFile}. Write it first, in a separate command.`,
      );
      body = undefined;
    }
  }
  if (body !== undefined && !hasEvidence(body)) {
    problems.push(
      'The section "## How it was tested" is missing or empty. Use the evidence skill.',
    );
  }

  if (git(root, 'status', '--porcelain')) {
    problems.push(
      'There are changes that are not committed, so the checks would not test what is in the pull request. Commit or remove them first, in a separate command.',
    );
  }
  return problems;
}

const input = readInput();
const command = input.tool_input.command ?? '';

const start = CREATE.exec(hideText(command));
if (start) {
  try {
    const root = git(input.cwd, 'rev-parse', '--show-toplevel');
    const problems = findProblems(command.slice(start.index), input.cwd, root);

    // The checks are slow, so run them only when the rest is correct.
    if (problems.length === 0) {
      const checks = spawnSync('bash', ['scripts/check.sh'], {
        cwd: root,
        encoding: 'utf8',
        maxBuffer: 64 * 1024 * 1024,
        timeout: 14 * 60 * 1000, // Less than the limit in settings.json.
      });
      if (checks.status !== 0) {
        const output = `${checks.stdout}${checks.stderr}`.trim().split('\n');
        problems.push(
          `pnpm check did not pass. Fix the cause, and do not skip a test.\n${output.slice(-60).join('\n')}`,
        );
      }
    }

    if (problems.length > 0) {
      deny(`No pull request yet:\n- ${problems.join('\n- ')}`);
    }
  } catch (error) {
    deny(`The pull request check has an error, so it stopped: ${error}`);
  }
}

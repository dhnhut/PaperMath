// Before the first change to code: the branch needs a Jira key, and the issue
// needs a readiness check. The rules are in docs/sdlc.md, "Ready and done".
import { existsSync, readFileSync, realpathSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import {
  currentBranch,
  deny,
  git,
  isThisProject,
  jiraKey,
  nearestFolder,
  readInput,
} from './lib.mjs';

const CODE = /^(apps|evals|infra|packages|src|tests)\//;

const input = readInput();
const target = input.tool_input.file_path ?? input.tool_input.notebook_path;
const file = resolve(input.cwd, target);

const folder = nearestFolder(file);
if (!isThisProject(folder, input)) process.exit(0);

const root = git(folder, 'rev-parse', '--show-toplevel');
const branch = currentBranch(folder);
const path = relative(root, join(realpathSync(folder), relative(folder, file)));

if (CODE.test(path)) {
  const key = jiraKey(branch);
  const note = key && join(root, '.sdlc', 'ready', `${key}.md`);

  if (!key) {
    deny(
      `The branch "${branch}" has no Jira key, and every code change needs an issue. ` +
        'Make a branch such as feat/PPM-12-short-name from main. ' +
        'If there is no issue, ask the owner before you create one.',
    );
  } else if (
    !existsSync(note) ||
    !/^Ready: yes/m.test(readFileSync(note, 'utf8'))
  ) {
    deny(
      `${key} has no readiness check yet. Use the ticket-ready skill for ${key} ` +
        `before you change code. It writes the result to .sdlc/ready/${key}.md.`,
    );
  }
}

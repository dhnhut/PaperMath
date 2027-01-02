import { execFileSync, spawn } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { dirname } from 'node:path';

/** The JSON that Claude Code sends to a hook. */
export function readInput() {
  return JSON.parse(readFileSync(0, 'utf8'));
}

/** Stops the tool call and tells the assistant what to do next. */
export function deny(reason) {
  console.log(
    JSON.stringify({
      hookSpecificOutput: {
        hookEventName: 'PreToolUse',
        permissionDecision: 'deny',
        permissionDecisionReason: reason,
      },
    }),
  );
}

export function git(cwd, ...args) {
  return execFileSync('git', ['-C', cwd, ...args], {
    encoding: 'utf8',
    stdio: ['ignore', 'pipe', 'ignore'],
  }).trim();
}

function gitPath(folder, ...args) {
  return git(folder, 'rev-parse', '--path-format=absolute', ...args);
}

/** True for this project and its worktrees, and false for other repositories. */
export function isThisProject(folder, input) {
  const project = process.env.CLAUDE_PROJECT_DIR ?? input.cwd;
  try {
    return (
      gitPath(folder, '--git-common-dir') ===
      gitPath(project, '--git-common-dir')
    );
  } catch {
    return false; // Not in a git repository.
  }
}

/** The current branch, also in the middle of a rebase. */
export function currentBranch(folder) {
  const branch = git(folder, 'branch', '--show-current');
  if (branch) return branch;
  for (const name of ['rebase-merge/head-name', 'rebase-apply/head-name']) {
    const file = gitPath(folder, '--git-path', name);
    if (existsSync(file)) {
      return readFileSync(file, 'utf8').trim().replace('refs/heads/', '');
    }
  }
  return '';
}

/** Runs a script. At the time limit, it also stops what the script started. */
export function runScript(script, cwd, limit) {
  return new Promise((done, fail) => {
    // "detached" gives the script its own process group.
    const child = spawn('bash', [script], {
      cwd,
      detached: true,
      stdio: ['ignore', 'pipe', 'pipe'],
    });
    let output = '';
    let timedOut = false;
    child.stdout.on('data', (data) => (output += data));
    child.stderr.on('data', (data) => (output += data));
    const timer = setTimeout(() => {
      timedOut = true;
      process.kill(-child.pid, 'SIGKILL');
    }, limit);
    child.on('error', fail);
    child.on('close', (status) => {
      clearTimeout(timer);
      done({ passed: status === 0, timedOut, output: output.trim() });
    });
  });
}

/** A new file can be in a folder that does not exist yet. */
export function nearestFolder(path) {
  let folder = dirname(path);
  while (!existsSync(folder)) folder = dirname(folder);
  return folder;
}

export function jiraKey(text) {
  return /\bPPM-[1-9][0-9]*(?![0-9])/.exec(text)?.[0];
}

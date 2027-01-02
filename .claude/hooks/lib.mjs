import { execFileSync } from 'node:child_process';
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

/** A new file can be in a folder that does not exist yet. */
export function nearestFolder(path) {
  let folder = dirname(path);
  while (!existsSync(folder)) folder = dirname(folder);
  return folder;
}

export function jiraKey(text) {
  return /\bPPM-[1-9][0-9]*(?![0-9])/.exec(text)?.[0];
}

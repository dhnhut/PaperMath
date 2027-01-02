import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { cpSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { afterEach, beforeEach, test } from 'node:test';
import { runScript } from './lib.mjs';

const hooks = import.meta.dirname;
const TITLE = 'feat(api): add worksheet endpoint (PPM-12)';
const BODY = '## How it was tested\n\nThe unit tests pass.\n';

// The Git settings of this computer, such as signing, must not change a test.
process.env.GIT_CONFIG_GLOBAL = '/dev/null';
process.env.GIT_CONFIG_NOSYSTEM = '1';

let repo;

function write(path, text) {
  mkdirSync(dirname(join(repo, path)), { recursive: true });
  writeFileSync(join(repo, path), text);
}

function git(...args) {
  execFileSync('git', ['-C', repo, ...args], { stdio: 'ignore' });
}

function commit() {
  git('add', '-A');
  git('-c', 'user.name=t', '-c', 'user.email=t@t', 'commit', '-m', 'test');
}

/** Runs a hook and returns the reason if it stops the tool call. */
function run(hook, tool_input) {
  const result = spawnSync('node', [join(hooks, hook)], {
    input: JSON.stringify({ cwd: repo, tool_input }),
    encoding: 'utf8',
    env: { ...process.env, CLAUDE_PROJECT_DIR: repo },
  });
  assert.equal(result.status, 0, result.stderr);
  if (!result.stdout) return undefined;
  const output = JSON.parse(result.stdout).hookSpecificOutput;
  assert.equal(output.permissionDecision, 'deny');
  return output.permissionDecisionReason;
}

const edit = (path) => run('ready-gate.mjs', { file_path: join(repo, path) });
const bash = (command) => run('pr-gate.mjs', { command });
const create = (title = TITLE) =>
  bash(`gh pr create --title "${title}" --body-file .sdlc/pr.md`);

beforeEach(() => {
  repo = mkdtempSync(join(tmpdir(), 'hooks-'));
  git('init', '-b', 'feat/PPM-12-endpoint');
  cpSync(
    join(hooks, '../../.github/workflows/pr-title.yml'),
    join(repo, '.github/workflows/pr-title.yml'),
  );
  write('.gitignore', '.sdlc/\n');
  write('scripts/check.sh', 'echo fine\n');
  commit();
  write('.sdlc/pr.md', BODY);
});

afterEach(() => {
  rmSync(repo, { recursive: true });
});

test('code needs a readiness check, docs do not', () => {
  assert.match(edit('src/New/File.cs'), /ticket-ready skill for PPM-12/);
  assert.equal(edit('docs/plan.md'), undefined);
});

test('a readiness check for this issue allows code', () => {
  write('.sdlc/ready/PPM-1.md', 'Ready: yes\n');
  assert.match(edit('src/File.cs'), /PPM-12/);
  write('.sdlc/ready/PPM-12.md', 'Ready: no\n');
  assert.match(edit('src/File.cs'), /PPM-12/);
  write('.sdlc/ready/PPM-12.md', 'Ready: yes\n');
  assert.equal(edit('src/File.cs'), undefined);
});

test('code needs a branch with a Jira key', () => {
  git('switch', '-c', 'main');
  assert.match(edit('src/File.cs'), /no Jira key/);
});

test('the branch is known in the middle of a rebase', () => {
  git('switch', '--detach');
  write('.git/rebase-merge/head-name', 'refs/heads/feat/PPM-12-endpoint\n');
  assert.match(edit('src/File.cs'), /ticket-ready skill for PPM-12/);
});

test('files outside this project are not checked', () => {
  const other = mkdtempSync(join(tmpdir(), 'other-'));
  const editOther = () =>
    run('ready-gate.mjs', { file_path: join(other, 'src/File.cs') });
  assert.equal(editOther(), undefined);
  execFileSync('git', ['init', other], { stdio: 'ignore' });
  assert.equal(editOther(), undefined);
  rmSync(other, { recursive: true });
});

test('a correct pull request is allowed', () => {
  assert.equal(create(), undefined);
});

test('the title and the branch need the same Jira key', () => {
  assert.match(create('Add endpoint'), /title "Add endpoint" is not correct/);
  assert.match(create(TITLE.replace('12', '1')), /same Jira key/);
  assert.match(bash('gh pr create'), /title "" is not correct/);
});

test('the evidence must be more than the template', () => {
  cpSync(
    join(hooks, '../../.github/pull_request_template.md'),
    join(repo, '.sdlc/pr.md'),
  );
  assert.match(create(), /How it was tested/);
  write('.sdlc/pr.md', `${BODY}\n| Done when | Evidence |\n| It works | |\n`);
  assert.match(create(), /How it was tested/);
  write(
    '.sdlc/pr.md',
    `${BODY}\n| Done when | Evidence |\n| It works | Yes |\n`,
  );
  assert.equal(create(), undefined);
  write('.sdlc/pr.md', '## Why\n\nIt is useful.\n');
  assert.match(create(), /How it was tested/);
  rmSync(join(repo, '.sdlc/pr.md'));
  assert.match(create(), /Cannot read/);
});

test('the command must be alone and in the simple form', () => {
  const args = `--title '${TITLE}' --body-file .sdlc/pr.md`;
  assert.equal(bash(`gh pr create \\\n  ${args} --draft`), undefined);
  for (const command of [
    `cd .. && gh pr create ${args}`,
    `gh pr create ${args} && ls`,
    `gh pr create ${args} --head other`,
    `gh pr create --title '${TITLE}' --body 'It works'`,
    `gh pr new ${args}`,
    `gh -R a/b pr create ${args}`,
    `if true; then gh pr create ${args}; fi`,
    `url="$(gh pr create ${args})"`,
    `# don't forget\ngh pr create ${args}`,
    `echo it\\'s ready; gh pr create ${args}`,
  ]) {
    assert.match(bash(command) ?? 'allowed', /Run the command alone/, command);
  }
});

test('all changes must be committed', () => {
  write('src/File.cs', '');
  assert.match(create(), /not committed/);
});

test('failed checks stop the pull request and show the output', () => {
  write('scripts/check.sh', 'echo "1 test failed"\nexit 1\n');
  commit();
  assert.match(create(), /pnpm check did not pass[\s\S]*1 test failed/);
});

test('a script that takes too long is stopped with its children', async () => {
  write('slow.sh', 'sleep 30 &\necho "child $!"\nwait\n');
  const result = await runScript('slow.sh', repo, 500);
  assert.equal(result.timedOut, true);
  const child = Number(/child (\d+)/.exec(result.output)[1]);
  // A stopped process can stay for a moment as a zombie, in state Z.
  const state = spawnSync('ps', ['-o', 'stat=', '-p', child]).stdout;
  assert.match(String(state), /^(Z.*)?\s*$/);
});

test('a broken setup stops the pull request', () => {
  rmSync(join(repo, '.github'), { recursive: true });
  commit();
  assert.match(create(), /has an error/);
});

test('other commands are not checked', () => {
  write('src/File.cs', '');
  for (const command of [
    'gh pr view 6',
    'git commit -m "docs: explain\ngh pr create"',
    "cat > a.md <<'EOT'\ngh pr create --title x\nEOT\nls",
    'echo "use gh pr create"',
    '# gh pr create comes later\nls',
    'gh pr list && git switch -c new',
  ]) {
    assert.equal(bash(command), undefined, command);
  }
});

import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { cpSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { afterEach, beforeEach, test } from 'node:test';

const hooks = import.meta.dirname;
const TITLE = 'feat(api): add worksheet endpoint (PPM-12)';
const BODY = '## How it was tested\n\nThe unit tests pass.\n';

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

test('files outside a repository are not checked', () => {
  assert.equal(
    run('ready-gate.mjs', { file_path: join(tmpdir(), 'src/File.cs') }),
    undefined,
  );
});

test('a correct pull request is allowed', () => {
  assert.equal(create(), undefined);
});

test('the title and the branch need the same Jira key', () => {
  assert.match(create('Add endpoint'), /title "Add endpoint" is not correct/);
  assert.match(create(TITLE.replace('12', '1')), /same Jira key/);
  assert.match(bash('gh pr create --fill'), /title "" is not correct/);
});

test('the evidence must be more than the template', () => {
  cpSync(
    join(hooks, '../../.github/pull_request_template.md'),
    join(repo, '.sdlc/pr.md'),
  );
  assert.match(create(), /How it was tested/);
  write('.sdlc/pr.md', '## Why\n\nIt is useful.\n');
  assert.match(create(), /How it was tested/);
  rmSync(join(repo, '.sdlc/pr.md'));
  assert.match(create(), /Cannot read/);
});

test('the body can be in the command', () => {
  const command = (body) =>
    `git push && gh pr create --title '${TITLE}' --body "$(cat <<'EOT'\n${body}EOT\n)"`;
  assert.equal(bash(command(BODY)), undefined);
  assert.match(bash(command('## Why\n\nUseful.\n')), /How it was tested/);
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
  ]) {
    assert.equal(bash(command), undefined, command);
  }
});

#!/usr/bin/env node
// PreToolUse (Bash, PowerShell): before an agent's `git commit` runs, builds and tests what the commit touches.
// A failure blocks the commit and shows the tail of the output, so a broken change is never recorded as done.
// People committing by hand are not affected; CI is the gate for everyone.
const { spawnSync } = require('node:child_process');
const path = require('node:path');
const { readPayload, toolInput, commandOf, block } = require('./lib.cjs');

const root = path.resolve(__dirname, '..', '..');

function isCommit(command) {
  return command
    .split(/\|\||&&|[;|\r\n]/)
    .some(
      (segment) => /^\s*git(\s+-C\s+\S+)?\s+commit\b/.test(segment) && !/--dry-run\b/.test(segment),
    );
}

function git(args) {
  const result = spawnSync('git', args, { cwd: root, encoding: 'utf8' });
  return result.status === 0 ? result.stdout.split('\n').filter(Boolean) : [];
}

/** What the commit will carry: the index, plus tracked changes when `-a`/`--all` is passed. */
function changedFiles(command) {
  const files = new Set(git(['diff', '--cached', '--name-only']));
  if (/\s(-[a-zA-Z]*a[a-zA-Z]*|--all)(\s|$)/.test(command)) {
    for (const file of git(['diff', '--name-only'])) files.add(file);
  }
  return [...files];
}

/** The checks a change set needs, in the order they run. */
function plan(files) {
  const steps = [];
  if (files.some((file) => file.startsWith('apps/api/'))) {
    steps.push(['dotnet', ['build', 'apps/api/Bridle.slnx', '-v', 'q', '-nologo']]);
    steps.push(['dotnet', ['test', '--solution', 'apps/api/Bridle.slnx', '--no-build']]);
  }
  const web = files.some(
    (file) =>
      (file.startsWith('apps/') && !file.startsWith('apps/api/')) ||
      file.startsWith('packages/') ||
      file === 'package.json' ||
      file === 'pnpm-lock.yaml',
  );
  if (web) {
    steps.push(['pnpm', ['turbo', 'run', 'typecheck', 'lint', 'test']]);
  }
  if (files.some((file) => file.startsWith('scripts/ai-hooks/'))) {
    steps.push(['node', ['--test', 'scripts/ai-hooks/hooks.test.cjs']]);
  }
  return steps;
}

if (require.main === module) {
  const command = commandOf(toolInput(readPayload()));
  if (!command || !isCommit(command)) process.exit(0);

  for (const [program, args] of plan(changedFiles(command))) {
    const result = spawnSync(program, args, {
      cwd: root,
      encoding: 'utf8',
      shell: process.platform === 'win32',
      maxBuffer: 64 * 1024 * 1024,
    });
    if (result.status !== 0) {
      const output = `${result.stdout ?? ''}${result.stderr ?? ''}`
        .trim()
        .split('\n')
        .slice(-40)
        .join('\n');
      block(
        `\`${program} ${args.join(' ')}\` failed, so the commit was stopped. Fix the cause, then commit again.\n${output}`,
      );
    }
  }
  process.exit(0);
}

module.exports = { isCommit, plan };

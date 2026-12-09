#!/usr/bin/env node
// PostToolUse (Write, Edit, MultiEdit): formats each file an agent just wrote, so formatting never reaches review
// or CI as a separate failure. C# gets `dotnet format whitespace` (fast: no project load); TypeScript, JSON, CSS,
// Markdown and YAML get Prettier, which honours .prettierignore. Never blocks: a formatter error is reported only.
const { spawnSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const { readPayload, toolInput, targetPaths } = require('./lib.cjs');

const root = path.resolve(__dirname, '..', '..');
const PRETTIER = /\.(ts|tsx|js|mjs|cjs|jsx|json|css|md|ya?ml)$/i;

function formatter(relative) {
  if (relative.endsWith('.cs') && relative.startsWith('apps/api/')) {
    return ['dotnet', ['format', 'whitespace', 'apps/api', '--folder', '--include', relative]];
  }
  if (PRETTIER.test(relative)) {
    const bin = path.join(
      root,
      'node_modules',
      '.bin',
      process.platform === 'win32' ? 'prettier.cmd' : 'prettier',
    );
    return fs.existsSync(bin)
      ? [bin, ['--write', '--ignore-unknown', '--log-level', 'warn', relative]]
      : null;
  }
  return null;
}

if (require.main === module) {
  for (const target of targetPaths(toolInput(readPayload()))) {
    const relative = path.relative(root, path.resolve(root, target)).replace(/\\/g, '/');
    if (relative.startsWith('..') || !fs.existsSync(path.join(root, relative))) continue;
    const command = formatter(relative);
    if (!command) continue;
    const result = spawnSync(command[0], command[1], {
      cwd: root,
      encoding: 'utf8',
      shell: process.platform === 'win32',
    });
    if (result.status !== 0) {
      process.stderr.write(
        `format-file: could not format ${relative}: ${(result.stderr || result.stdout).trim()}\n`,
      );
    }
  }
  process.exit(0);
}

module.exports = { formatter };

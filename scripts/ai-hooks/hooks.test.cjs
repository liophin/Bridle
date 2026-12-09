// node --test scripts/ai-hooks/hooks.test.cjs
// Every guard is tested both ways: what it must block, and the legitimate neighbours it must keep allowing.
const assert = require('node:assert/strict');
const { spawnSync } = require('node:child_process');
const path = require('node:path');
const { test } = require('node:test');
const { findViolation } = require('./block-dangerous-shell.cjs');
const { isProtected } = require('./protect-secrets.cjs');
const { isCommit, plan } = require('./guard-commit.cjs');
const { formatter } = require('./format-file.cjs');

const blocked = [
  'rm -rf node_modules',
  'rm -fr ./dist',
  'rm -r -f build',
  'rm --recursive --force out',
  'cd apps && rm -Rf bin',
  'Remove-Item -Recurse -Force .\\bin',
  'del /s /q *.tmp',
  'rd /s /q build',
  'find . -name "*.log" -delete',
  'git push --force origin main',
  'git push -f',
  'git reset --hard HEAD~1',
  'git clean -fdx',
  'git checkout .',
  'git restore .',
  'git branch -D feature/x',
  'git stash drop',
  'git commit --no-verify -m "x"',
  'dotnet ef database drop --force',
  'dotnet ef database update 0',
  'dotnet ef database update InitialCreate --project apps/api/src/Bridle.Infrastructure',
  'psql -c "DROP TABLE notes"',
  'psql -c "truncate notes"',
  'psql -c "TRUNCATE TABLE public.users CASCADE;"',
  'echo "truncate only audit_entries" | psql',
  'psql -c "DELETE FROM users"',
  'docker volume rm bridle_postgres-data',
  'docker compose down -v',
  'docker system prune -a',
];

const allowed = [
  'rm file.txt',
  'rm -r empty-dir',
  'rm -f one-file.log',
  'git push',
  'git push --force-with-lease',
  'git reset --soft HEAD~1',
  'git clean -n',
  'git checkout -b feature/notes',
  'git checkout main',
  'git restore apps/admin/src/App.tsx',
  'git branch -d merged-branch',
  'git stash',
  'git commit -m "feat(notes): add search"',
  'dotnet ef database update',
  'dotnet ef database update --project apps/api/src/Bridle.Infrastructure --startup-project apps/api/src/Bridle.Api',
  'dotnet ef migrations add AddTags --project apps/api/src/Bridle.Infrastructure',
  'dotnet ef migrations remove',
  'truncate -s 0 app.log',
  `cat > Page.tsx <<'EOF'\n<p className="truncate text-sm font-medium">x</p>\nEOF`,
  'TRUNCATE_LIMIT=5 node script.js',
  'docker compose down',
  'docker compose up --build',
  'grep -r "delete" src',
  'pnpm test',
];

test('dangerous commands are blocked', () => {
  for (const command of blocked) {
    assert.ok(findViolation(command), `expected to block: ${command}`);
  }
});

test('their legitimate neighbours are allowed', () => {
  for (const command of allowed) {
    assert.equal(findViolation(command), null, `expected to allow: ${command}`);
  }
});

test('secret files are protected and templates are not', () => {
  for (const file of [
    '.env',
    'apps/admin/.env.local',
    'C:\\repo\\.env.production',
    'apps/api/src/Bridle.Api/appsettings.Local.json',
    'appsettings.Production.json',
    'secrets.json',
    'certs/server.pem',
    'deploy/signing.pfx',
    '/home/me/.ssh/id_ed25519',
    '.mcp.json',
    '.claude/settings.local.json',
  ]) {
    assert.ok(isProtected(file), `expected to protect: ${file}`);
  }
  for (const file of [
    '.env.example',
    'apps/admin/.env.example',
    '.mcp.json.example',
    'apps/api/src/Bridle.Api/appsettings.json',
    'apps/api/src/Bridle.Api/appsettings.Development.json',
    'docs/guide/secrets.md',
    'src/keyboard.ts',
  ]) {
    assert.equal(isProtected(file), false, `expected to allow: ${file}`);
  }
});

test('the commit gate recognises commits only', () => {
  assert.ok(isCommit('git commit -m "x"'));
  assert.ok(isCommit('git add apps && git commit -m "x"'));
  assert.ok(isCommit('git -C repo commit -am "x"'));
  assert.equal(isCommit('git commit --dry-run'), false);
  assert.equal(isCommit('git log --grep commit'), false);
  assert.equal(isCommit('echo "git commit"'), false);
});

test('the commit gate runs the checks for what changed', () => {
  assert.deepEqual(plan(['docs/guide/rules.md']), []);
  assert.deepEqual(
    plan(['apps/api/src/Bridle.Domain/Notes/Note.cs']).map(
      ([program, args]) => `${program} ${args[0]}`,
    ),
    ['dotnet build', 'dotnet test'],
  );
  assert.deepEqual(
    plan(['apps/admin/src/App.tsx', 'scripts/ai-hooks/lib.cjs']).map(([program]) => program),
    ['pnpm', 'node'],
  );
});

test('files are formatted by the right tool', () => {
  assert.equal(formatter('apps/api/src/Bridle.Api/Program.cs')?.[0], 'dotnet');
  assert.equal(formatter('docs/readme.txt'), null);
});

test('hooks answer through their exit code', () => {
  const run = (script, input) =>
    spawnSync(process.execPath, [path.join(__dirname, script)], {
      input: JSON.stringify({ tool_input: input }),
    }).status;

  assert.equal(run('block-dangerous-shell.cjs', { command: 'git reset --hard' }), 2);
  assert.equal(run('block-dangerous-shell.cjs', { command: 'git status' }), 0);
  assert.equal(run('protect-secrets.cjs', { file_path: '.env' }), 2);
  assert.equal(run('protect-secrets.cjs', { file_path: 'README.md' }), 0);
  assert.equal(run('guard-commit.cjs', { command: 'git status' }), 0);
});

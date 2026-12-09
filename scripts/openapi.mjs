#!/usr/bin/env node
/**
 * Regenerates the API contract the frontend is typed against:
 *
 *   1. builds the API with build-time OpenAPI generation on (packages/api-client/openapi/openapi.json)
 *   2. normalises line endings, so Windows and Linux produce the same bytes
 *   3. runs openapi-typescript (packages/api-client/src/schema.gen.ts)
 *
 * `--check` regenerates and fails when the committed files differ: CI runs it, so a backend change that alters
 * the contract cannot be merged without the regenerated client.
 */
import { execSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const documentPath = join(root, 'packages/api-client/openapi/openapi.json');
const generated = [
  'packages/api-client/openapi/openapi.json',
  'packages/api-client/src/schema.gen.ts',
];
const check = process.argv.includes('--check');

const run = (command) => execSync(command, { cwd: root, stdio: 'inherit' });

run('dotnet build apps/api/src/Bridle.Api -p:OpenApiGenerateDocuments=true -v q -nologo');

const document = readFileSync(documentPath, 'utf8')
  .replace(/\\r\\n/g, '\\n')
  .replace(/\r\n/g, '\n');
writeFileSync(documentPath, document.endsWith('\n') ? document : `${document}\n`);

run('pnpm --filter @bridle/api-client run generate');

if (check) {
  try {
    run(`git diff --exit-code -- ${generated.join(' ')}`);
  } catch {
    console.error(
      '\nThe API contract changed. Run `pnpm openapi` and commit the regenerated files.',
    );
    process.exit(1);
  }
}

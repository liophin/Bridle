#!/usr/bin/env node
/**
 * Renames the project after creating a repository from the GitHub template ("Use this template"):
 *
 *   node scripts/rename.mjs Acme
 *
 * does what `dotnet new bridle -n Acme` does: Bridle → Acme in file contents and paths, bridle → acme (npm scope,
 * Docker images, cookies, database names) and BRIDLE → ACME (environment variables). Only files tracked by git
 * are touched. README.md is replaced by templates/README.project.md, and the template packaging
 * (.template.config/, templates/) and this script are removed, because they only make sense in the template.
 */
import { execFileSync } from 'node:child_process';
import {
  existsSync,
  mkdirSync,
  readFileSync,
  renameSync,
  rmdirSync,
  rmSync,
  writeFileSync,
} from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const name = process.argv[2];

if (!name || !/^[A-Z][A-Za-z0-9]*$/.test(name)) {
  console.error(
    'Usage: node scripts/rename.mjs <Name>   (PascalCase letters and digits, e.g. Acme or ShopAdmin)',
  );
  process.exit(1);
}
if (name === 'Bridle') {
  console.error('The project is already called Bridle.');
  process.exit(1);
}

const replacements = [
  ['Bridle', name],
  ['bridle', name.toLowerCase()],
  ['BRIDLE', name.toUpperCase()],
];
const rename = (text) =>
  replacements.reduce((value, [from, to]) => value.replaceAll(from, to), text);
const templateOnly = [
  '.template.config/',
  'templates/',
  '.github/workflows/template.yml',
  'docs/assets/',
  'scripts/rename.mjs',
];
const binary = /\.(png|jpe?g|gif|ico|woff2?|ttf|nupkg|zip)$/i;

const files = execFileSync('git', ['ls-files', '-z'], { cwd: root, encoding: 'utf8' })
  .split('\0')
  .filter(Boolean)
  .filter((file) => !templateOnly.some((prefix) => file.startsWith(prefix)));

let changed = 0;
for (const file of files) {
  const source = join(root, file);
  if (!existsSync(source)) continue;

  if (!binary.test(file)) {
    const text = readFileSync(source, 'utf8');
    const next = rename(text);
    if (next !== text) {
      writeFileSync(source, next);
      changed += 1;
    }
  }

  const target = rename(file);
  if (target !== file) {
    mkdirSync(dirname(join(root, target)), { recursive: true });
    renameSync(source, join(root, target));
  }
}

// Directories emptied by the moves above, deepest first. Paths are compared relative to the root, whose own name
// may well contain "Bridle".
for (const file of files) {
  let directory = dirname(file);
  while (directory !== '.' && rename(directory) !== directory) {
    try {
      rmdirSync(join(root, directory)); // only succeeds while the directory is empty
    } catch {
      break;
    }
    directory = dirname(directory);
  }
}

// The template's README describes the template; a project gets the one written for projects.
writeFileSync(
  join(root, 'README.md'),
  rename(readFileSync(join(root, 'templates/README.project.md'), 'utf8')),
);

for (const path of templateOnly) {
  rmSync(join(root, path), { recursive: true, force: true });
}

console.log(
  `Renamed to ${name}: ${changed} files rewritten. Next: pnpm install && dotnet build apps/api/${name}.slnx`,
);

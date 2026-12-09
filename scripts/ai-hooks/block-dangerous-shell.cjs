#!/usr/bin/env node
// PreToolUse (Bash, PowerShell): refuses commands that destroy work or data. Each rule matches what a command does;
// the test file lists the legitimate neighbours every rule must keep allowing. A command that passes is not thereby
// approved: docs/guide/ai-boundaries.md still applies.
const { readPayload, toolInput, commandOf, block } = require('./lib.cjs');

/** One command line can chain several commands; argument rules look at one segment at a time. */
const segments = (command) =>
  command.split(/\|\||&&|[;|\r\n]/).map((part) => part.trim().split(/\s+/).filter(Boolean));

function recursiveForcedRm(command) {
  return segments(command).some((words) => {
    const at = words.indexOf('rm');
    if (at === -1) return false;
    let recursive = false;
    let force = false;
    for (const word of words.slice(at + 1)) {
      if (word === '--recursive') recursive = true;
      else if (word === '--force') force = true;
      else if (/^-[a-zA-Z]+$/.test(word)) {
        recursive ||= /[rR]/.test(word);
        force ||= word.includes('f');
      }
    }
    return recursive && force;
  });
}

/** `dotnet ef database update <target>` reverts every migration after the target. Without one it only applies. */
function efUpdateWithTarget(command) {
  const valueOptions = new Set([
    '-p',
    '--project',
    '-s',
    '--startup-project',
    '-c',
    '--context',
    '--configuration',
    '--connection',
    '-f',
    '--framework',
  ]);
  return segments(command).some((words) => {
    const at = words.findIndex(
      (word, index) =>
        word === 'ef' && words[index + 1] === 'database' && words[index + 2] === 'update',
    );
    if (at === -1) return false;
    const rest = words.slice(at + 3);
    for (let index = 0; index < rest.length; index += 1) {
      const word = rest[index];
      if (word.startsWith('-')) {
        if (!word.includes('=') && valueOptions.has(word)) index += 1;
        continue;
      }
      return true;
    }
    return false;
  });
}

const RULES = [
  { name: 'recursive forced rm', test: recursiveForcedRm },
  {
    name: 'Remove-Item -Recurse -Force',
    pattern: /\bremove-item\b(?=[^\r\n]*-recurse\b)(?=[^\r\n]*-force\b)/i,
  },
  { name: 'del /s or rd /s', pattern: /\b(del|rd|rmdir)\s+\/s\b/i },
  { name: 'find -delete', pattern: /\bfind\b[^|;&\r\n]*\s-delete(\s|$)/i },
  {
    name: 'git push --force (use --force-with-lease)',
    pattern: /\bgit\s+push\b[^|;&\r\n]*\s(--force|-f)(\s|$)/,
  },
  { name: 'git reset --hard', pattern: /\bgit\s+reset\b[^|;&\r\n]*\s--hard\b/i },
  { name: 'git clean -f', pattern: /\bgit\s+clean\b[^|;&\r\n]*\s-[a-zA-Z]*f/ },
  {
    name: 'git checkout/restore of the whole tree',
    pattern: /\bgit\s+(checkout|restore)\b[^|;&\r\n]*\s\.\/?(\s|$)/,
  },
  { name: 'git branch -D', pattern: /\bgit\s+branch\b[^|;&\r\n]*\s-[a-zA-Z]*D/ },
  { name: 'git stash drop/clear', pattern: /\bgit\s+stash\s+(drop|clear)\b/i },
  {
    name: 'hook bypass (--no-verify)',
    pattern: /\bgit\s+(commit|push)\b[^|;&\r\n]*\s--no-verify\b/i,
  },
  { name: 'dotnet ef database drop', pattern: /\bef\s+database\s+drop\b/i },
  { name: 'dotnet ef database update <target>', test: efUpdateWithTarget },
  { name: 'SQL DROP', pattern: /\bdrop\s+(table|database|schema)\b/i },
  // A table name followed by the end of the statement. Hyphenated words are not SQL identifiers, so the Tailwind
  // class `truncate text-sm` and the coreutils `truncate -s 0 file` stay allowed.
  {
    name: 'SQL TRUNCATE',
    pattern:
      /\btruncate\s+(?:table\s+)?(?:only\s+)?"?[a-z_][\w.]*"?\s*(?:;|,|["')]|\bcascade\b|\brestrict\b|\brestart\b|\bcontinue\b|$)/im,
  },
  { name: 'SQL DELETE FROM', pattern: /\bdelete\s+from\b/i },
  {
    name: 'docker volume removal',
    pattern:
      /\bdocker\s+(volume\s+(rm|prune)|system\s+prune|compose\b[^|;&\r\n]*\bdown\b[^|;&\r\n]*\s(-v|--volumes)(\s|$))/i,
  },
];

function findViolation(command) {
  return (
    RULES.find((rule) => (rule.pattern ? rule.pattern.test(command) : rule.test(command))) ?? null
  );
}

if (require.main === module) {
  const command = commandOf(toolInput(readPayload()));
  const violation = command ? findViolation(command) : null;
  if (violation) {
    block(
      `${violation.name}. Ask the developer to run it themselves if it is really needed (docs/guide/ai-boundaries.md).`,
    );
  }
  process.exit(0);
}

module.exports = { findViolation, RULES };

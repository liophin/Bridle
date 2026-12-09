#!/usr/bin/env node
// PreToolUse (Write, Edit, MultiEdit, NotebookEdit): refuses to write a file that holds or may hold a secret.
// Templates such as .env.example stay writable; they must only ever contain fake values.
const { readPayload, toolInput, targetPaths, block } = require('./lib.cjs');

const ALLOWED = [
  /(^|\/)\.env\.example$/i,
  /(^|\/)appsettings\.json$/i,
  /(^|\/)appsettings\.Development\.json$/i,
];

const SECRET = [
  /(^|\/)\.env(\.[^/]*)?$/i,
  /(^|\/)appsettings\.(Local|Production|Staging)\.json$/i,
  /(^|\/)secrets?\.json$/i,
  /(^|\/)credentials(\.[a-z]+)?$/i,
  /\.(pem|key|pfx|p12|jks|keystore)$/i,
  /(^|\/)id_(rsa|ed25519|ecdsa|dsa)(\.pub)?$/i,
  /(^|\/)\.mcp\.json$/i,
  /(^|\/)\.claude\/settings\.local\.json$/i,
];

function isProtected(filePath) {
  const normalized = filePath.replace(/\\/g, '/');
  if (ALLOWED.some((pattern) => pattern.test(normalized))) return false;
  return SECRET.some((pattern) => pattern.test(normalized));
}

if (require.main === module) {
  for (const filePath of targetPaths(toolInput(readPayload()))) {
    if (isProtected(filePath)) {
      block(
        `"${filePath}" may hold secrets and is edited by people only. Put fake values in the matching .example file instead (docs/guide/ai-boundaries.md).`,
      );
    }
  }
  process.exit(0);
}

module.exports = { isProtected };

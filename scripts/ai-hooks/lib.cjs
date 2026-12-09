// Shared helpers for the agent hooks. A hook reads one JSON payload on stdin and answers with its exit code:
// 0 allows the tool call, 2 blocks it and shows stderr to the agent.
const fs = require('node:fs');

function readPayload() {
  try {
    const raw = fs.readFileSync(0, 'utf8');
    return raw.trim() ? JSON.parse(raw) : {};
  } catch {
    return {};
  }
}

function toolInput(payload) {
  return payload.tool_input ?? payload.input ?? payload;
}

/** The file paths a tool call is about to write. Content fields are never read as paths. */
function targetPaths(input) {
  if (!input || typeof input !== 'object') return [];
  const paths = [];
  for (const key of ['file_path', 'path', 'notebook_path']) {
    if (typeof input[key] === 'string') paths.push(input[key]);
  }
  if (Array.isArray(input.edits)) {
    for (const edit of input.edits) {
      if (edit && typeof edit.file_path === 'string') paths.push(edit.file_path);
    }
  }
  return paths;
}

function commandOf(input) {
  if (typeof input === 'string') return input;
  return input?.command ?? input?.cmd ?? input?.script ?? '';
}

function block(message) {
  process.stderr.write(`BLOCKED: ${message}\n`);
  process.exit(2);
}

module.exports = { readPayload, toolInput, targetPaths, commandOf, block };

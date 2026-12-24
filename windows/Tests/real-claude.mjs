// Runs the real Claude Code against a pretend server on this PC, and checks that Busy Bees sees it.
// No login and no real chat: node windows/Tests/real-claude.mjs path\to\Busy-Bees.exe
import { spawn, execFileSync } from 'node:child_process';
import { mkdirSync } from 'node:fs';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const app = process.argv[2];
const cwd = join(tmpdir(), 'pretend-project');
mkdirSync(cwd, { recursive: true });
const list = () => execFileSync(app, ['--list'], { encoding: 'utf8' });

async function waitFor(what, test, seconds = 60) {
  let last;
  for (const end = Date.now() + seconds * 1000; Date.now() < end; await new Promise((next) => setTimeout(next, 1000))) {
    last = list();
    if (test(last)) return console.log(`ok    ${what}\n${last.replace(/^/gm, '      ')}`);
  }
  throw new Error(`FAIL  ${what}. The list says:\n${last}`);
}

/** Starts Claude with a server that answers each question about the chat with `answer`. */
async function withClaude(words, answer, use, more = {}) {
  const server = createServer((request, response) => {
    let body = '';
    request.on('data', (part) => (body += part));
    request.on('end', () => answer(request.url.includes('/v1/messages') ? JSON.parse(body || '{}') : null, response));
  }).listen(0, '127.0.0.1');
  await new Promise((ready) => server.once('listening', ready));
  const claude = spawn('claude', words, {
    cwd, shell: true, stdio: ['pipe', 'pipe', 'inherit'],
    env: {
      ...process.env, ANTHROPIC_API_KEY: 'not-a-real-key', ANTHROPIC_BASE_URL: `http://127.0.0.1:${server.address().port}`,
      CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC: '1', ...more,
    },
  });
  claude.stdout.resume();
  try { await use(claude); } finally {
    try { execFileSync('taskkill', ['/PID', String(claude.pid), '/T', '/F']); } catch { /* it already ended */ }
    server.closeAllConnections();
    server.close();
  }
}

/** One answer from Claude, in the pieces the real server sends. */
function send(response, block, delta, why) {
  response.writeHead(200, { 'content-type': 'text/event-stream' });
  const piece = (type, rest) => response.write(`event: ${type}\ndata: ${JSON.stringify({ type, ...rest })}\n\n`);
  const usage = { input_tokens: 1, output_tokens: 1 };
  piece('message_start', { message: { id: 'msg_1', type: 'message', role: 'assistant', model: 'claude', content: [], stop_reason: null, stop_sequence: null, usage } });
  piece('content_block_start', { index: 0, content_block: block });
  piece('content_block_delta', { index: 0, delta });
  piece('content_block_stop', { index: 0 });
  piece('message_delta', { delta: { stop_reason: why, stop_sequence: null }, usage });
  piece('message_stop', {});
  response.end();
}
const say = (response, text) => send(response, { type: 'text', text: '' }, { type: 'text_delta', text }, 'end_turn');

await waitFor('nobody is running yet', (text) => text.startsWith('No agents are running'));

// A question that never gets an answer keeps Claude busy.
await withClaude(['-p', 'hello'], () => {}, () =>
  waitFor('real Claude Code is one working agent', (text) => text.startsWith('1 agent is working') && text.includes('pretend-project')));
await waitFor('and gone when it ends', (text) => text.startsWith('No agents are running'));

// The Claude app keeps a chat open between questions, like this. Here Claude leaves a command running.
async function leaveRunning(tool, command, more) {
  await withClaude(['-p', '--input-format', 'stream-json', '--output-format', 'stream-json', '--verbose', '--allowedTools', 'Bash,PowerShell'], (body, response) => {
    if (!body?.messages) { response.writeHead(404).end(); return; }
    const tools = (body.tools ?? []).map((one) => one.name);
    if (tools.length && !tools.includes(tool)) console.log(`      Claude has no ${tool} here, only: ${tools}`);
    if (tools.includes(tool) && !JSON.stringify(body.messages.at(-1)).includes('tool_result')) {
      const input = { command, description: 'Wait a moment', run_in_background: true };
      send(response, { type: 'tool_use', id: 'toolu_1', name: tool, input: {} }, { type: 'input_json_delta', partial_json: JSON.stringify(input) }, 'tool_use');
    } else say(response, 'Done.');
  }, async (claude) => {
    claude.stdin.write(JSON.stringify({ type: 'user', message: { role: 'user', content: 'Start the server' } }) + '\n');
    try {
      await waitFor(`a ${tool} command it left running`, (text) => text.includes('Left a command running'), 45);
    } finally {
      // What the shells look like, in case Claude starts them in a new way. Nothing private is on this machine.
      console.log(execFileSync('powershell', ['-NoProfile', '-Command',
        "Get-CimInstance Win32_Process | Where-Object { $_.Name -match 'claude|bash|pwsh|powershell|cmd|sleep' } | ForEach-Object { '      {0} < {1} {2}: {3}' -f $_.ProcessId, $_.ParentProcessId, $_.Name, $_.CommandLine }"], { encoding: 'utf8' }));
    }
  }, more);
}
await leaveRunning('Bash', 'sleep 90');
await leaveRunning('PowerShell', 'Start-Sleep 90', { CLAUDE_CODE_USE_POWERSHELL_TOOL: '1' });
console.log('All good.');
process.exit(0);

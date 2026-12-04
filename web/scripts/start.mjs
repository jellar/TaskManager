// Cross-platform `npm start`: serves the app on $PORT (set by Aspire, S-01-04) or 4200.
import { spawn } from 'node:child_process';

const port = process.env.PORT || '4200';
const args = ['serve', '--port', port, '--host', '127.0.0.1', ...process.argv.slice(2)];
const child = spawn('ng', args, { stdio: 'inherit', shell: process.platform === 'win32' });

for (const signal of ['SIGINT', 'SIGTERM']) {
  process.on(signal, () => child.kill(signal));
}
child.on('exit', (code) => process.exit(code ?? 0));

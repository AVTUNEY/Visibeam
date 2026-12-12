import { build } from 'esbuild';
import { readFile } from 'node:fs/promises';
import { gzipSync } from 'node:zlib';

const output = '../Visibeam.Collector/Assets/tracker.js';
const limit = 3 * 1024;

await build({
  entryPoints: ['src/index.ts'],
  outfile: output,
  bundle: true,
  minify: true,
  format: 'iife',
  target: 'es2020',
  legalComments: 'none',
});

const size = gzipSync(await readFile(output), { level: 9 }).length;
console.log(`tracker: ${size} bytes gzipped (limit ${limit})`);
if (size > limit) {
  process.exit(1);
}

import { build } from 'esbuild';
import { readFile } from 'node:fs/promises';
import { gzipSync } from 'node:zlib';

const kilobyte = 1024;
const scripts = [
  { entry: 'index', output: 'tracker', limit: 3 * kilobyte },
  { entry: 'vitals', output: 'tracker.vitals', limit: 2 * kilobyte },
  { entry: 'errors', output: 'tracker.errors', limit: 2.5 * kilobyte },
  { entry: 'recorder/index', output: 'tracker.recorder', limit: 32 * kilobyte },
];

const canvasWorker = /(?:const|var) jsContent = "(?:[^"\\]|\\.)*";/;
const withoutCanvasWorker = {
  name: 'without-canvas-worker',
  setup: ({ onLoad }) =>
    onLoad({ filter: /@rrweb[\\/]record[\\/]dist[\\/].*\.js$/ }, async ({ path }) => {
      const source = await readFile(path, 'utf8');
      if (!canvasWorker.test(source)) {
        throw new Error('The worker for canvas recording was not found.');
      }
      return { contents: source.replace(canvasWorker, 'const jsContent = "";'), loader: 'js' };
    }),
};

let isTooLarge = false;
for (const { entry, output, limit } of scripts) {
  const file = `../Visibeam.Collector/Assets/${output}.js`;
  await build({
    entryPoints: [`src/${entry}.ts`],
    outfile: file,
    bundle: true,
    minify: true,
    format: 'iife',
    target: 'es2020',
    legalComments: 'none',
    plugins: [withoutCanvasWorker],
  });
  const size = gzipSync(await readFile(file), { level: 9 }).length;
  console.log(`${output}: ${size} bytes gzipped (limit ${limit})`);
  isTooLarge ||= size > limit;
}

if (isTooLarge) {
  process.exit(1);
}

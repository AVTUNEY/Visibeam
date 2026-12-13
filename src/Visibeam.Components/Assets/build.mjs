import { build } from 'esbuild';
import { readFile } from 'node:fs/promises';

const canvasWorker = /(?:const|var) jsContent = "(?:[^"\\]|\\.)*";/;
const withoutCanvasWorker = {
  name: 'without-canvas-worker',
  setup: ({ onLoad }) =>
    onLoad({ filter: /@rrweb[\\/]replay[\\/]dist[\\/].*\.js$/ }, async ({ path }) => {
      const source = await readFile(path, 'utf8');
      if (!canvasWorker.test(source)) {
        throw new Error('The worker for canvas recording was not found.');
      }
      return { contents: source.replace(canvasWorker, 'const jsContent = "";'), loader: 'js' };
    }),
};

await build({
  entryPoints: { charts: 'src/charts.ts', overlays: 'src/overlays.ts', arrange: 'src/arrange.ts', visibility: 'src/visibility.ts', replay: 'src/replay.ts', stage: 'src/stage.ts' },
  outdir: '../wwwroot/js',
  bundle: true,
  minify: true,
  format: 'esm',
  target: 'es2022',
  legalComments: 'external',
  plugins: [withoutCanvasWorker],
});

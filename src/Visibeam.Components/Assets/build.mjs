import { build } from 'esbuild';

await build({
  entryPoints: { charts: 'src/charts.ts', overlays: 'src/overlays.ts', visibility: 'src/visibility.ts', replay: 'src/replay.ts', stage: 'src/stage.ts' },
  outdir: '../wwwroot/js',
  bundle: true,
  minify: true,
  format: 'esm',
  target: 'es2022',
  legalComments: 'external',
});

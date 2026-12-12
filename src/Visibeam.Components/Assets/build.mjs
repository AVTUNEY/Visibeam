import { build } from 'esbuild';

await build({
  entryPoints: { charts: 'src/charts.ts', overlays: 'src/overlays.ts', visibility: 'src/visibility.ts' },
  outdir: '../wwwroot/js',
  bundle: true,
  minify: true,
  format: 'esm',
  target: 'es2022',
  legalComments: 'external',
});

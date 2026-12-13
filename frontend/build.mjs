#!/usr/bin/env node
// Bundles css/, js/ and fonts/ into the site's wwwroot/clean-bean/ folder.
// The output is committed, so packing the NuGet packages needs no Node: run
// this only after changing a file in this folder, then commit the result.
//
//   cd frontend && npm install && npm run build
//
// Everything is served from /clean-bean/, a folder of its own, so the files
// can never collide with a host site's own style.css or script.js when the
// kit is installed as a package.

import { build } from 'esbuild';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import fs from 'node:fs/promises';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const BASE = '/clean-bean';
const OUT = path.join(HERE, '..', 'template', 'CleanBean.Site', 'wwwroot', 'clean-bean');
const BANNER = '/* GENERATED: do not edit. Source: frontend/ in the Clean Bean repository. Build: npm run build */';

// The scripts that load another script at run time name it by file name
// alone. That would resolve against the page's URL (/menu/), so each one is
// rewritten to its address under BASE. esbuild writes string literals with
// double quotes.
const SCRIPT_REWRITES = [
  { file: 'script.js', from: '"map.js"', to: `"${BASE}/map.js"` },
  { file: 'gallery.js', from: '"lightbox.js"', to: `"${BASE}/lightbox.js"` },
];

async function buildCss() {
  const outfile = path.join(OUT, 'style.css');
  await build({
    entryPoints: [path.join(HERE, 'css', 'main.css')],
    bundle: true,
    charset: 'utf8',
    loader: { '.png': 'empty' },
    external: ['/fonts/*'],
    banner: { css: BANNER },
    outfile,
  });
  // css/fonts.css names the fonts as /fonts/…, which esbuild leaves alone.
  const css = await fs.readFile(outfile, 'utf8');
  if (!css.includes('url("/fonts/') && !css.includes('url(/fonts/')) {
    throw new Error('style.css: expected /fonts/ URLs not found. Did css/fonts.css change? Update buildCss in build.mjs.');
  }
  await fs.writeFile(outfile, css.replaceAll('url("/fonts/', `url("${BASE}/fonts/`).replaceAll('url(/fonts/', `url(${BASE}/fonts/`));
  console.log('style.css built');
}

async function buildJs() {
  const entryPoints = (await fs.readdir(path.join(HERE, 'js')))
    .filter((f) => f.endsWith('.js'))
    .map((f) => path.join(HERE, 'js', f));

  await build({
    entryPoints,
    bundle: true,
    charset: 'utf8',
    format: 'iife',
    banner: { js: BANNER },
    outdir: OUT,
    outbase: path.join(HERE, 'js'),
  });
  console.log('*.js built');

  for (const { file, from, to } of SCRIPT_REWRITES) {
    const filePath = path.join(OUT, file);
    const contents = await fs.readFile(filePath, 'utf8');
    if (!contents.includes(from)) {
      throw new Error(`${file}: expected literal ${from} not found. Did js/${file} change? Update SCRIPT_REWRITES in build.mjs.`);
    }
    await fs.writeFile(filePath, contents.replaceAll(from, to));
    console.log(`${file}: rewrote ${from} to ${to}`);
  }
}

async function copyStaticAssets() {
  await fs.cp(path.join(HERE, 'fonts'), path.join(OUT, 'fonts'), { recursive: true });
  await fs.copyFile(path.join(HERE, 'favicon.svg'), path.join(OUT, 'favicon.svg'));
  console.log('fonts/ and favicon.svg copied');
}

await fs.rm(OUT, { recursive: true, force: true });
await fs.mkdir(OUT, { recursive: true });
await buildCss();
await buildJs();
await copyStaticAssets();

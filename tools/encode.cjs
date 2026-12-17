'use strict';

// node encode.cjs <Preview.Render folder> <output.gif>
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const { GIFEncoder, quantize, nearestColorIndex } = require(
  'gifenc'
);

const [folder, output] = process.argv.slice(2);
if (!folder || !output) throw new Error('Usage: node encode.cjs <folder> <output.gif>');
const width = 760, height = 360, frames = 225;
const pixels = width * height, bytes = pixels * 4;
const raw = zlib.inflateRawSync(fs.readFileSync(path.join(folder, 'frames.rgba.deflate')), {
  maxOutputLength: frames * bytes,
});
if (raw.length !== frames * bytes) throw new Error('Incomplete replay');
if (!raw.subarray(0, bytes).equals(raw.subarray(-bytes))) throw new Error('Loop endpoints differ');

// A common palette keeps the sky stable. Sample more densely on the warm
// character and small effects than on the unmoving, cool-toned skyline.
const samples = new Uint8Array(Math.ceil(raw.length / (4 * 3)) + 4);
let size = 0;
for (let frame = 0; frame < frames; frame += 4) {
  const end = (frame + 1) * bytes;
  for (let i = frame * bytes + frame % 12; i < end; i += 12) {
    if (raw[i] < raw[i + 2] && i % 7) continue;
    samples[size++] = raw[i];
    samples[size++] = raw[i + 1];
    samples[size++] = raw[i + 2];
    samples[size++] = 255;
  }
}
const palette = quantize(samples.slice(0, size), 254);
palette.push([255, 255, 255]);
const transparentIndex = 255;
const colors = new Uint8Array(1 << 24).fill(transparentIndex);
const previous = new Uint8Array(pixels).fill(transparentIndex);
const delta = new Uint8Array(pixels);
const gif = GIFEncoder();

for (let frame = 0; frame < frames; frame++) {
  for (let j = 0, i = frame * bytes; j < pixels; j++, i += 4) {
    const r = raw[i], g = raw[i + 1], b = raw[i + 2];
    const key = (r << 16) | (g << 8) | b;
    let c = colors[key];
    if (c === transparentIndex) c = colors[key] = nearestColorIndex(palette, [r, g, b]);
    delta[j] = c === previous[j] ? transparentIndex : c;
    previous[j] = c;
  }
  const options = { delay: 40, dispose: 1, repeat: 0 };
  if (frame === 0) options.palette = palette.concat([[0, 0, 0]]);
  else Object.assign(options, { transparent: true, transparentIndex });
  gif.writeFrame(delta, width, height, options);
}
gif.finish();
fs.writeFileSync(output, gif.bytesView());
console.log(JSON.stringify({ output, width, height, frames, fps: 25, bytes: gif.bytesView().length }));

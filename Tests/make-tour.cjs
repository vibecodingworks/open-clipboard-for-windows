// Build the README walkthroughs from real WPF frames. Node 22.2+, no npm packages.
// Run from the project root after .\build.ps1 -Test. All output stays in .build.
'use strict';
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const { readFileSync, writeFileSync } = require('node:fs');
const { crc32 } = require('node:zlib');

const dir = '.build/previews';
const number = n => {
  const b = Buffer.alloc(4);
  b.writeUInt32BE(n);
  return b;
};
function chunk(name, payload) {
  const body = Buffer.concat([Buffer.from(name), ...payload]);
  return Buffer.concat([number(body.length - 4), body, number(crc32(body))]);
}

// Reuse the encoder's lossless image data verbatim. All frames fill the canvas.
// The first frame remains an ordinary PNG for clients without animation.
function animate(frames) {
  const header = frames[0].subarray(0, 33);
  const out = [header, chunk('acTL', [number(frames.length), number(0)])];
  let sequence = 0;
  for (const [i, frame] of frames.entries()) {
    assert(frame.subarray(0, 33).equals(header), 'WPF size or pixel format changed');
    const options = Buffer.alloc(14); // offsets, delay, disposal, blend
    options.writeUInt16BE(i === frames.length - 1 ? 350 : 260, 8);
    options.writeUInt16BE(100, 10);
    out.push(chunk('fcTL', [number(sequence++), header.subarray(16, 24), options]));
    let found = false;
    for (let start = 33; start < frame.length;) {
      const end = start + frame.readUInt32BE(start) + 12;
      const type = frame.toString('ascii', start + 4, start + 8);
      assert(end <= frame.length && type !== 'PLTE', 'Unexpected PNG format');
      if (type === 'IDAT') {
        found = true;
        out.push(i === 0 ? frame.subarray(start, end) :
          chunk('fdAT', [number(sequence++), frame.subarray(start + 8, end - 4)]));
      }
      start = end;
    }
    assert(found, 'Missing PNG image');
  }
  return Buffer.concat([...out, chunk('IEND', [])]);
}

for (const english of [false, true]) {
  execFileSync('Tests/bin/Release/net48/OpenClipboard.Tests.exe',
    ['--panel', '--tour', ...(english ? ['--english'] : [])], { stdio: 'inherit' });
  const path = dir + (english ? '/tour-en' : '/tour');
  const frames = [1, 2, 3, 4].map(i => readFileSync(path + '-' + i + '.png'));
  writeFileSync(path + '-still.png', frames[0]);
  writeFileSync(path + '.png', animate(frames));
}

const icon = readFileSync('App/Art/OpenClipboard.ico');
const entries = Array.from({ length: icon.readUInt16LE(4) }, (_, i) => 6 + i * 16);
const entry = entries.find(i => icon[i] === 128 && icon[i + 1] === 128);
assert(entry, 'Missing 128px application icon');
const start = icon.readUInt32LE(entry + 12);
writeFileSync(dir + '/icon.png', icon.subarray(start, start + icon.readUInt32LE(entry + 8)));

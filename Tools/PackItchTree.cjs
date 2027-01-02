// Đóng gói nguyên dữ liệu PNG từ Unity, không giảm xuống bảng màu GIF.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const zlib = require('node:zlib');
const u32 = n => { const b = Buffer.alloc(4); b.writeUInt32BE(n); return b; };
function chunk(name, data) {
    const payload = Buffer.concat([Buffer.from(name), data]);
    let crc = -1;
    for (const byte of payload) {
        crc ^= byte;
        for (let bit = 0; bit < 8; bit++) crc = (crc >>> 1) ^ ((crc & 1) ? 0xedb88320 : 0);
    }
    return Buffer.concat([u32(data.length), payload, u32((~crc) >>> 0)]);
}
const sequence = [0, 2, 4, 6, 8];
const output = [];
let header, counter = 0;
for (const index of sequence) {
    const file = fs.readFileSync('Temp/TechClean/' + String(index).padStart(3,'0') + '.png');
    const pixels = [];
    for (let pos = 8; pos < file.length;) {
        const length = file.readUInt32BE(pos);
        const type = file.toString('ascii',pos+4,pos+8);
        const data = file.subarray(pos+8,pos+8+length);
        if (type === 'IHDR') {
            if (!header) {
                header = data;
                output.push(file.subarray(0,8), chunk(type,data), chunk('acTL', Buffer.concat([u32(sequence.length), u32(0)])));
            }
            assert.deepEqual(data,header);
        }
        if (type === 'IDAT') pixels.push(data);
        pos += length+12;
    }
    const compressed = Buffer.concat(pixels);
    assert.equal(header[9],2);
    assert.equal(zlib.inflateSync(compressed).length, (header.readUInt32BE(0)*3+1)*header.readUInt32BE(4));
    output.push(chunk('fcTL',Buffer.concat([u32(counter++),header.subarray(0,8),Buffer.alloc(8),Buffer.from([0,3,0,10,0,0])])));
    output.push(index === 0 ? chunk('IDAT',compressed) : chunk('fdAT',Buffer.concat([u32(counter++),compressed])));
}
output.push(chunk('IEND',Buffer.alloc(0)));
const image = Buffer.concat(output);
assert(image.length < 3000000);
fs.writeFileSync('Marketing/Thronebound/tech-tree.png',image);
console.log(image.length);

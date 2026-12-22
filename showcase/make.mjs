// Build one self-contained offline field guide. Node 20+ and FFmpeg with libwebp.
import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { execFileSync } from 'node:child_process'
const here = path.dirname(fileURLToPath(import.meta.url))
const root = path.resolve(here, '..')
const dist = path.join(root, 'dist')
const film = path.resolve(process.argv[2] || path.join(dist, 'Shrimpen-Demo.mp4'))
const source = file => path.join(root, file)
const b64 = (mime, data) => 'data:' + mime + ';base64,' + data.toString('base64')
const webp = file => b64('image/webp',execFileSync('ffmpeg', [
    '-loglevel','error','-i',source(file),'-frames:v','1','-c:v','libwebp',
    '-quality','90','-compression_level','5','-f','webp','pipe:1'
], {maxBuffer: 8 * 1024 * 1024, windowsHide:true}))
if (!fs.existsSync(film)) throw Error('Supply the path to Shrimpen-Demo.mp4 as the first argument.')
const count = (n,fn) => Array.from({length:n},(_,i)=>fn(i))
const data = {
    pictures:count(12,i=>webp('assets/p'+i+'.png')),
    scenes:count(3,i=>webp('assets/scene'+i+'.png')),
    album:webp('docs/album.png'),
    calls:fs.readFileSync(source('assets/chicken.pack')).toString('base64'),
    video:b64('video/mp4',fs.readFileSync(film))
}
const template = fs.readFileSync(path.join(here, 'template.html'), 'utf8')
const html = template.replace('/*BUNDLE*/null',()=>JSON.stringify(data))
if (html===template) throw Error('Bundle marker not found')
fs.mkdirSync(dist,{recursive:true})
const out=path.join(dist,'Shrimpen.html')
fs.writeFileSync(out,html)
console.log(out,fs.statSync(out).size)

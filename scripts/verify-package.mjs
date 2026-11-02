import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import {inflateRawSync} from 'node:zlib';
const root=path.resolve('outputs/AudioCompanion-win-x64-0.2.0');
for(const file of ['AudioCompanion.exe','AudioCompanion.dll','AudioCompanion.Core.dll','AudioCompanion.runtimeconfig.json','AudioCompanion.deps.json','SETUP.md','CAPTURE-GUIDE.md','KNOWN-CAPABILITIES.md','THIRD-PARTY-NOTICES.md','licenses/spacebuds-ctl-APACHE-2.0.txt'])assert.ok(fs.statSync(path.join(root,file)).size>0,file+' missing/empty');
const exe=fs.readFileSync(path.join(root,'AudioCompanion.exe'));assert.equal(exe.subarray(0,2).toString(),'MZ');
const runtime=JSON.parse(fs.readFileSync(path.join(root,'AudioCompanion.runtimeconfig.json')));assert.ok(runtime.runtimeOptions.frameworks.some(f=>f.name==='Microsoft.WindowsDesktop.App'&&f.version.startsWith('10.')));
const build=path.resolve('src/AudioCompanion.Windows/bin/Release/net10.0-windows');
for(const file of ['AudioCompanion.exe','AudioCompanion.dll','AudioCompanion.Core.dll','AudioCompanion.runtimeconfig.json','AudioCompanion.deps.json'])assert.deepEqual(fs.readFileSync(path.join(root,file)),fs.readFileSync(path.join(build,file)),'published binary differs from current Release build: '+file);
for(const file of ['SETUP.md','CAPTURE-GUIDE.md','KNOWN-CAPABILITIES.md'])assert.deepEqual(fs.readFileSync(path.join(root,file)),fs.readFileSync(path.join('docs',file)),'stale delivered documentation: '+file);
assert.deepEqual(fs.readFileSync(path.join(root,'THIRD-PARTY-NOTICES.md')),fs.readFileSync('THIRD-PARTY-NOTICES.md'));
if(process.argv.includes('--folder-only')){
 const releases=fs.readdirSync('outputs',{withFileTypes:true}).filter(entry=>entry.isDirectory()&&fs.existsSync(path.join('outputs',entry.name,'AudioCompanion.exe')));
 assert.deepEqual(releases.map(entry=>entry.name),[path.basename(root)],'retain only the current runnable release');
 console.log('PACKAGE VERIFIED (single release folder; binaries match Release build)');
 process.exit(0);
}
function readArchive(file){
 const data=fs.readFileSync(file);let end=data.length-22;
 while(end>=Math.max(0,data.length-65557)&&data.readUInt32LE(end)!==0x06054b50)end--;
 assert.ok(end>=0,'ZIP directory missing');const entries=new Map();let offset=data.readUInt32LE(end+16);
 for(let i=0;i<data.readUInt16LE(end+10);i++){
  assert.equal(data.readUInt32LE(offset),0x02014b50);const nameLength=data.readUInt16LE(offset+28),extra=data.readUInt16LE(offset+30),comment=data.readUInt16LE(offset+32);
  const name=data.subarray(offset+46,offset+46+nameLength).toString('utf8').replaceAll('\\','/');
  const method=data.readUInt16LE(offset+10),size=data.readUInt32LE(offset+20),uncompressed=data.readUInt32LE(offset+24),local=data.readUInt32LE(offset+42);
  assert.equal(data.readUInt32LE(local),0x04034b50);const begin=local+30+data.readUInt16LE(local+26)+data.readUInt16LE(local+28);
  const bytes=data.subarray(begin,begin+size);const content=method===0?bytes:method===8?inflateRawSync(bytes):assert.fail('Unsupported ZIP compression');
  assert.equal(content.length,uncompressed);entries.set(name,content);offset+=46+nameLength+extra+comment;
 }
 return entries;
}
const appArchive=readArchive('outputs/AudioCompanion-win-x64-0.2.0.zip');
for(const file of fs.readdirSync(root,{recursive:true}).filter(file=>fs.statSync(path.join(root,file)).isFile()))
 assert.deepEqual(appArchive.get('AudioCompanion-win-x64-0.2.0/'+file.replaceAll('\\','/')),fs.readFileSync(path.join(root,file)),`stale or missing package file ${file}`);
const sourceArchive=readArchive('outputs/AudioCompanion-source.zip');
for(const directory of ['src','tests','scripts','docs'])for(const file of fs.readdirSync(directory,{recursive:true}).filter(file=>!file.split(/[\\/]/).some(p=>['bin','obj'].includes(p))&&fs.statSync(path.join(directory,file)).isFile())){
 const relative=(directory+'/'+file).replaceAll('\\','/');assert.deepEqual(sourceArchive.get(relative),fs.readFileSync(relative),'stale or missing source '+relative);
}
for(const file of ['README.md','AGENTS.md','CLAUDE.md','MILESTONES.md','AudioCompanion.slnx','THIRD-PARTY-NOTICES.md','Directory.Build.props','NuGet.Config'])assert.deepEqual(sourceArchive.get(file),fs.readFileSync(file),'missing source metadata '+file);
for(const name of sourceArchive.keys())assert.ok(!/(^|\/)(work|outputs|\.git|\.unlazy)(\/|$)|(^|\/)GATES\.md$|\.(btsnoop|pcap|pcapng)$/i.test(name),'private or generated material in source archive: '+name);
assert.ok(fs.readFileSync('outputs/MILESTONES.md','utf8').includes('Milestone 4'));
console.log('PACKAGE VERIFIED');

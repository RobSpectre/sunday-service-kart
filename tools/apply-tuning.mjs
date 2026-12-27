// Makes a saved tuning the shipped one, for every kart and both platforms.
// Usage: node tools/apply-tuning.mjs path/to/tuning.json [--dry-run]
// The file comes from the pause menu of a tuning build.
import {readFile,writeFile} from 'node:fs/promises';
import {pathToFileURL} from 'node:url';

export const TABLE=new URL('../UnityClient/Assets/Scripts/SimTuning.cs',import.meta.url);

// One row to a line: new Entry(Knob.Turn, "corner.turn", Corner, "Steering", 1f, .5f, 2f, ...
const ROW=/(new Entry\(Knob\.\w+,\s*"([^"]+)",\s*\w+,\s*"([^"]+)",\s*)(-?[\d.]+)f(,\s*(-?[\d.]+)f,\s*(-?[\d.]+)f)/g;

const literal=v=>String(Number(v.toFixed(4))).replace(/^(-?)0\./,'$1.')+'f';

export function applyTuning(source,saved)
{
    const values=saved?.values;
    if(!values || typeof values!=='object')throw new Error('This is not a tuning file: it has no "values".');
    const changes=[],known=new Set();
    const out=source.replace(ROW,(all,head,key,name,now,tail,min,max)=>{
        known.add(key);
        if(!(key in values))return all;
        const value=values[key];
        if(typeof value!=='number' || !Number.isFinite(value))throw new Error(`${key} is not a number.`);
        if(value<Number(min)-1e-6 || value>Number(max)+1e-6)throw new Error(`${key} is ${value}, outside ${min} to ${max}.`);
        if(Math.abs(value-Number(now))<1e-5)return all;
        changes.push({key,name,from:Number(now),to:value});
        return head+literal(value)+tail;
    });
    if(!known.size)throw new Error('The tuning table in SimTuning.cs has changed shape.');
    const unknown=Object.keys(values).filter(k=>!known.has(k));
    return {source:out,changes,unknown,count:known.size};
}

if(process.argv[1] && import.meta.url===pathToFileURL(process.argv[1]).href)
{
    const path=process.argv[2];
    if(!path){console.error('Usage: node tools/apply-tuning.mjs path/to/tuning.json [--dry-run]');process.exit(2);}
    const {source,changes,unknown}=applyTuning(await readFile(TABLE,'utf8'),JSON.parse(await readFile(path,'utf8')));
    for(const c of changes)console.log(`${c.name.padEnd(24)} ${c.key.padEnd(20)} ${c.from} -> ${c.to}`);
    if(unknown.length)console.log('Not in this version, left out: '+unknown.join(', '));
    if(!changes.length)console.log('Nothing to change.');
    else if(process.argv.includes('--dry-run'))console.log('Dry run, nothing written.');
    else {await writeFile(TABLE,source);console.log(`${changes.length} values are now the shipped ones.`);}
}

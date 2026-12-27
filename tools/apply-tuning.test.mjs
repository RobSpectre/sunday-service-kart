import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {test} from 'node:test';
import {applyTuning,TABLE} from './apply-tuning.mjs';

const source=await readFile(TABLE,'utf8');

test('a saved slider becomes the shipped value and nothing else moves',()=>{
    const {source:out,changes}=applyTuning(source,{values:{'corner.turn':1.42,'paint.slow':.012}});
    assert.deepEqual(changes.map(c=>[c.key,c.to]),[['corner.turn',1.42],['paint.slow',.012]]);
    const before=source.split('\n'),after=out.split('\n');
    assert.equal(after.length,before.length);
    assert.equal(after.filter((line,i)=>line!==before[i]).length,2);
    assert.match(out,/"corner\.turn",\s+Corner, "Steering",\s+1\.42f, \.5f, 2f/);
});

test('applying the same file twice changes nothing',()=>{
    const saved={values:{'corner.grip':1.33,'paint.push':2.4}};
    const once=applyTuning(source,saved).source;
    assert.equal(applyTuning(once,saved).source,once);
    assert.deepEqual(applyTuning(once,saved).changes,[]);
});

test('every row of the table can be set',()=>{
    const {count}=applyTuning(source,{values:{}});
    assert.equal(count,source.match(/new Entry\(Knob\./g).length);
});

test('a damaged file is refused and an old slider is only mentioned',()=>{
    assert.throws(()=>applyTuning(source,{}),/not a tuning file/);
    assert.throws(()=>applyTuning(source,{values:{'corner.turn':9}}),/outside/);
    assert.throws(()=>applyTuning(source,{values:{'corner.turn':'fast'}}),/not a number/);
    assert.deepEqual(applyTuning(source,{values:{'corner.gone':1}}).unknown,['corner.gone']);
});

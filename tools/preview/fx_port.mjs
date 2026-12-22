#!/usr/bin/env node
// Turns the game's skill effects (SkillFx.cs, SkillFx.Signature.cs) into JavaScript for the preview
// page, and lists which effect each hunter's skill uses. Run it again after changing either file, so
// the page keeps showing what the game plays. Needs acorn (npm i acorn).
//   node fx_port.mjs <out fx_game.js> <out skills.json>
// The C# is regular enough for text rules to make it JavaScript; acorn then turns + - * / into
// $add $sub $mul $div, because the game adds and scales vectors and colours with them.
import fs from 'fs';import path from 'path';import {fileURLToPath,pathToFileURL} from 'url';import {createRequire} from 'module';
const here=path.dirname(fileURLToPath(import.meta.url)),S=path.join(here,'../../unity/Assets/Ranksurge/Scripts/');
const {parse}=createRequire(pathToFileURL(process.cwd()+'/x.js'))('acorn');
const read=f=>fs.readFileSync(S+f,'utf8').replace(/\r/g,'');
const [,,outJs,outSkills]=process.argv;

const TYPE='(?:IFxUnit|SpriteRenderer|List<IFxUnit>|SkillKind|Color|Vector3|Action<int>|Func<float, float>|float|bool|int|string)';
function toJs(src){
  let s=src.replace(/\/\/.*$/gm,'');
  s=s.slice(s.indexOf('{',s.indexOf('static partial class SkillFx'))+1);s=s.slice(0,s.lastIndexOf('}',s.lastIndexOf('}')-1));
  const params=p=>p.split(/,\s*(?![^<,]*>)/).map(x=>x.trim().replace(new RegExp('^(?:ref )?'+TYPE+'\\s+'),'')).join(', ');
  s=s.replace(/public static void Aura[\s\S]*?\n        }\n/,'').replace(/static bool Still\(.*\n/,'').replace(/public static Func<.*Field;/,'');
  s=s.replace(/(?:public )?static (IEnumerator|void|Vector3|List<IFxUnit>) (\w+)\(([^)]*)\)\s*=>\s*([^;]+);/g,(_,t,n,p,b)=>`function ${n}(${params(p)}) { return ${b}; }`);
  // Play and Signature only hand back another routine; the rest are iterators.
  s=s.replace(/(?:public )?static (IEnumerator|void|Vector3|List<IFxUnit>) (\w+)\(([^)]*)\)/g,(_,t,n,p)=>`function${t==='IEnumerator'&&!/^(Play|Signature)$/.test(n)?'*':''} ${n}(${params(p)})`);
  s=s.replace(/static readonly Color /g,'const ').replace(/yield return /g,'yield ').replace(/yield break/g,'return');
  s=s.replace(/\bforeach \(var (\w+) in /g,'for (const $1 of ').replace(/\bnew List<[^>]*>\(\)/g,'[]').replace(/\.Count\b/g,'.length').replace(/\.Add\(/g,'.push(');
  s=s.replace(/\.IndexOf\(/g,'.indexOf(').replace(/\.Where\(/g,'.filter(').replace(/\.OrderBy\((\w+ => [^()]*)\)/g,'.slice().sort($$by($1))').replace(/\.ToList\(\)/g,'');
  s=s.replace(/\((?:float|Vector3)\)(?=[\w(])/g,'').replace(/\(int\)\(/g,'Math.trunc(').replace(/(\d(?:\.\d+)?)f\b/g,'$1');
  s=s.replace(/\b(?:const int|const float|var|float|int|bool|Color|Vector3)\s+(?=\w+\s*(?:=|,|;))/g,'let ').replace(/UnityEngine\.(?=Random|Object)/g,'');
  s=s.replace(/\bSkillKind\.(\w+)/g,"'$1'");
  return s;
}
function ops(js){
  const ast=parse(js,{ecmaVersion:2022,sourceType:'script'}),fn={'+':'$add','-':'$sub','*':'$mul','/':'$div'};
  const kids=n=>Object.entries(n).filter(([k])=>k!=='type').flatMap(([,v])=>Array.isArray(v)?v:[v]).filter(v=>v&&typeof v.type==='string').sort((a,b)=>a.start-b.start);
  const lit=n=>n.type==='Literal'||n.type==='UnaryExpression'&&lit(n.argument);
  const out=n=>{
    if(n.type==='BinaryExpression'&&fn[n.operator]&&!(lit(n.left)&&lit(n.right)))return `${fn[n.operator]}(${out(n.left)}, ${out(n.right)})`;
    if(n.type==='AssignmentExpression'&&/^[-+*/]=$/.test(n.operator))return `${out(n.left)} = ${fn[n.operator[0]]}(${out(n.left)}, ${out(n.right)})`;
    let s='',at=n.start;for(const k of kids(n)){if(k.start<at)continue;s+=js.slice(at,k.start)+out(k);at=k.end}return s+js.slice(at,n.end)};
  return out(ast);
}
const js=toJs(read('Game/SkillFx.cs'))+'\n'+toJs(read('Game/SkillFx.Signature.cs'));
fs.writeFileSync(outJs,'// Made by tools/preview/fx_port.mjs from SkillFx.cs and SkillFx.Signature.cs. Do not edit.\n'+'window.RankFxGame=rt=>{const{Vector3,Color,Quaternion,WaitForSeconds,Mathf,Random,Time,Ease,Palette,Sfx,App,Tween,Art,Fx,Object,Still,$add,$sub,$mul,$div,$by}=rt;let Field=null;\n'+ops(js).replace(/^\s*\n/gm,'').replace(/^ {8}/gm,'')+'\nreturn{Play,setField(f){Field=f}}};\n');

// Which effect each skill plays, the hunter's glow colour, and whether the game steps in for the hit.
const data=read('Core/GameData.cs'),melee=[...read('Game/BattleScreen.cs').match(/MeleeFx = [^{]*\{([^}]*)\}/)[1].matchAll(/"([^"]+)"/g)].map(m=>m[1]);
const out={},blocks=data.slice(data.indexOf('Dictionary<string, HunterData> Hunters')).split(/\n            \["/).slice(1);
for(const b of blocks){
  const id=b.slice(0,b.indexOf('"')),glow=b.match(/glow = "(#\w+)"/);if(!/new HunterData/.test(b.slice(0,80))||!glow)continue;
  const skills=[...b.matchAll(/S\(([BKU]), "([^"]+)", SkillKind\.(\w+), "([^"]+)"/g)].slice(0,3);
  if(skills.length!==3)throw Error(id+': found '+skills.length+' skills');
  out[id]={glow:glow[1],skills:skills.map(([,,name,kind,fx])=>({name,kind,fx,...(melee.includes(fx)?{melee:true}:{})}))};
}
fs.writeFileSync(outSkills,JSON.stringify(out,null,1));console.log(Object.keys(out).length+' hunters, '+new Set(Object.values(out).flatMap(h=>h.skills.map(s=>s.fx))).size+' effects');

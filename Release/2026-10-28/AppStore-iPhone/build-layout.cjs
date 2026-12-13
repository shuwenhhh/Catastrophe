const fs=require('fs'), path=require('path');
const {execFileSync}=require('child_process');
const sharp=require('/Users/shuwen/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root='/Users/shuwen/Desktop/CatChaosUnity/catastrophe';
const out=__dirname;
const font=root+'/Assets/Resources/Fonts/LilitaOne-Regular.ttf';
const body='/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf';
const cocoa='#4A2A1B';
const specs=[
 {file:'01-tiny-paws',shot:'iPhone-02-mischief.png',title:['Tiny paws.','Big trouble.'],copy:['Jump, push, and make','a little mess.'],bg:'#FFF5E4',accent:'#6F8757'},
 {file:'02-treasure-hunt',shot:'iPhone-03-treasures.png',title:['Find it.','Topple it.'],copy:['Three treasures.','One mischievous kitten.'],bg:'#EEF1DD',accent:'#718750'},
 {file:'03-hide',shot:'iPhone-04-inspection.png',title:['Uh-oh.','Time to hide!'],copy:['Keep out of sight','when your owner checks in.'],bg:'#FCE9DD',accent:'#B85D43'},
 {file:'04-victory',shot:'iPhone-05-victory.png',title:['All found.','You win!'],copy:['Finish your treasure hunt.','Leave a little chaos behind.'],bg:'#FFF2CE',accent:'#7C874D'}
];
const esc=s=>s.replace(/&/g,'&amp;').replace(/</g,'&lt;');
async function text(t,x,y,size,color=cocoa,kind='title',max=660) {
 const ff=kind==='title'?font:body, fam=kind==='title'?'Lilita One':'Arial Rounded MT Bold';
 let b,m;
 do {b=await sharp(execFileSync('/private/tmp/cat-store-fonts/type',[ff,String(size),t,color])).png().toBuffer();m=await sharp(b).metadata();if(m.width<=max)break;size-=2;}while(size>12);
 return {input:b,left:x,top:y};
}
(async()=>{
 const meta=[];
 for(let i=0;i<specs.length;i++){
  const s=specs[i], x=790,y=203,w=1990,h=Math.round(w*1320/2868),radius=36;
  const source=path.join(root,'Validation/Release20261028/Screenshots',s.shot);
  const frame=Buffer.from(`<svg width="2868" height="1320"><rect width="2868" height="1320" fill="${s.bg}"/><rect x="${x-13}" y="${y+10}" width="${w+26}" height="${h+26}" rx="${radius+13}" fill="${s.accent}" opacity=".19"/><rect x="${x-13}" y="${y-13}" width="${w+26}" height="${h+26}" rx="${radius+13}" fill="#FFFDF5" stroke="#D7C5A6" stroke-width="3"/><rect x="108" y="1128" width="95" height="9" rx="4.5" fill="${s.accent}"/></svg>`);
  const mask=Buffer.from(`<svg width="${w}" height="${h}"><rect width="${w}" height="${h}" rx="${radius}" fill="white"/></svg>`);
  const shot=await sharp(source).resize(w,h).composite([{input:mask,blend:'dest-in'}]).png().toBuffer();
  const layers=[{input:shot,left:x,top:y}];
  layers.push(await text('CATASTROPHE!',108,98,55,cocoa));
  layers.push(await text(s.title[0],108,390,122,cocoa));
  layers.push(await text(s.title[1],108,530,122,s.accent));
  for(let j=0;j<s.copy.length;j++)layers.push(await text(s.copy[j],110,729+j*57,40,cocoa,'body'));
  layers.push(await text('A COZY CAT ADVENTURE',108,1180,26,s.accent,'body'));
  const composed=await sharp(frame).composite(layers).png().toBuffer();
  await sharp(composed).flatten({background:s.bg}).removeAlpha().withIccProfile('srgb').png().toFile(path.join(out,s.file+'.png'));
  fs.copyFileSync(source,path.join(out,s.file+'-gameplay.png'));
  meta.push({file:s.file+'.png',width:2868,height:1320,source:s.shot,title:s.title.join(' '),notes:'Real Unity Play Mode capture, composed with typography. Capture camera staged for framing; no scene saved and no app feature added.'});
 }
 const thumbs=[];
 for(let i=0;i<specs.length;i++) thumbs.push({input:await sharp(path.join(out,specs[i].file+'.png')).resize(1147,528).toBuffer(),left:24+(i%2)*1171,top:24+Math.floor(i/2)*552});
 await sharp({create:{width:2366,height:1128,channels:3,background:'#E5DCCB'}}).composite(thumbs).png().toFile(path.join(out,'preview.png'));
 fs.writeFileSync(path.join(out,'manifest.json'),JSON.stringify(meta,null,2));
 console.log('Created 4 landscape iPhone store layouts + source captures + preview.');
})();

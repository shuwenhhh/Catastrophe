"""Package actual Unity captures as an animated preview; no generated frames."""
from pathlib import Path
from PIL import Image
import json,sys
root=Path('/Users/shuwen/Desktop/CatChaosUnity')
high_tuck='--high-tuck' in sys.argv
folder=root/('catastrophe/Validation/HighTuckJump' if high_tuck else 'catastrophe/Validation/NaturalJump')
clips={}
for name,sub in [('step','step-up-frames'),('high','frames')]:
    paths=sorted((folder/sub).glob('frame-*.png'))
    clips[name]=[p.relative_to(root).as_posix() for p in paths]
    frames=[Image.open(p).convert('RGB').resize((800,600),Image.Resampling.LANCZOS) for p in paths]
    frames[0].save(folder/f'{name}-jump.gif',save_all=True,append_images=frames[1:],duration=[34]*(len(frames)-1)+[600],loop=0,optimize=True)
html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Natural Step-Up · Catastrophe</title><style>
*{box-sizing:border-box}body{margin:0;background:#f8f2e7;color:#473222;font-family:ui-rounded,-apple-system,BlinkMacSystemFont,sans-serif}main{max-width:1050px;margin:32px auto;padding:0 24px}header{display:flex;align-items:end;justify-content:space-between;gap:20px}small{font-size:12px;letter-spacing:.08em;color:#81725e}h1{font-size:28px;margin:8px 0}p{font-size:14px;color:#81725e;line-height:1.6;margin:8px 0 20px}.tabs{display:flex;gap:8px;margin-bottom:12px}button{border:0;border-radius:24px;padding:11px 18px;font:inherit;font-size:14px;font-weight:600;background:#e8e3d5;color:#584a37;cursor:pointer}button.active{background:#789367;color:#fffdf3}button:focus-visible,input:focus-visible{outline:3px solid #d89f68;outline-offset:3px}button:hover{filter:brightness(.96)}.stage{position:relative;background:#e2dcc8;border-radius:20px;overflow:hidden;aspect-ratio:4/3;max-height:70vh;margin:auto;box-shadow:0 8px 30px #5d452012}.stage img{display:block;width:100%;height:100%;object-fit:contain}.badge{position:absolute;left:16px;top:16px;border-radius:20px;background:#fffaf1e8;padding:8px 12px;font-size:12px}.controls{display:flex;gap:10px;align-items:center;margin-top:16px}input{flex:1;accent-color:#789367;min-width:60px}.counter{font-size:12px;min-width:45px;text-align:right;color:#81725e}.note{margin-top:16px;font-size:13px}@media(max-width:600px){main{margin:20px auto;padding:0 12px}h1{font-size:23px}header{display:block}.controls{flex-wrap:wrap}input{flex-basis:45%}}
</style><main><header><div><small>CATASTROPHE · ANIMATION PREVIEW</small><h1>A — Natural Step-Up</h1></div><small>Unity 实机录制 · 当前猫咪模型</small></header>
<p>下蹲蓄力、后腿蹬地、收爪腾空、伸爪落地。可以慢放或拖动进度，查看动作衔接。</p>
<div class="tabs"><button class="active" data-clip="step">椅子 → 桌面</button><button data-clip="high">原地高跳</button></div>
<div class="stage"><img id="frame" alt="当前猫咪的实机跳跃动作"><span class="badge" id="phase">自然跳上桌面</span></div>
<div class="controls"><button id="play" class="active">暂停</button><button id="speed">0.5× 慢放</button><button id="replay">重播</button><input aria-label="逐帧查看" id="seek" type="range" min="0" value="0" step="1"><span id="counter" class="counter"></span></div>
<p class="note">动作已接入游戏。这是实际运行画面；原模型外形、花纹与跳跃高度保留。</p></main>
<script>const clips=__CLIPS__;let name='step',i=0,playing=true,speed=.5,last=0,wait=0;const img=document.querySelector('#frame'),seek=document.querySelector('#seek');
Object.values(clips).flat().forEach(src=>{const im=new Image;im.src=src});
function draw(){img.src=clips[name][i];seek.max=clips[name].length-1;seek.value=i;document.querySelector('#counter').textContent=`${i+1} / ${clips[name].length}`;document.querySelector('#phase').textContent=name==='step'?'自然跳上桌面':'长按高跳';}
function playLabel(){document.querySelector('#play').textContent=playing?'暂停':'播放'}
document.querySelector('#play').onclick=()=>{playing=!playing;playLabel()};document.querySelector('#speed').onclick=e=>{speed=speed===.5?1:.5;e.target.textContent=speed===.5?'0.5× 慢放':'1× 正常'};
document.querySelector('#replay').onclick=()=>{i=0;wait=0;playing=true;playLabel();draw()};seek.oninput=()=>{i=+seek.value;playing=false;playLabel();draw()};
document.querySelectorAll('[data-clip]').forEach(b=>b.onclick=()=>{name=b.dataset.clip;i=0;wait=0;playing=true;playLabel();document.querySelectorAll('[data-clip]').forEach(x=>x.classList.toggle('active',x===b));draw()});
function tick(t){const d=Math.min(100,t-last);last=t;if(playing){wait+=d*speed;if(wait>=1000/30){wait-=1000/30;if(i<clips[name].length-1)i++;else if(wait>500){i=0;wait=0}draw();if(i===clips[name].length-1)wait+=1000/30;}}requestAnimationFrame(tick)}draw();requestAnimationFrame(tick);</script></html>'''
if high_tuck:
    html=html.replace('Natural Step-Up','High Tuck').replace('A — High Tuck','B — High Tuck')
    html=html.replace('椅子 → 桌面','地面 → 椅面').replace('自然跳上桌面','收腿跳上椅面')
    html=html.replace('下蹲蓄力、后腿蹬地、收爪腾空、伸爪落地。','深蹲蓄力、蹬地向上、四爪收拢、前爪伸出、落地缓冲。')
(root/('high-tuck-jump-preview.html' if high_tuck else 'natural-jump-preview.html')).write_text(html.replace('__CLIPS__',json.dumps(clips)),encoding='utf-8')
print({name:len(paths) for name,paths in clips.items()})

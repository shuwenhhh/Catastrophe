"""Package actual Unity frames; normalize Metal capture orientation for playback."""
from pathlib import Path
import csv
from PIL import Image

project = Path(__file__).resolve().parents[1]
folder = project / 'Validation/CoverMotion'
with (folder / 'timing.csv').open() as stream:
    rows = list(csv.reader(stream))
# The editor's Metal ScreenCapture render-target readback is vertically inverted.
# This only normalizes the video capture orientation; artwork is not repainted.
frames = [Image.open(folder / row[0]).convert('RGB').transpose(Image.Transpose.FLIP_TOP_BOTTOM) for row in rows]
times = [float(row[1]) for row in rows]
durations = [max(20, round(1000 * (b - a))) for a, b in zip(times, times[1:])] + [90]
frames[0].save(folder / 'menu-kitten-motion.webp', save_all=True,
               append_images=frames[1:], duration=durations, loop=0,
               lossless=True, method=5)
frames[0].save(folder / 'menu-kitten-still.png')
palette = frames[0].quantize(colors=256)
gif = [frame.quantize(palette=palette, dither=Image.Dither.NONE) for frame in frames]
gif[0].save(folder / 'menu-kitten-motion.gif', save_all=True,
            append_images=gif[1:], duration=durations, loop=0, optimize=True)

html = '''<!doctype html>
<html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>CATASTROPHE! · 小猫开场动态</title>
<style>
*{box-sizing:border-box}body{margin:0;min-height:100vh;background:#f5efdf;color:#543626;font:16px system-ui,sans-serif;display:grid;place-items:center;padding:24px}
main{width:min(1360px,100%)}header{display:flex;align-items:center;justify-content:space-between;gap:24px;margin-bottom:18px}h1{font-size:23px;margin:0 0 6px}p{margin:0;color:#8a7664;font-size:14px;line-height:1.6}
img{display:block;width:100%;height:auto;border-radius:20px;box-shadow:0 16px 45px #5a41201c}button{border:1px solid #738a59;background:#809565;color:#fff9ee;border-radius:24px;padding:11px 22px;font:600 14px system-ui;white-space:nowrap;cursor:pointer}button:active{transform:scale(.96)}
footer{margin-top:14px;color:#8a7664;font-size:13px}@media(max-width:650px){body{padding:14px}header{align-items:flex-start}h1{font-size:19px}}
</style>
<main><header><div><h1>小猫开场动态</h1><p>轻轻眨眼，微微呼吸，耳朵偶尔动一下。</p></div><button id="toggle">查看静态</button></header>
<img id="preview" src="catastrophe/Validation/CoverMotion/menu-kitten-motion.webp" alt="游戏主菜单中，小猫自然眨眼的实际录制">
<footer>Unity 实际运行录制 · 循环预览 · 已加入游戏主菜单</footer></main>
<script>
const image=document.getElementById('preview'),button=document.getElementById('toggle');let playing=true;
button.onclick=()=>{playing=!playing;image.src='catastrophe/Validation/CoverMotion/menu-kitten-'+(playing?'motion.webp':'still.png');button.textContent=playing?'查看静态':'播放动态'};
if(matchMedia('(prefers-reduced-motion: reduce)').matches)button.click();
</script></html>'''
(project.parent / 'menu-kitten-preview.html').write_text(html)
print(f'Packaged {len(frames)} live frames ({sum(durations)/1000:.2f}s), preview: {project.parent / "menu-kitten-preview.html"}')

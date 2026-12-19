#!/usr/bin/env python3
"""마중불 트레일러 조립(12/19). 장면마다 mp4 하나를 만들고 이어 붙인다. python3 build.py [장면 번호들]

재료: HouseTrailerRecorder(F10)로 남긴 .scratch/trailer/clip_NN/ 의 JPG를 mp4로 묶은 것(S 폴더의 c1a~c5.mp4, 30fps).
  c1 = 첫 녹화(타이틀부터 꺼진 불까지), c2·c3 = 남은 자리로 끝난 판, c5 = 빼앗은 불로 끝난 판.
이어 붙이기: s01~s08, s10, s09, s11~s16 순서로 concat(-c copy) → audio.py가 만든 audio.wav를 입힌다.
경로(S, MJ)는 만든 환경의 것이라 다시 쓸 때는 고쳐야 한다. 게임 장면은 밝기를 조금 올렸다(gamma 1.15~1.3).
"""
import subprocess, sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

S = '/mnt/user-data/uploads/Majungbul/.scratch/trailer/seg'
MJ = '/tmp/mj'
FONT = f'{MJ}/Assets/Fonts/GowunBatang-Regular.ttf'
TFONT = f'{MJ}/Assets/Fonts/Diphylleia-Regular.ttf'
W, H, FPS = 1920, 1080, 30
ENC = ['-c:v', 'libx264', '-crf', '17', '-preset', 'veryfast', '-pix_fmt', 'yuv420p', '-r', str(FPS), '-an']
BONE = (232, 226, 212)

def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0: print(r.stderr[-1500:]); raise SystemExit(1)

def text_png(path, lines, size=50, y=None, color=BONE, font=FONT, spacing=1.55, bg=None, small=None):
    """가운데 맞춘 글. bg가 None이면 투명 바탕(자막), 색이면 꽉 찬 카드."""
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0) if bg is None else bg + (255,))
    f = ImageFont.truetype(font, size)
    hs = [f.getbbox(l)[3] for l in lines]; lh = int(size * spacing)
    total = lh * (len(lines) - 1) + size
    y0 = (H - total) // 2 if y is None else y
    sh = Image.new('RGBA', (W, H), (0, 0, 0, 0)); ds = ImageDraw.Draw(sh); d = ImageDraw.Draw(im)
    for i, l in enumerate(lines):
        w = f.getlength(l); x = (W - w) / 2
        if bg is None:
            for dx, dy in ((0, 3), (2, 2), (-2, 2), (0, -1)): ds.text((x + dx, y0 + i * lh + dy), l, font=f, fill=(0, 0, 0, 255))
        d.text((x, y0 + i * lh), l, font=f, fill=color + (255,))
    if bg is None:
        sh = sh.filter(ImageFilter.GaussianBlur(5)); sh2 = Image.alpha_composite(sh, sh)
        im = Image.alpha_composite(sh2, im)
    if small:
        f2 = ImageFont.truetype(FONT, small[1]); w = f2.getlength(small[0])
        ImageDraw.Draw(im).text(((W - w) / 2, small[2]), small[0], font=f2, fill=(150, 142, 130, 255))
    im.save(path)

def gameplay(out, seg, ss, dur, speed=1.0, gamma=1.22, caps=(), zoom=None, fin=0.0, fout=0.0, sat=1.05):
    """seg의 ss초부터 dur초(원본 시간)를 잘라 1080p로. caps: (png, 나타남, 사라짐) 결과 시간 기준. zoom: (끝 배율, fx, fy)."""
    odur = dur / speed
    cmd = ['ffmpeg', '-loglevel', 'error', '-y', '-ss', f'{ss}', '-t', f'{dur}', '-i', f'{S}/{seg}.mp4']
    for c in caps: cmd += ['-i', c[0]]
    v = f'[0:v]setpts=(PTS-STARTPTS)/{speed},fps={FPS}'
    if zoom:
        z, fx, fy = zoom; n = int(odur * FPS)
        v += f",scale=3840:2160:flags=lanczos,zoompan=z='1+{z - 1}*on/{n}':x='(iw-iw/zoom)*{fx}':y='(ih-ih/zoom)*{fy}':d=1:s={W}x{H}:fps={FPS}"
    else:
        v += f',scale={W}:{H}:flags=lanczos'
    v += f',eq=gamma={gamma}:saturation={sat}'
    if fin: v += f',fade=in:st=0:d={fin}'
    if fout: v += f',fade=out:st={odur - fout}:d={fout}'
    v += '[v0]'; last = 'v0'
    for i, (png, a, b) in enumerate(caps):
        v += f';[{i + 1}:v]format=rgba,loop=-1:1:0,trim=duration={odur},setpts=PTS-STARTPTS,fade=in:st={a}:d=0.45:alpha=1,fade=out:st={b - 0.45}:d=0.45:alpha=1[c{i}];[{last}][c{i}]overlay=0:0:shortest=1[v{i + 1}]'
        last = f'v{i + 1}'
    cmd += ['-filter_complex', v, '-map', f'[{last}]', '-t', f'{odur}'] + ENC + [out + '.tmp.mp4']
    run(cmd); os.replace(out + '.tmp.mp4', out)

def still(out, png, dur, fin=0.5, fout=0.5):
    vf = f'format=yuv420p,loop=-1:1,trim=duration={dur},fade=in:st=0:d={fin},fade=out:st={dur - fout}:d={fout}'
    run(['ffmpeg', '-loglevel', 'error', '-y', '-framerate', str(FPS), '-i', png, '-vf', vf] + ENC + [out + '.tmp.mp4'])
    os.replace(out + '.tmp.mp4', out)

def cap(name, lines, y=870, size=50):
    p = f'cap_{name}.png'; text_png(p, lines, size=size, y=y); return p

def title_png(path):
    bg = Image.open(f'{MJ}/Assets/Art/UI/title.png').convert('RGB').resize((W, H), Image.NEAREST)
    logo = Image.open(f'{MJ}/Assets/Art/UI/title_logo.png').convert('RGBA'); logo = logo.resize((logo.width * 2, logo.height * 2), Image.LANCZOS)
    im = bg.convert('RGBA')
    shade = Image.new('RGBA', (W, H), (0, 0, 0, 0)); ImageDraw.Draw(shade).rectangle((0, 0, 1000, H), fill=(0, 0, 0, 70)); shade = shade.filter(ImageFilter.GaussianBlur(120))
    im = Image.alpha_composite(im, shade)
    im.alpha_composite(logo, (150, 250))
    d = ImageDraw.Draw(im); f = ImageFont.truetype(FONT, 38); f2 = ImageFont.truetype(FONT, 28)
    d.text((176, 690), '소리로 아이를 이끄는 민속 공포', font=f, fill=BONE + (255,))
    d.text((176, 760), '한 판 3~5분  ·  결말 세 가지  ·  Windows', font=f2, fill=(176, 168, 154, 255))
    d.text((176, 960), '게임엔진 I 기말 프로젝트  ·  제작 황윤선', font=f2, fill=(140, 132, 120, 255))
    im.convert('RGB').save(path)

SCENES = {}
def scene(n):
    def deco(fn): SCENES[n] = fn; return fn
    return deco

@scene(1)   # 훅: 선풍기를 울리자 아이가 돌아본다
def s1(o): gameplay(o, 'c1b', 71.9, 5.0, caps=[(cap('1a', ['산 사람은 나를 보지 못한다.']), 0.25, 2.35), (cap('1b', ['소리라면, 닿을 것이다.']), 2.6, 4.85)], fin=0.6)
@scene(2)   # 카드: 오봉
def s2(o): text_png('card_obon.png', ['오봉.', '떠난 이들이 집으로 돌아오는 나흘.'], size=54, bg=(0, 0, 0)); still(o, 'card_obon.png', 3.3)
@scene(3)   # 아이가 마중불을 켠다
def s3(o): gameplay(o, 'c1a', 50.6, 4.4, speed=1.15, caps=[(cap('3a', ['아이가 마중불을 켰다.']), 0.5, 3.5)], fin=0.5)
@scene(4)   # 검은 형체가 불을 따라 들어온다
def s4(o): gameplay(o, 'c1a', 66.2, 6.2, speed=1.6, caps=[(cap('4a', ['나는 그 불을 따라왔다.']), 0.5, 3.5)])
@scene(5)   # 시계를 울려 아이를 부른다
def s5(o): gameplay(o, 'c1c', 15.2, 6.0, caps=[(cap('5a', ['물건을 울려, 내가 돌아왔음을 알린다.']), 0.6, 5.2)])
@scene(6)   # "…오셨어요?"
def s6(o): gameplay(o, 'c1d', 14.2, 2.8)
@scene(7)   # 창밖에 서 있는 그것
def s7(o): gameplay(o, 'c3a', 30.2, 5.0, gamma=1.3, zoom=(1.9, 0.349, 0.74), caps=[(cap('7a', ['창밖에, 누가 서 있다.']), 2.0, 4.7)])
@scene(8)   # 불이 나간다
def s8(o): gameplay(o, 'c1d', 31.2, 5.6, gamma=1.15, fout=0.25)
@scene(9)   # 어둠 속에서 소리로 이끈다
def s9(o): gameplay(o, 'c3a', 91.3, 5.2, gamma=1.3, caps=[(cap('9a', ['어둠 속에서, 소리로 아이를 이끈다.']), 0.5, 4.6)], fin=0.25)
@scene(10)  # 창밖의 그것
def s10(o): gameplay(o, 'c3a', 73.3, 2.6, gamma=1.3)
@scene(11)  # 아이가 창 쪽으로 걸어간다
def s11(o): gameplay(o, 'c2a', 63.2, 3.2, gamma=1.3, caps=[(cap('11a', ['창밖의 그것도, 아이를 부른다.']), 0.2, 3.0)])
@scene(12)  # 붉어지는 화면
def s12(o): gameplay(o, 'c2a', 69.4, 2.6, gamma=1.3)
@scene(13)  # 정적 → 창 그림 → 암전
def s13(o): gameplay(o, 'c2b', 16.5, 2.55, gamma=1.3)
@scene(14)  # 검정
def s14(o): Image.new('RGB', (W, H)).save('black.png'); still(o, 'black.png', 1.3, 0, 0)
@scene(15)  # 문구
def s15(o): text_png('card_tag.png', ['마중불이 타는 동안만,', '나는 이 집에 머물 수 있다.'], size=56, bg=(0, 0, 0)); still(o, 'card_tag.png', 3.8, 0.7, 0.6)
@scene(16)  # 제목
def s16(o): title_png('card_title.png'); still(o, 'card_title.png', 6.5, 0.9, 1.4)

if __name__ == '__main__':
    todo = [int(a) for a in sys.argv[1:]] or sorted(SCENES)
    for n in todo:
        SCENES[n](f's{n:02d}.mp4'); print('scene', n, 'ok', flush=True)

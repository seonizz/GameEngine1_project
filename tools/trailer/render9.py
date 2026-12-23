#!/usr/bin/env python3
"""마중불 트레일러 10판 = 9판의 인물 카드 세 장을 트레일러 전용 일러스트(ill/*.png)로 바꾼 것. python3 render9.py [장면...] / still / times"""
import sys, os, subprocess
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render8 as B8
from render8 import *
from render8 import SC, scene, SONG, frame_of, post, GOLD, ORDER

OUT = '/tmp/tr2/out9'; os.makedirs(OUT, exist_ok=True)
ILL = '/tmp/tr2/ill'
_ill = {}

def illust(who, body=1010):
    """일러스트를 읽어 인물 키가 body 픽셀이 되게 줄이고, 가장자리를 검정으로 흐린다. (그림, 머리 위 y, 발 y, 몸 가운데 x)"""
    if who not in _ill:
        im = cv2.imread(f'{ILL}/{who}.png'); h, w = im.shape[:2]
        g = cv2.GaussianBlur(im.max(axis=2), (0, 0), 3)
        fig = g[:, 300:900] > 17
        rows = np.where(fig.sum(axis=1) > 40)[0]; top, bot = int(rows[0]), int(rows[-1])
        bright = np.where((im[:, 330:880].max(axis=2) > 46).sum(axis=1) > 12)[0]; bot = int(bright[-1])
        cols = np.where((im[top:bot, 250:960].max(axis=2) > 46).sum(axis=0) > 20)[0] + 250
        cx = int((cols[0] + cols[-1]) / 2)
        x = np.arange(w, dtype=np.float32); e = 80.0
        mx = np.clip((x - (cols[0] - 100)) / e, 0, 1) * np.clip(((cols[-1] + 100) - x) / e, 0, 1); mx = mx * mx * (3 - 2 * mx)
        m = np.tile(mx[None], (h, 1)); m[:50] *= np.linspace(0, 1, 50, dtype=np.float32)[:, None]; m[-60:] *= np.linspace(1, 0, 60, dtype=np.float32)[:, None]
        im = (im.astype(np.float32) * m[:, :, None]).astype(np.uint8)
        print(who, 'top', top, 'bot', bot, 'cx', cx, file=sys.stderr)
        k = body / (bot - top)
        im = cv2.resize(im, (int(w * k), int(h * k)), interpolation=cv2.INTER_AREA)
        _ill[who] = (im, int(top * k), int(bot * k), int(cx * k))
    return _ill[who]

def place(cv, who, cx, foot, z=1.0, a=1.0, dx=0):
    im, top, bot, icx = illust(who)
    h, w = im.shape[:2]
    M = np.float32([[z, 0, cx + dx - icx * z], [0, z, foot - bot * z + (z - 1) * (bot - top) * 0.45]])
    layer = cv2.warpAffine(im, M, (W, H), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    if a < 1: layer = cv2.convertScaleAbs(layer, alpha=max(a, 0.0))
    np.maximum(cv, layer, out=cv)

def illcard(t, n, dur, who, name, desc, haze, flickin=False):
    cv = new(); cx, foot = 640, 1046
    g = np.zeros((H // 8, W // 8, 3), np.uint8)
    cv2.circle(g, (cx // 8, 600 // 8), 60, haze, -1)
    cv[:] = cv2.resize(cv2.GaussianBlur(g, (0, 0), 26), (W, H), interpolation=cv2.INTER_CUBIC)
    z = 1.0 + 0.045 * (t / dur)
    if flickin:
        a = flick(t, 0.1) * (0.55 + 0.45 * smooth((t - 0.1) / 0.5))
        dx = int((rnd(n // 2, 1) - 0.5) * 14) if n % 11 < 2 else 0
    else:
        a = fade(t, 0.04, 0.3); dx = 0
    place(cv, who, cx, foot, z, a, dx)
    tx(cv, name, 104, 1110, 380, fade(t, 0.3, 0.3), font=SONG, ghost=0, color=RED if flickin else BONE)
    cv2.line(cv, (1114, 552), (1114 + int(420 * ease((t - 0.35) / 0.5)), 552), col(RED if flickin else GOLD, 0.6), 1)
    tx(cv, desc, 42, 1112, 578, fade(t, 0.55, 0.3), font=SONG, ghost=0, color=DIM)
    if flickin and t < 0.12: FX['hit'] = 0.4
    return cv

@scene(17, 1.3, True)
def s17(t, n): return illcard(t, n, 1.3, 'child', '아이', '마중불을 켠 아이', (10, 8, 6))
@scene(18, 1.6, True)
def s18(t, n): return illcard(t, n, 1.6, 'player', '나', '아이는 나를 보지 못한다', (10, 8, 7))
@scene(19, 1.4, True)
def s19(t, n): return illcard(t, n, 1.4, 'watcher', '그것', '창밖에 서 있는 것', (4, 2, 14), flickin=True)

def render(n):
    fn, dur, _ = SC[n]; N = int(round(dur * FPS)); tmp = f'{OUT}/s{n:02d}.tmp.mp4'
    p = subprocess.Popen(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
                          '-c:v', 'libx264', '-crf', '20', '-preset', 'fast', '-pix_fmt', 'yuv420p', '-r', str(FPS), '-an', tmp], stdin=subprocess.PIPE)
    for i in range(N): p.stdin.write(frame_of(n, i / FPS, i).tobytes())
    p.stdin.close()
    if p.wait() != 0: raise SystemExit(f'scene {n} failed')
    os.replace(tmp, f'{OUT}/s{n:02d}.mp4'); print('scene', n, 'ok', N, 'frames', flush=True)

if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'still':
        n, t = int(sys.argv[2]), float(sys.argv[3]); cv2.imwrite(sys.argv[4], frame_of(n, t, int(round(t * FPS))), [cv2.IMWRITE_JPEG_QUALITY, 92])
    else:
        for n in ([int(a) for a in sys.argv[1:]] or [17, 18, 19]): render(n)

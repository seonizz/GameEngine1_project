#!/usr/bin/env python3
"""마중불 트레일러 14판 = 13판에서 「~전에」 두 줄은 쉼표로. python3 render12.py [장면...] / still <장면> <초> <파일>"""
import sys, os, subprocess
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render11 as B11
from render11 import *
from render11 import SC, scene, SONG, frame_of, illcard2, card
from render10 import kb, shade

OUT = '/tmp/tr2/out13'; os.makedirs(OUT, exist_ok=True)

@scene(18, 2.8, True)
def s18(t, n): return illcard2(t, n, 2.8, 'player', '나', '아이는 나를 보지 못한다.', (10, 8, 7))

@scene(5, 2.2, True)
def s5(t, n): return card(t, ['소리는 닿는다.', '들리는 곳까지만.'], 60, 0.15)

@scene(22, 2.8)
def s22(t, n):
    cv = kb('B', (0, 0, 2100, 1181), (230, 130, 1870, 1051), t / 2.8, t=t)
    shade(cv, 0, W, 760, H, 0.6)
    tx(cv, '그것이 아이를 부른다.', 62, 1250, 905, fade(t, 0.55, 0.35), 'c', font=SONG, ghost=0, color=BONE)
    for hb in (0.9, 1.95):
        if hb <= t < hb + 0.12: FX['bright'] = 0.74
    return cv

@scene(23, 2.6)
def s23(t, n):
    cv = kb('D', (0, 30, 2040, 1147.5), (60, 33.75, 2040, 1147.5), t / 2.6, t=t)
    tx(cv, '아이가 창에 닿기 전에,', 62, 150, 470, fade(t, 0.45, 0.35), font=SONG, ghost=0, color=BONE)
    return cv

@scene(15, 2.8, True)
def s15(t, n): return card(t, ['마중불이 꺼지기 전에,'], 64, 0.3)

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
        for n in ([int(a) for a in sys.argv[1:]] or [5, 15, 18, 22, 23]): render(n)

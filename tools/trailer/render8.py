#!/usr/bin/env python3
"""마중불 트레일러 9판 = 8판 + 인물 카드 세 장(게임에 든 도트 그림을 크게). python3 render8.py [장면...] / still / times"""
import sys, os, subprocess
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render7 as B
from render7 import *
from render7 import SC, scene, SONG, frame_of, post

OUT = '/tmp/tr2/out8'; os.makedirs(OUT, exist_ok=True)
GOLD = (122, 176, 204)
_spr = {}
def actor(name, k=15, dark=1.0):
    if (name, dark) not in _spr:
        im = cv2.imread(f'{MJ}/Assets/Art/Actors/{name}.png', cv2.IMREAD_UNCHANGED)
        im = cv2.resize(im, (im.shape[1] * k, im.shape[0] * k), interpolation=cv2.INTER_NEAREST)
        _spr[(name, dark)] = (im[:, :, :3].astype(np.float32) * dark, im[:, :, 3:4].astype(np.float32) / 255)
    return _spr[(name, dark)]

def charcard(t, n, who, name, desc, glow, walk=True, flickin=False, pose='down', dark=1.0):
    """검은 화면에 인물 하나(도트 그림 13배)와 이름. 발밑에 옅은 빛."""
    cv = new(); cx, foot = 700, 930
    g = np.zeros((H // 8, W // 8, 3), np.uint8)
    cv2.circle(g, (cx // 8, (foot - 330) // 8), 46, glow, -1)
    cv[:] = cv2.resize(cv2.GaussianBlur(g, (0, 0), 22), (W, H), interpolation=cv2.INTER_CUBIC)
    fr = (f'{who}_{pose}', f'{who}_{pose}_w1', f'{who}_{pose}', f'{who}_{pose}_w2')[int(t * 3.2) % 4] if walk else f'{who}_{pose}'
    sp = actor(fr, 15, dark); h, w = sp[0].shape[:2]
    a = (flick(t, 0.1) if flickin else fade(t, 0.05, 0.25))
    jx = int((rnd(n // 2, 1) - 0.5) * 6) if flickin and n % 11 < 2 else 0
    blit(cv, sp, cx - w // 2 + jx, foot - h, a)
    tx(cv, name, 104, 1110, 380, fade(t, 0.3, 0.3), font=SONG, ghost=0, color=RED if flickin else BONE)
    cv2.line(cv, (1114, 552), (1114 + int(420 * ease((t - 0.35) / 0.5)), 552), col(GOLD, 0.6), 1)
    tx(cv, desc, 42, 1112, 578, fade(t, 0.55, 0.3), font=SONG, ghost=0, color=DIM)
    if flickin and t < 0.12: FX['hit'] = 0.4
    return cv

@scene(17, 1.3, True)
def s17(t, n): return charcard(t, n, 'child', '아이', '마중불을 켠 아이', (46, 110, 190))
@scene(18, 1.6, True)
def s18(t, n): return charcard(t, n, 'player', '나', '아이는 나를 보지 못한다', (120, 100, 84))
@scene(19, 1.4, True)
def s19(t, n): return charcard(t, n, 'watcher', '그것', '창밖에 서 있는 것', (26, 14, 200), walk=False, flickin=True, pose='up', dark=0.42)

ORDER = [1, 2, 17, 18, 4, 5, 6, 7, 8, 9, 19, 10, 11, 12, 13, 14, 15, 16]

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
        n, t = int(sys.argv[2]), float(sys.argv[3]); cv2.imwrite(sys.argv[4], frame_of(n, t, int(round(t * FPS))), [cv2.IMWRITE_JPEG_QUALITY, 90])
    elif len(sys.argv) > 1 and sys.argv[1] == 'times':
        acc = 0.0
        for n in ORDER: print(n, round(acc, 3), SC[n][1]); acc += SC[n][1]
        print('total', acc)
    else:
        for n in ([int(a) for a in sys.argv[1:]] or ORDER): render(n)

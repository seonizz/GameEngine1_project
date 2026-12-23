#!/usr/bin/env python3
"""마중불 트레일러 12판 = 11판에서 인물 카드를 길게(설명 글 20% 크게), 「소리는 닿는다」 카드에 한 줄 추가, 놀람 앞의 정적을 1.1초 줄임.
python3 render11.py [장면...] / still <장면> <초> <파일> / times"""
import sys, os, subprocess, math
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render10 as B10
from render10 import *
from render10 import SC, scene, SONG, post, GOLD, frame_of, ORDER, GAME
from render9 import place
from render7 import FLASH0, FLASH1, card

OUT = '/tmp/tr2/out11'; os.makedirs(OUT, exist_ok=True)

def illcard2(t, n, dur, who, name, desc, haze, flickin=False):
    cv = new(); cx, foot = 640, 1046
    g = np.zeros((H // 8, W // 8, 3), np.uint8)
    cv2.circle(g, (cx // 8, 600 // 8), 60, haze, -1)
    cv[:] = cv2.resize(cv2.GaussianBlur(g, (0, 0), 26), (W, H), interpolation=cv2.INTER_CUBIC)
    z = 1.0 + 0.05 * (t / dur)
    if flickin:
        a = flick(t, 0.1) * (0.55 + 0.45 * smooth((t - 0.1) / 0.5))
        dx = int((rnd(n // 2, 1) - 0.5) * 14) if (n % 11 < 2 and t < 1.2) else 0
    else:
        a = fade(t, 0.04, 0.3); dx = 0
    place(cv, who, cx, foot, z, a, dx)
    tx(cv, name, 104, 1110, 372, fade(t, 0.3, 0.3), font=SONG, ghost=0, color=RED if flickin else BONE)
    cv2.line(cv, (1114, 544), (1114 + int(540 * ease((t - 0.35) / 0.5)), 544), col(RED if flickin else GOLD, 0.6), 1)
    tx(cv, desc, 50, 1112, 572, fade(t, 0.55, 0.3), font=SONG, ghost=0, color=col(BONE, 0.8))
    if flickin and t < 0.12: FX['hit'] = 0.4
    return cv

@scene(17, 2.2, True)
def s17(t, n): return illcard2(t, n, 2.2, 'child', '아이', '마중불을 켠 아이', (10, 8, 6))
@scene(18, 2.8, True)
def s18(t, n): return illcard2(t, n, 2.8, 'player', '나', '아이는 나를 보지 못한다', (10, 8, 7))
@scene(19, 2.2, True)
def s19(t, n): return illcard2(t, n, 2.2, 'watcher', '그것', '창밖에 서 있는 것', (4, 2, 14), flickin=True)

@scene(5, 2.2, True)   # 규칙 한 줄 더: 소리는 아이에게 들리는 거리까지만 닿는다(그래서 물건을 이어 울려야 한다)
def s5(t, n): return card(t, ['소리는 닿는다', '들리는 곳까지만'], 60, 0.15)

PRE2 = 1.35
@scene(14, 2.5)    # 짧은 정적 → 화면 가득 → 암전
def s14(t, n):
    ct = t + FLASH0 - PRE2; f = clip('stand', ct)
    if ct < FLASH0:
        FX['bright'] = 0.85 * fade(t, 0, 0.35)
        return view(f, push((691, 401, 280, 157.5), (711, 412, 240, 135), t / PRE2), (W, H), 1.9)
    if ct < FLASH1:
        big = cv2.resize(f, (W, H), interpolation=cv2.INTER_NEAREST)
        dx, dy = int(16 * math.sin(t * 97)), int(10 * math.cos(t * 131)); s = 9
        b, g_, r = cv2.split(big); FX['hit'] = 0.35
        return np.roll(cv2.merge([np.roll(b, s + dx, 1), np.roll(g_, dx, 1), np.roll(r, -s + dx, 1)]), dy, 0)
    return new()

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
    elif len(sys.argv) > 1 and sys.argv[1] == 'times':
        acc = 0.0
        for n in ORDER: print(n, round(acc, 3), SC[n][1]); acc += SC[n][1]
        print('total', round(acc, 3))
    else:
        for n in ([int(a) for a in sys.argv[1:]] or [5, 14, 17, 18, 19]): render(n)

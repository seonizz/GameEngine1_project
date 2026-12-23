#!/usr/bin/env python3
"""마중불 트레일러 11판 = 10판 + 스토리 컷 네 장(cg/A~D.png) + 목적 문구 두 줄 + 창 장면의 붉은 사각형 제거 + 게임 화면의 흰색을 상아색으로.
python3 render10.py [장면...] / still <장면> <초> <파일> / times"""
import sys, os, subprocess, math
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render9 as B9
from render9 import *
from render9 import SC, scene, SONG, post, GOLD

OUT = '/tmp/tr2/out10'; os.makedirs(OUT, exist_ok=True)
CGDIR = '/tmp/tr2/cg'
_cg = {}
def cg(n):
    if n not in _cg: _cg[n] = cv2.imread(f'{CGDIR}/{n}.png')
    return _cg[n]

def kb(n, a, b, k, fin=0.25, t=1.0):
    """스토리 컷을 a 자르기에서 b 자르기로 천천히 움직이며 화면 가득 그린다."""
    x, y, w, h = lerp4(a, b, smooth(k))
    M = np.float32([[W / w, 0, -x * W / w], [0, H / h, -y * H / h]])
    out = cv2.warpAffine(cg(n), M, (W, H), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    f = clamp(t / fin) if fin else 1.0
    return cv2.convertScaleAbs(out, alpha=f) if f < 1 else out

def shade(cv, x0, x1, y0, y1, k=0.55, horiz=False):
    """글 밑을 어둡게(한쪽으로 풀리는 그라데이션)."""
    sub = cv[y0:y1, x0:x1].astype(np.float32)
    g = np.linspace(1.0, 1.0 - k, (x1 - x0) if horiz else (y1 - y0), dtype=np.float32)
    sub *= g[None, :, None] if horiz else g[:, None, None]
    cv[y0:y1, x0:x1] = sub.astype(np.uint8)

@scene(20, 2.4)    # 마중불을 피우는 아이
def s20(t, n):
    cv = kb('A', (0, 0, 2100, 1181), (400, 250, 1600, 900), t / 2.4, t=t)
    FX['bright'] = 0.95 + 0.05 * rnd(n // 2, 3)
    return cv

@scene(21, 2.4)    # 아이에게 손을 뻗는 나(아이는 모른다)
def s21(t, n):
    return kb('C', (380, 330, 1400, 787.5), (60, 34, 1980, 1113.75), t / 2.4, t=t)

@scene(22, 2.8)    # 창밖의 그것 + 「그것이 아이를 부른다」
def s22(t, n):
    cv = kb('B', (0, 0, 2100, 1181), (230, 130, 1870, 1051), t / 2.8, t=t)
    shade(cv, 0, W, 760, H, 0.6)
    tx(cv, '그것이 아이를 부른다', 62, 1250, 905, fade(t, 0.55, 0.35), 'c', font=SONG, ghost=0, color=BONE)
    for hb in (0.9, 1.95):
        if hb <= t < hb + 0.12: FX['bright'] = 0.74
    return cv

@scene(23, 2.6)    # 유리 한 장을 사이에 둔 두 손 + 「아이가 창에 닿기 전에」
def s23(t, n):
    cv = kb('D', (0, 30, 2040, 1147.5), (60, 33.75, 2040, 1147.5), t / 2.6, t=t)
    tx(cv, '아이가 창에 닿기 전에', 62, 150, 470, fade(t, 0.45, 0.35), font=SONG, ghost=0, color=BONE)
    return cv

# 게임이 창 끌림 때 띄우는 붉은 사각 테두리(화면 가장자리 10%)는 안쪽만 잘라 내어 빼고, 대신 가장자리에서 번지는 붉은 빛을 심장 소리에 맞춰 넣는다
INNER = (178, 100, 924, 520)
_g = np.zeros((H // 8, W // 8), np.float32); _yy, _xx = np.mgrid[0:H // 8, 0:W // 8]
_d = np.sqrt(((_xx - W / 16) / (W / 16)) ** 2 + ((_yy - H / 16) / (H / 16)) ** 2)
_m = cv2.resize(np.clip((_d - 0.55) / 0.75, 0, 1) ** 1.6, (W, H), interpolation=cv2.INTER_CUBIC)
REDVIG = (_m[:, :, None] * np.float32([14, 6, 150])).astype(np.uint8)
def redglow(cv, k):
    if k > 0: cv[:] = cv2.add(cv, cv2.convertScaleAbs(REDVIG, alpha=min(k, 1.0)))

@scene(11, 5.0)    # 창으로 걸어가는 아이. 작은 창과 붉은 사각 테두리 없이, 화면 전체가 창 쪽으로 천천히 다가간다
def s11(t, n):
    f = clip('pull', 2.5 + 1.25 * t)
    cv = view(f, push(INNER, (350, 200, 746, 420), t / 5.0), (W, H), 1.5)
    k = 0.22
    for hb in HB:
        if t >= hb: k = max(k, 0.22 + 0.42 * math.exp(-(t - hb) / 0.28))
        if hb <= t < hb + 0.12: FX['bright'] = 0.78
    redglow(cv, k * fade(t, 0, 0.5))
    return cv

for _i, _m3 in enumerate(MONT):
    if _m3[1] == 'pull' and _m3[3] == FULL: MONT[_i] = (_m3[0], 'pull', _m3[2], INNER, _m3[4])

# 게임 화면에만: 밝은 흰색(느낌표 말풍선, 소리 고리)을 상아색으로 낮춘다
def _curve(knee, top):
    x = np.arange(256) / 255.0
    return np.where(x <= knee, x, knee + (x - knee) * (top - knee) / (1 - knee))
IVORY = (np.stack([_curve(0.50, 0.76), _curve(0.55, 0.90), _curve(0.55, 0.95)], 1) * 255).round().astype(np.uint8).reshape(256, 1, 3)   # B, G, R
GAME = {1, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14}
ORDER = [1, 2, 20, 17, 18, 21, 4, 5, 6, 7, 8, 9, 19, 22, 10, 11, 12, 13, 14, 23, 15, 16]

def frame_of(n, t, i):
    FX['hit'] = 0.0; FX['bright'] = 1.0
    cv = np.ascontiguousarray(SC[n][0](t, i))
    if n in GAME: cv = cv2.LUT(cv, IVORY)
    post(cv, i + n * 1000, SC[n][2])
    return cv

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
        for n in ([int(a) for a in sys.argv[1:]] or sorted(GAME | {20, 21, 22, 23})): render(n)

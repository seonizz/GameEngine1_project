#!/usr/bin/env python3
"""마중불 트레일러 4판. render.py(2판)의 도우미를 그대로 쓰고, 컷·글자·화면 질감을 다시 짰다.
- 장면 사이는 페이드 없이 바로 자른다. 글자는 깜빡이며 뜬다. 긴장 구간에는 2~3프레임짜리 끼움 화면이 들어간다.
- 화면 전체에 주사선·색 번짐·가장자리 어둠·필름 입자를 얹는다. 충격 순간에는 가로 띠가 어긋난다.
python3 render3.py [장면 번호들] / still <장면> <초> <out.jpg> / times"""
import sys, os, math, subprocess
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import render as R
from render import (clip, view, put, panel, border, ambient, fade, ease, smooth, lerp, lerp4, clamp, new, col, lut,
                    W, H, FPS, BONE, EMBER, DIM, FULL, GRAIN, FONT, MJ, Clip)

JP = '/tmp/f3/shipporiminchob1_ShipporiMinchoB1-Regular.ttf'
OUT = '/tmp/tr2/out5'; os.makedirs(OUT, exist_ok=True)
GOLD = (122, 176, 204)
CAP = '/tmp/f4/ofl_songmyung_SongMyung-Regular.ttf'                    # 자막: 송명(Song Myung, OFL) + 닳은 효과. 일본 공포물의 낡은 명조 자막 느낌
RED = (26, 16, 210)                                                    # 테두리·강조: 주황 기 없는 빨강
EMBER = RED; R.EMBER = RED
FX = {'hit': 0.0, 'bright': 1.0}

def rnd(n, k=0): return ((n * 7919 + k * 104729 + 13) % 1009) / 1009.0

_st = {}
def still(name, t):
    if (name, t) not in _st: _st[(name, t)] = Clip(name).at(t).copy()
    return _st[(name, t)]

_sp = {}
def spr(txt, size, color=BONE, font=FONT, track=0):
    key = (txt, size, color, font, track)
    if key not in _sp:
        f = ImageFont.truetype(font, size)
        w = int(sum(f.getlength(ch) + track for ch in txt) + 8); h = int(size * 1.5)
        im = Image.new('RGBA', (max(1, w), h), (0, 0, 0, 0)); d = ImageDraw.Draw(im); x = 2
        for ch in txt:
            d.text((x, int(size * 0.12)), ch, font=f, fill=(color[2], color[1], color[0], 255)); x += f.getlength(ch) + track
        a = np.array(im); al = a[:, :, 3].astype(np.float32) / 255
        if font == CAP:
            rs = np.random.default_rng(abs(hash(txt)) % 100000)
            nz = cv2.resize(rs.random((al.shape[0] // 3 + 1, al.shape[1] // 3 + 1)).astype(np.float32), (al.shape[1], al.shape[0]), interpolation=cv2.INTER_LINEAR)
            al = cv2.GaussianBlur(al * (0.5 + 0.5 * np.clip((nz - 0.30) / 0.25, 0, 1)), (0, 0), 0.7)
        _sp[key] = (a[:, :, [2, 1, 0]].astype(np.float32), al[:, :, None])
    return _sp[key]

def blit(cv, sp, x, y, a=1.0):
    if a <= 0: return
    rgb, al = sp; h, w = rgb.shape[:2]; x, y = int(round(x)), int(round(y))
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0: return
    m = al[y0 - y:y1 - y, x0 - x:x1 - x] * a
    roi = cv[y0:y1, x0:x1].astype(np.float32)
    cv[y0:y1, x0:x1] = (roi * (1 - m) + rgb[y0 - y:y1 - y, x0 - x:x1 - x] * m).astype(np.uint8)

def tx(cv, txt, size, x, y, a=1.0, anchor='l', color=BONE, font=CAP, track=0, ghost=0.22, n=0, jit=0):
    """글자. 뒤에 붉은 잔상을 조금 어긋나게 깔고, jit>0이면 몇 프레임마다 1~2픽셀 떤다."""
    if a <= 0 or not txt: return
    sp = spr(txt, size, color, font, track); w = sp[0].shape[1]
    x = x - (w / 2 if anchor == 'c' else w if anchor == 'r' else 0)
    if jit: x += int((rnd(n // 2, 1) - 0.5) * 2 * jit); y += int((rnd(n // 2, 2) - 0.5) * 2 * jit)
    if ghost: blit(cv, spr(txt, size, EMBER, font, track), x + 3 + int(rnd(n // 3, 3) * 3), y + 1, a * ghost)
    blit(cv, sp, x, y, a)

def flick(t, t0, t1=None):
    """t0에 깜빡이며 켜지고, t1에 바로 꺼진다."""
    if t < t0 or (t1 is not None and t >= t1): return 0.0
    k = int((t - t0) * FPS + 1e-6)
    return (1, 0, 0.7, 0, 1, 0.45, 1)[k] if k < 7 else 1.0

def typed(txt, t, t0, cps=20): return txt[:max(0, int((t - t0) * cps))]

def glitch(cv, n, k=1.0, rect=None):
    x0, y0, x1, y1 = rect if rect else (0, 0, W, H)
    rs = np.random.default_rng(n * 31 + 5)
    for _ in range(int(3 + 6 * k)):
        y = int(rs.integers(y0, max(y0 + 1, y1 - 8))); h = int(rs.integers(4, max(5, int(70 * k)))); dx = int(rs.integers(-70, 70) * k)
        yb = min(y1, y + h); cv[y:yb, x0:x1] = np.roll(cv[y:yb, x0:x1], dx, 1)
    if rect is None:
        b, g, r = cv2.split(cv); s = int(7 * k) + 1
        cv[:] = cv2.merge([np.roll(b, s, 1), g, np.roll(r, -s, 1)])

def gpanel(cv, f, crop, dst, style, t, t0, n, g=None, a=1.0):
    """창이 가로 띠가 어긋난 채 깜빡이며 들어온다. 빨간 테두리는 불빛처럼 일렁인다."""
    if t < t0: return
    lt = t - t0; x, y, w, h = [int(round(v)) for v in dst]
    if lt < 0.17:
        if int(lt * FPS) == 1: return
        panel(cv, f, crop, dst, style, a * 0.85, g)
        glitch(cv, n, 0.7, (max(0, x - 20), max(0, y - 20), min(W, x + w + 20), min(H, y + h + 20)))
    else:
        panel(cv, f, crop, dst, style, a * ((0.82 + 0.18 * rnd(n, 7)) if style == 'ember' else 1.0), g)

yy, xx = np.mgrid[0:H, 0:W]
_v = 1 - 0.42 * np.clip((((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2) / 2, 0, 1) ** 1.3
_s = np.where(yy % 3 == 2, 0.92, 1.0)
MASK = cv2.merge([np.clip(_v * _s * 255, 0, 255).astype(np.uint8)] * 3)
def post(cv, n, clean=False):
    if FX['hit'] > 0: glitch(cv, n, FX['hit'])
    if not clean:
        b, g, r = cv2.split(cv); cv[:] = cv2.merge([np.roll(b, 1, 1), g, np.roll(r, -1, 1)])
        cv[:] = cv2.multiply(cv, MASK, scale=1 / 255)
    if FX['bright'] != 1.0: cv[:] = cv2.convertScaleAbs(cv, alpha=FX['bright'])
    cv[:] = cv2.addWeighted(cv, 1.0, GRAIN[n % len(GRAIN)], 0.14, -0.14 * 128)

def flash(kind, n):
    """2~3프레임짜리 끼움 화면."""
    if kind == 'face':   f = view(still('lightsout', 6.5), (700, 6, 380, 214), (W, H)); f = cv2.convertScaleAbs(f, alpha=1.6, beta=-18)
    elif kind == 'hand': f = view(still('lightsout', 6.5), (600, 40, 300, 169), (W, H)); f = cv2.convertScaleAbs(f, alpha=1.5, beta=-14)
    else:                f = view(still('wr', 2.0), (817, 468, 220, 124), (W, H), 2.3)
    glitch(f, n, 0.9); return f

# 로고와 같은 처리(Shippori Mincho, 붉은 번짐, 가는 금선, 작은 한글)로 "お盆"을 그린다
def logo_like(big, small, size):
    S = 2; f = ImageFont.truetype(JP, size * S); kr = ImageFont.truetype(FONT, int(size * 0.17) * S)
    d0 = ImageDraw.Draw(Image.new('L', (8, 8))); gap = int(size * 0.05) * S
    tw = int(sum(d0.textlength(ch, font=f) + gap for ch in big)); Wd, Hd = tw + 80 * S, int(size * 1.62) * S
    mask = Image.new('L', (Wd, Hd), 0); d = ImageDraw.Draw(mask); x = 30 * S
    for ch in big: d.text((x, 4 * S), ch, font=f, fill=255); x += int(d.textlength(ch, font=f)) + gap
    right = x
    img = Image.new('RGBA', (Wd, Hd), (0, 0, 0, 0))
    img.paste(Image.new('RGBA', img.size, (110, 14, 12, 255)), (0, 0), mask.filter(ImageFilter.GaussianBlur(14 * S)).point(lambda v: int(v * 0.8)))
    img.paste(Image.new('RGBA', img.size, (6, 4, 6, 255)), (0, 0), mask.filter(ImageFilter.GaussianBlur(2 * S)).point(lambda v: min(255, int(v * 1.4))))
    img.paste(Image.new('RGBA', img.size, (236, 230, 214, 255)), (0, 0), mask)
    d2 = ImageDraw.Draw(img); sw = d2.textlength(small, font=kr); ty = int(size * 1.27) * S
    d2.line([(34 * S, ty + int(size * 0.1) * S), (right - sw - 20 * S, ty + int(size * 0.1) * S)], fill=(204, 176, 122, 150), width=S)
    d2.text((right - sw - 4 * S, ty), small, font=kr, fill=(204, 176, 122, 255))
    a = np.array(img.resize((Wd // S, Hd // S), Image.LANCZOS))
    return (a[:, :, [2, 1, 0]].astype(np.float32), a[:, :, 3:4].astype(np.float32) / 255)

SC = {}
def scene(n, dur):
    def deco(fn): SC[n] = (fn, dur); return fn
    return deco

@scene(1, 5.4)    # 차가운 시작: 어둠 속에서 아이가 마중불을 켠다 (화면 가득)
def s1(t, n):
    f = clip('fire', 0.9 + 1.3 * t)
    cv = view(f, lerp4((187, 205, 907, 510), (262, 247, 757, 426), smooth(t / 5.4)), (W, H))
    lit = 1.92
    FX['bright'] = fade(t, 0.1, 0.9) * (0.92 + (0.45 * (1 - clamp((t - lit) / 0.35)) if t >= lit else 0))
    tx(cv, '8월 13일', 34, 122, 950, flick(t, 0.5, 3.3), color=DIM, n=n, ghost=0)
    tx(cv, '아이가 마중불을 켰다', 60, 120, 862, flick(t, 2.15, 3.3), n=n)
    if t >= 3.3:
        f2 = clip('follow', 2.2 + 1.25 * (t - 3.3))
        gpanel(cv, f2, (500, 300, 280, 210), (1250, 250, 560, 420), 'ember', t, 3.3, n)
        tx(cv, '그 불을 따라 내가 왔다', 54, 1530, 700, flick(t, 3.65), 'c', n=n)
    if 3.3 <= t < 3.4: FX['hit'] = 0.35
    return cv

_ob = None
@scene(2, 3.8)    # お盆: 글자 뒤에 창밖의 그것이 비친다 → 3프레임 끼움
def s2(t, n):
    global _ob
    if _ob is None: _ob = logo_like('お盆', '오 봉', 250)
    if 2.75 <= t < 2.85: FX['hit'] = 0.6; return flash('face', n)
    after = t >= 2.85
    bga = (0.30 if after else 0.04 + 0.09 * smooth(t / 2.75)) * (0.8 + 0.2 * rnd(n, 4))
    cv = cv2.convertScaleAbs(view(still('lightsout', 6.5), (500, 0, 680, 382), (W, H)), alpha=bga)
    k = flick(t, 0.2) * (0.55 if after else 1.0)
    rgb, al = _ob; h, w = rgb.shape[:2]
    jx, jy = (int((rnd(n // 2, 1) - 0.5) * 4), int((rnd(n // 2, 2) - 0.5) * 3)) if (n % 9 < 2 or after) else (0, 0)
    blit(cv, _ob, W // 2 - w // 2 + jx, 250 + jy, k)
    sub = '죽은 자가 돌아오는 밤'
    if after: tx(cv, '돌아온 것은 둘이다', 62, W / 2, 690, 1.0, 'c', n=n, color=EMBER, ghost=0, jit=2)
    else: tx(cv, typed(sub, t, 1.0, 14), 56, W / 2 - spr(sub, 56, BONE, CAP)[0].shape[1] / 2, 694, 1.0, n=n)
    if t < 0.2: return new()
    if 0.2 <= t < 0.3: FX['hit'] = 0.3
    return cv

@scene(3, 5.2)    # 규칙: 선풍기를 울리면 아이가 알아챈다
def s3(t, n):
    cv = new(); f = clip('fan', t + 1.0)
    ambient(cv, f, 0.16)
    panel(cv, f, lerp4((240, 105, 560, 420), (272, 129, 496, 372), smooth(t / 5.2)), (120, 165, 1000, 750), 'bracket')
    dim = 0.4 if t > 3.1 else 1
    tx(cv, '산 자는 죽은 자를', 58, 1232, 200, flick(t, 0.3) * dim, n=n); tx(cv, '보지 못한다', 58, 1232, 280, flick(t, 0.5) * dim, n=n)
    tx(cv, '덜덜덜덜', 42, 124 + 3 * math.sin(t * 60), 936, flick(t, 1.1, 2.7), color=EMBER, ghost=0)
    cx, cy = (322, lerp(201, 335, clamp((t - 1.5) / 0.8))) if t < 2.3 else (min(533, 318 + 122 * (t - 2.3)), 335)
    if t < 3.2: gpanel(cv, f, (cx - 100, cy - 75, 200, 150), (1232, 560, 520, 390), 'ember', t, 1.3, n)
    tx(cv, '닿는 것은', 58, 1232, 600, flick(t, 3.4), n=n); tx(cv, '소리뿐이다', 58, 1232, 680, flick(t, 3.6), n=n)
    return cv

TV_LEAD, TV_PRESS = 1.9, 2.9
@scene(4, 5.8)    # 두 화면: 벽시계 / 텔레비전
def s4(t, n):
    cv = new(); f1 = clip('clock', t + 1.0); ambient(cv, f1, 0.15)
    gpanel(cv, f1, (330, 150, 512, 400), (110, 190, 820, 640), 'bracket', t, 0.0, n)
    tx(cv, '댕', 42, 114, 856, flick(t, 0.8, 2.6), color=EMBER, ghost=0)
    if t > 2.0:
        f2 = clip('tv', (t - 2.0) + TV_LEAD)
        gpanel(cv, f2, (470, 130, 512, 400), (990, 190, 820, 640), 'double', t, 2.0, n)
        tp = 2.0 + TV_PRESS - TV_LEAD
        tx(cv, '치지직', 42, 994 + 2 * math.sin(t * 70), 856, flick(t, tp, tp + 1.9), color=EMBER, ghost=0)
    tx(cv, '소리로 아이를 불러라', 58, W / 2, 930, flick(t, 3.9), 'c', n=n)
    return cv

@scene(5, 4.4)    # 창밖에 누가 서 있다
def s5(t, n):
    cv = new(); f = clip('glimpse', t + 0.9); ambient(cv, f, 0.15)
    mx, my, s = 90, 215, 0.9
    panel(cv, f, FULL, (mx, my, 1152, 648), 'bracket')
    if t >= 1.0:
        k = flick(t, 1.0) * (0.8 + 0.2 * rnd(n, 5))
        wx, wy, ww, wh = 196, 438, 116, 128
        bx, by = int(mx + wx * s), int(my + wy * s); ix, iy, iw, ih = 1300, 250, 520, 574
        cv2.rectangle(cv, (bx, by), (bx + int(ww * s), by + int(wh * s)), col(EMBER, k), 2)
        cv2.line(cv, (bx + int(ww * s), by), (ix, iy), col(EMBER, 0.7 * k), 1)
        cv2.line(cv, (bx + int(ww * s), by + int(wh * s)), (ix, iy + ih), col(EMBER, 0.7 * k), 1)
        z = smooth((t - 1.0) / 3.4)
        gpanel(cv, f, lerp4((wx, wy, ww, wh), (wx + 14, wy + 15, ww - 28, wh - 30), z), (ix, iy, iw, ih), 'ember', t, 1.0, n, g=1.35)
        if t < 1.1: FX['hit'] = 0.4
    tx(cv, '창밖에 무언가 서 있다', 50, 1560, 862, flick(t, 1.7), 'c', n=n, jit=1)
    return cv

@scene(6, 4.8)    # 불이 나간다 → 창밖의 그것
def s6(t, n):
    cv = new(); f = clip('lightsout', t + 1.3)
    k = ease((t - 2.2) / 0.4); dst = lerp4((320, 150, 1280, 720), (192, 54, 1536, 864), k)
    fl = 1.0
    if 0.7 < t < 1.25: fl = (1.0, 0.25, 0.9, 0.15, 0.6, 0.1, 1.0, 0.3)[int(t * FPS) % 8]
    ambient(cv, f, 0.14 * fl)
    panel(cv, cv2.convertScaleAbs(f, alpha=fl), FULL, dst, 'ember' if t > 2.2 else 'bracket', (0.82 + 0.18 * rnd(n, 7)) if t > 2.2 else 1.0)
    if 2.2 <= t < 2.33: FX['hit'] = 0.55
    tx(cv, '그것도 아이를 부른다', 56, W / 2, 954, flick(t, 2.9), 'c', n=n, jit=1)
    return cv

HB7 = [1.6, 2.65, 3.7, 4.75]
@scene(7, 5.4)    # 아이가 창으로 걸어간다
def s7(t, n):
    if t < 2 / FPS: FX['hit'] = 0.5; return flash('watch', n)
    cv = new(); f = clip('pull', 2.5 + 1.25 * t)
    ambient(cv, f, 0.22, 1.5)
    panel(cv, f, FULL, (90, 170, 1180, 664), 'bracket', 1.0, 1.5)
    tx(cv, '아이를 창으로', 58, 1330, 150, flick(t, 0.4), n=n); tx(cv, '보내지 마라', 58, 1330, 230, flick(t, 0.6), n=n)
    z = smooth(t / 5.4)
    gpanel(cv, f, lerp4((671, 390, 320, 320), (706, 418, 250, 250), z), (1330, 360, 474, 474), 'ember', t, 1.0, n, g=1.9)
    tx(cv, '세 번 닿으면 끝이다', 42, 1330, 866, flick(t, 2.4), color=EMBER, ghost=0, n=n, jit=1)
    for hb in HB7:                                            # 심장 소리에 맞춰 화면이 한 번씩 어두워진다
        if hb <= t < hb + 0.12: FX['bright'] = 0.72
    return cv

PH_RING, PH_BANG = 0.8, 0.95
@scene(8, 5.8)    # 전화기를 울려 아이를 이끈다
def s8(t, n):
    cv = new(); ct = 2.6 + t; f = clip('phone', ct)
    ambient(cv, f, 0.22, 1.5)
    panel(cv, f, FULL, (650, 170, 1180, 664), 'bracket', 1.0, 1.55)
    tx(cv, '어둠 속에서', 58, 110, 150, flick(t, 0.4), n=n); tx(cv, '소리로 이끌어라', 58, 110, 230, flick(t, 1.4), n=n)
    tx(cv, '따르릉', 42, 654 + 3 * math.sin(t * 55), 856, flick(t, PH_RING, PH_RING + 2.2), color=EMBER, ghost=0)
    cx, cy = (317, 560) if ct < 3.4 else lerp4((317, 560), (250, 395), (ct - 3.4) / 2.1)[:2] if ct < 5.5 else lerp4((250, 395), (590, 330), smooth((ct - 5.5) / 3.0))[:2]
    gpanel(cv, f, (cx - 120, cy - 105, 240, 190), (110, 470, 470, 372), 'ember', t, PH_BANG, n, g=1.7)
    return cv

MONT = [  # 시작, 조각(또는 끼움 화면), 조각 시각, 자르기, 놓을 곳, 테두리, 감마
    (0.00, 'wr', 2.0, (560, 290, 640, 360), (110, 120, 1100, 620), 'bracket', 1.9),
    (1.00, 'red', 0.6, FULL, (700, 330, 1100, 620), 'ember', 1.5),
    (1.80, '!face', 0, None, None, None, None),
    (1.87, 'wt', 2.5, (718, 60, 300, 422), (640, 80, 640, 900), 'double', 1.9),
    (2.62, 'stand', 0.2, (711, 390, 240, 180), (980, 230, 800, 600), 'bracket', 1.9),
    (3.22, '!watch', 0, None, None, None, None),
    (3.29, 'lightsout', 6.5, (700, 0, 380, 380), (180, 170, 740, 740), 'ember', 1.0),
    (3.84, 'pull', 8.3, FULL, (320, 180, 1280, 720), 'line', 1.6),
    (4.29, 'wr', 4.0, (827, 443, 200, 150), (600, 240, 720, 540), 'ember', 2.0),
    (4.69, '!hand', 0, None, None, None, None),
    (4.76, 'stand', 1.2, (751, 420, 160, 120), (120, 150, 1040, 780), 'bracket', 2.0),
    (5.10, 'lightsout', 7.2, (790, 10, 200, 150), (760, 200, 960, 720), 'ember', 1.0),
    (5.40, 'wr', 4.6, (867, 473, 120, 90), (480, 180, 960, 720), 'double', 2.2),
    (5.65, None, 0, None, None, None, None), (6.0, None, 0, None, None, None, None)]
@scene(9, 6.0)    # 빠른 장면들(뒤로 갈수록 짧아진다)
def s9(t, n):
    cv = new()
    for i in range(len(MONT) - 1):
        st, name, ct, crop, dst, style, g = MONT[i]
        if not (st <= t < MONT[i + 1][0]) or name is None: continue
        if name[0] == '!': FX['hit'] = 0.5; return flash(name[1:], n)
        lt = t - st; f = clip(name, ct + lt)
        ambient(cv, f, 0.2, g if g != 1.0 else None)
        z = 1 + 0.07 * lt; x, y, w, h = crop
        panel(cv, f, (x + w * (1 - 1 / z) / 2, y + h * (1 - 1 / z) / 2, w / z, h / z), dst, style, 1.0, g if g != 1.0 else None)
        if lt < 2 / FPS: FX['hit'] = 0.3
    return cv

FLASH0, FLASH1 = 3.067, 3.55
@scene(10, 3.9)   # 정적 → 화면 가득 → 암전
def s10(t, n):
    cv = new(); ct = t + FLASH0 - 2.75; f = clip('stand', ct)
    if ct < FLASH0:
        k = smooth(t / 2.75)
        panel(cv, f, lerp4((671, 390, 320, 180), (711, 412, 240, 135), k), lerp4((660, 371, 600, 338), (540, 304, 840, 472), k), 'bracket', fade(t, 0, 0.5), 1.9)
    elif ct < FLASH1:
        big = cv2.resize(f, (W, H), interpolation=cv2.INTER_NEAREST)
        dx, dy = int(16 * math.sin(t * 97)), int(10 * math.cos(t * 131)); s = 9
        b, g_, r = cv2.split(big)
        cv[:] = np.roll(cv2.merge([np.roll(b, s + dx, 1), np.roll(g_, dx, 1), np.roll(r, -s + dx, 1)]), dy, 0)
        FX['hit'] = 0.35
    return cv

@scene(11, 3.6)   # 문구(게임의 첫 독백)
def s11(t, n):
    cv = new()
    tx(cv, '마중불이 꺼지기 전에', 74, W / 2, 470, flick(t, 0.5, 3.2), 'c', n=n, jit=1)
    return cv

_logo = None
@scene(12, 6.5)   # 제목: 혼자 타는 마중불 위에 로고와 이름만
def s12(t, n):
    global _logo
    if _logo is None:
        im = cv2.imread(f'{MJ}/Assets/Art/UI/title_logo.png', cv2.IMREAD_UNCHANGED)
        im = cv2.resize(im, (int(im.shape[1] * 1.6), int(im.shape[0] * 1.6)), interpolation=cv2.INTER_LANCZOS4)
        _logo = (im[:, :, :3].astype(np.float32), im[:, :, 3:4].astype(np.float32) / 255)
    f = clip('endfire', t + 0.6); z = smooth(t / 6.5)
    cv = view(f, lerp4((360, 270, 800, 450), (376, 279, 768, 432), z), (W, H))
    w = _logo[0].shape[1]; blit(cv, _logo, 1440 - w // 2, 300, flick(t, 0.9))
    tx(cv, '제작 황윤선', 30, 1440, 650, flick(t, 1.9), 'c', color=DIM, ghost=0)
    FX['bright'] = fade(t, 0, 0.7, 5.2, 1.3)
    return cv

ORDER = list(range(1, 13))

def frame_of(n, t, i):
    FX['hit'] = 0.0; FX['bright'] = 1.0
    cv = SC[n][0](t, i)
    post(cv, i + n * 1000)
    return cv

def render(n):
    fn, dur = SC[n]; N = int(round(dur * FPS)); tmp = f'{OUT}/s{n:02d}.tmp.mp4'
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

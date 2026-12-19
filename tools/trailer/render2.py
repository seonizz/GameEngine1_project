#!/usr/bin/env python3
"""마중불 트레일러 2판: 게임 화면을 '화면 속 화면'(테두리가 다른 창 여러 개)으로 배치한다.
장면마다 mp4 하나. python3 render.py [장면 번호들] / python3 render.py still <장면> <초> <out.jpg>"""
import cv2, numpy as np, subprocess, sys, os, math
from PIL import Image, ImageDraw, ImageFont

W, H, FPS = 1920, 1080, 30
C = '/tmp/tr2/clips'; MJ = '/tmp/mj'; OUT = '/tmp/tr2/out'
FONT = f'{MJ}/Assets/Fonts/GowunBatang-Regular.ttf'
BONE = (212, 226, 232); EMBER = (44, 58, 200); DIM = (130, 142, 150)          # BGR
os.makedirs(OUT, exist_ok=True)

# ---------- 도우미 ----------
def clamp(x, a=0.0, b=1.0): return max(a, min(b, x))
def ease(x): x = clamp(x); return 1 - (1 - x) ** 3
def smooth(x): x = clamp(x); return x * x * (3 - 2 * x)
def lerp(a, b, k): return a + (b - a) * k
def lerp4(a, b, k): return tuple(lerp(p, q, k) for p, q in zip(a, b))
def fade(t, a, din, b=None, dout=0.4):
    """a에서 din 동안 나타나고, b에서 dout 동안 사라진다."""
    k = clamp((t - a) / din) if din > 0 else (1.0 if t >= a else 0.0)
    if b is not None: k *= 1 - clamp((t - b) / dout)
    return k

_lut = {}
def lut(g):
    if g not in _lut: _lut[g] = np.array([min(255, (i / 255) ** (1 / g) * 255) for i in range(256)], np.uint8)
    return _lut[g]

class Clip:
    def __init__(s, name): s.path = f'{C}/{name}.mp4'; s.cap = None; s.i = -1; s.f = None
    def at(s, t):
        n = max(0, int(round(t * FPS)))
        if s.cap is None or n < s.i: s.cap = cv2.VideoCapture(s.path); s.i = -1
        while s.i < n:
            ok, f = s.cap.read()
            if not ok: break
            s.f = f; s.i += 1
        return s.f
_clips = {}
def clip(name, t):
    if name not in _clips: _clips[name] = Clip(name)
    return _clips[name].at(t)

def view(frame, crop, size, g=None):
    x, y, w, h = crop; dw, dh = int(round(size[0])), int(round(size[1]))
    sx, sy = dw / w, dh / h
    M = np.float32([[sx, 0, -x * sx], [0, sy, -y * sy]])
    out = cv2.warpAffine(frame, M, (dw, dh), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    return cv2.LUT(out, lut(g)) if g else out

def put(cv, img, x, y, alpha=1.0):
    x, y = int(round(x)), int(round(y)); h, w = img.shape[:2]
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0 or alpha <= 0: return
    src = img[y0 - y:y1 - y, x0 - x:x1 - x]
    if alpha >= 1: cv[y0:y1, x0:x1] = src
    else: cv[y0:y1, x0:x1] = cv2.addWeighted(src, alpha, cv[y0:y1, x0:x1], 1 - alpha, 0)

def col(c, a): return tuple(int(v * a) for v in c)

def border(cv, x, y, w, h, style, a=1.0):
    x, y, w, h = int(round(x)), int(round(y)), int(round(w)), int(round(h))
    if style == 'bracket':                                  # 뼈색 꺾쇠 + 옅은 실선
        cv2.rectangle(cv, (x - 1, y - 1), (x + w, y + h), col(BONE, 0.22 * a), 1)
        o, L = 14, 40; c = col(BONE, a)
        for cx, cy, dx, dy in ((x - o, y - o, 1, 1), (x + w + o, y - o, -1, 1), (x - o, y + h + o, 1, -1), (x + w + o, y + h + o, -1, -1)):
            cv2.line(cv, (cx, cy), (cx + dx * L, cy), c, 2); cv2.line(cv, (cx, cy), (cx, cy + dy * L), c, 2)
    elif style == 'ember':                                  # 불씨 빨강 실선 + 번짐
        q = np.zeros((H // 4, W // 4, 3), np.uint8)
        cv2.rectangle(q, (x // 4, y // 4), ((x + w) // 4, (y + h) // 4), col(EMBER, 0.9 * a), 2)
        q = cv2.GaussianBlur(q, (0, 0), 5)
        cv2.add(cv, cv2.resize(q, (W, H), interpolation=cv2.INTER_LINEAR), dst=cv)
        cv2.rectangle(cv, (x - 2, y - 2), (x + w + 1, y + h + 1), col(EMBER, a), 3)
    elif style == 'double':                                 # 뼈색 겹선
        cv2.rectangle(cv, (x - 1, y - 1), (x + w, y + h), col(BONE, 0.9 * a), 2)
        cv2.rectangle(cv, (x - 12, y - 12), (x + w + 11, y + h + 11), col(BONE, 0.4 * a), 1)
    elif style == 'line':
        cv2.rectangle(cv, (x - 1, y - 1), (x + w, y + h), col(BONE, 0.55 * a), 1)

def panel(cv, frame, crop, dst, style='bracket', a=1.0, g=None, pop=1.0):
    """frame의 crop 영역을 dst(x, y, w, h)에 그리고 테두리를 두른다. pop<1이면 가운데에서 커지며 나타난다."""
    x, y, w, h = dst
    if pop < 1:
        k = 0.86 + 0.14 * ease(pop); x, y, w, h = x + w * (1 - k) / 2, y + h * (1 - k) / 2, w * k, h * k; a *= clamp(pop * 2)
    if a <= 0: return
    put(cv, view(frame, crop, (w, h), g), x, y, a); border(cv, x, y, w, h, style, a)

def ambient(cv, frame, k=0.2, g=None):
    """주 화면을 크게 흐려 바탕에 옅게 깐다(검은 바탕이 죽어 보이지 않게)."""
    s = cv2.resize(frame, (48, 27), interpolation=cv2.INTER_AREA)
    if g: s = cv2.LUT(s, lut(g))
    s = cv2.GaussianBlur(s, (0, 0), 4)
    cv[:] = cv2.convertScaleAbs(cv2.resize(s, (W, H), interpolation=cv2.INTER_CUBIC), alpha=k)

_spr = {}
def sprite(txt, size, color=BONE, track=0):
    key = (txt, size, color, track)
    if key not in _spr:
        f = ImageFont.truetype(FONT, size)
        w = int(sum(f.getlength(ch) + track for ch in txt) + 8); h = int(size * 1.5)
        im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im); x = 2
        for ch in txt:
            d.text((x, int(size * 0.12)), ch, font=f, fill=(color[2], color[1], color[0], 255)); x += f.getlength(ch) + track
        a = np.array(im); _spr[key] = (a[:, :, [2, 1, 0]].astype(np.float32), a[:, :, 3:4].astype(np.float32) / 255)
    return _spr[key]

def text(cv, txt, size, x, y, a=1.0, anchor='l', color=BONE, track=0):
    if a <= 0: return
    rgb, al = sprite(txt, size, color, track); h, w = rgb.shape[:2]
    x = int(round(x - (w / 2 if anchor == 'c' else w if anchor == 'r' else 0))); y = int(round(y))
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0: return
    m = al[y0 - y:y1 - y, x0 - x:x1 - x] * a
    roi = cv[y0:y1, x0:x1].astype(np.float32)
    cv[y0:y1, x0:x1] = (roi * (1 - m) + rgb[y0 - y:y1 - y, x0 - x:x1 - x] * m).astype(np.uint8)

rng = np.random.default_rng(7)
GRAIN = [cv2.resize(np.clip(rng.normal(128, 16, (H // 2, W // 2)), 0, 255).astype(np.uint8), (W, H), interpolation=cv2.INTER_LINEAR) for _ in range(6)]
GRAIN = [cv2.merge([g, g, g]) for g in GRAIN]
def post(cv, n, bright=1.0, grain=0.13):
    if bright != 1.0: cv[:] = cv2.convertScaleAbs(cv, alpha=bright)
    cv[:] = cv2.addWeighted(cv, 1.0, GRAIN[n % len(GRAIN)], grain, -grain * 128)

def new(): return np.zeros((H, W, 3), np.uint8)
FULL = (0, 0, 1280, 720)

# ---------- 장면 ----------
SC = {}
def scene(n, dur):
    def deco(fn): SC[n] = (fn, dur); return fn
    return deco

@scene(1, 5.8)    # 훅: 선풍기를 울리자 아이가 알아챈다
def s1(t):
    cv = new(); f = clip('fan', t + 1.0); a = fade(t, 0, 0.6, 5.5, 0.3)
    ambient(cv, f, 0.16 * a)
    k = t / 5.8
    panel(cv, f, lerp4((240, 105, 560, 420), (272, 129, 496, 372), smooth(k)), (120, 165, 1000, 750), 'bracket', a)
    text(cv, '산 사람은', 56, 1232, 205, fade(t, 0.3, 0.5) * a * (0.45 if t > 3.2 else 1))
    text(cv, '나를 보지 못한다', 56, 1232, 281, fade(t, 0.55, 0.5) * a * (0.45 if t > 3.2 else 1))
    text(cv, '덜덜덜덜', 38, 124 + 3 * math.sin(t * 60), 938, fade(t, 1.1, 0.1, 2.4, 0.5) * a, color=EMBER)
    cx, cy = (322, lerp(201, 335, clamp((t - 1.5) / 0.8))) if t < 2.3 else (min(533, 318 + 122 * (t - 2.3)), 335)
    panel(cv, f, (cx - 100, cy - 75, 200, 150), (1232, 560, 520, 390), 'ember', a * fade(t, 0, 0.01, 3.1, 0.35), pop=clamp((t - 1.3) / 0.28))
    text(cv, '하지만 소리는', 56, 1232, 600, fade(t, 3.45, 0.5) * a)
    text(cv, '들린다', 56, 1232, 676, fade(t, 3.7, 0.5) * a)
    return cv

@scene(2, 3.4)    # 카드: 오봉
def s2(t):
    cv = new(); a = fade(t, 0.15, 0.6, 2.9, 0.5)
    text(cv, '오봉', 124, W / 2 + 18, 330, a, 'c', track=36)
    w = int(260 * ease((t - 0.3) / 0.9)); cv2.line(cv, (W // 2 - w, 545), (W // 2 + w, 545), col(EMBER, a), 2)
    text(cv, '죽은 사람이 집으로 돌아오는 나흘', 48, W / 2, 590, fade(t, 0.8, 0.6) * a, 'c')
    text(cv, '8월 13일 ~ 16일', 30, W / 2, 690, fade(t, 1.2, 0.6) * a, 'c', color=DIM, track=4)
    return cv

@scene(3, 5.8)    # 아이가 마중불을 켠다 / 나는 그 불을 따라왔다
def s3(t):
    cv = new(); f = clip('fire', 0.9 + 1.3 * t); a = fade(t, 0, 0.5, 5.5, 0.3)
    ambient(cv, f, 0.2 * a)
    panel(cv, f, lerp4((187, 205, 907, 340), (240, 225, 800, 300), smooth(t / 5.8)), (160, 190, 1600, 600), 'bracket', a)
    text(cv, '아이가 마중불을 켰다', 50, W / 2, 870, fade(t, 0.5, 0.5, 2.7, 0.4) * a, 'c')
    if t > 2.9:
        f2 = clip('follow', 2.2 + 1.25 * (t - 2.9))
        panel(cv, f2, (500, 300, 280, 210), (1220, 470, 580, 435), 'ember', a, pop=clamp((t - 2.9) / 0.28))
    text(cv, '나는 그 불을 따라왔다', 50, 690, 870, fade(t, 3.2, 0.5) * a, 'c')
    return cv

@scene(4, 6.8)    # 두 화면: 벽시계 / 텔레비전
def s4(t):
    cv = new(); a = fade(t, 0, 0.4, 6.5, 0.3)
    f1 = clip('clock', t + 1.0); ambient(cv, f1, 0.15 * a)
    text(cv, '소리를 내서 내가 돌아온 걸 알린다', 48, W / 2, 62, fade(t, 0.4, 0.5) * a, 'c')
    panel(cv, f1, (330, 150, 512, 400), (110, 190, 820, 640), 'bracket', a, pop=clamp(t / 0.3))
    text(cv, '댕', 40, 114, 858, fade(t, 0.8, 0.1, 2.6, 0.6) * a, color=EMBER)
    if t > 2.2:
        f2 = clip('tv', (t - 2.2) + TV_LEAD)
        panel(cv, f2, (470, 130, 512, 400), (990, 190, 820, 640), 'double', a, pop=clamp((t - 2.2) / 0.3))
        text(cv, '치지직', 40, 994, 858, fade(t, 2.2 + TV_PRESS - TV_LEAD, 0.1, 2.2 + TV_PRESS - TV_LEAD + 1.9, 0.6) * a, color=EMBER)
    text(cv, '아이가 소리를 따라온다', 38, W / 2, 940, fade(t, 4.2, 0.5) * a, 'c', color=DIM)
    return cv
TV_LEAD, TV_PRESS = 1.9, 2.9          # tv 조각에서 보여 주기 시작할 때 / E를 누른 때(아래에서 실제 값으로 맞춘다)

@scene(5, 4.8)    # 창밖에 누가 서 있다 (확대 창 + 이음선)
def s5(t):
    cv = new(); f = clip('glimpse', t + 0.9); a = fade(t, 0, 0.4, 4.5, 0.3)
    ambient(cv, f, 0.15 * a)
    mx, my, s = 90, 215, 0.9                                   # 주 화면 1152×648
    panel(cv, f, FULL, (mx, my, 1152, 648), 'bracket', a)
    k = fade(t, 1.0, 0.3) * a
    if k > 0:
        wx, wy, ww, wh = 196, 438, 116, 128                    # 원본에서 창과 그 아래 형체
        bx, by = int(mx + wx * s), int(my + wy * s)
        cv2.rectangle(cv, (bx, by), (bx + int(ww * s), by + int(wh * s)), col(EMBER, k), 2)
        ix, iy, iw, ih = 1300, 250, 520, 574
        cv2.line(cv, (bx + int(ww * s), by), (ix, iy), col(EMBER, 0.7 * k), 1)
        cv2.line(cv, (bx + int(ww * s), by + int(wh * s)), (ix, iy + ih), col(EMBER, 0.7 * k), 1)
        z = smooth((t - 1.0) / 3.8)
        panel(cv, f, lerp4((wx, wy, ww, wh), (wx + 12, wy + 13, ww - 24, wh - 26), z), (ix, iy, iw, ih), 'ember', a, g=1.35, pop=clamp((t - 1.0) / 0.28))
    text(cv, '창밖에 누가 서 있다', 50, 1560, 860, fade(t, 1.6, 0.5) * a, 'c')
    return cv

@scene(6, 5.4)    # 불이 나간다 → 창밖의 그것
def s6(t):
    cv = new(); f = clip('lightsout', t + 1.3); a = fade(t, 0, 0.3, 5.1, 0.3)
    k = ease((t - 2.2) / 0.5)                                 # 창 그림이 뜨면 화면이 커지고 테두리가 바뀐다
    dst = lerp4((320, 150, 1280, 720), (192, 54, 1536, 864), k)
    fl = 1.0
    if 0.75 < t < 1.25: fl = 0.35 + 0.65 * (0.5 + 0.5 * math.sin(t * 95)) * (1 if int(t * 22) % 3 else 0.2)   # 깜빡임
    ambient(cv, f, 0.14 * a * fl)
    panel(cv, cv2.convertScaleAbs(f, alpha=fl), FULL, dst, 'ember' if t > 2.2 else 'bracket', a)
    text(cv, '창밖의 그것도 아이를 부른다', 48, W / 2, 962, fade(t, 2.9, 0.5) * a, 'c')
    return cv

@scene(7, 6.0)    # 아이가 창으로 걸어간다
def s7(t):
    cv = new(); f = clip('pull', 2.5 + 1.25 * t); a = fade(t, 0, 0.3, 5.7, 0.3)
    ambient(cv, f, 0.22 * a, 1.5)
    panel(cv, f, FULL, (90, 170, 1180, 664), 'bracket', a, g=1.5)
    text(cv, '아이가', 56, 1330, 150, fade(t, 0.4, 0.5) * a)
    text(cv, '창으로 걸어간다', 56, 1330, 226, fade(t, 0.6, 0.5) * a)
    z = smooth(t / 6.0)
    panel(cv, f, lerp4((671, 390, 320, 320), (706, 418, 250, 250), z), (1330, 360, 474, 474), 'ember', a, g=1.9, pop=clamp((t - 1.0) / 0.28))
    text(cv, '창에 세 번 닿으면 끝난다', 38, 1330, 868, fade(t, 2.4, 0.5) * a, color=EMBER)
    return cv

@scene(8, 6.4)    # 전화기를 울려 아이를 이끈다
def s8(t):
    cv = new(); ct = 2.6 + t; f = clip('phone', ct); a = fade(t, 0, 0.3, 6.1, 0.3)
    ambient(cv, f, 0.22 * a, 1.5)
    panel(cv, f, FULL, (650, 170, 1180, 664), 'bracket', a, g=1.55)
    text(cv, '어둠 속에서', 56, 110, 150, fade(t, 0.3, 0.5) * a)
    text(cv, '소리로 아이를', 56, 110, 226, fade(t, 0.5, 0.5) * a)
    text(cv, '이끈다', 56, 110, 302, fade(t, 0.7, 0.5) * a)
    text(cv, '따르릉', 40, 654 + 3 * math.sin(t * 55), 858, fade(t, PH_RING, 0.1, PH_RING + 1.8, 0.6) * a, color=EMBER)
    cx, cy = (317, 560) if ct < 3.4 else lerp4((317, 560), (250, 395), (ct - 3.4) / 2.1)[:2] if ct < 5.5 else lerp4((250, 395), (590, 330), smooth((ct - 5.5) / 3.0))[:2]
    panel(cv, f, (cx - 120, cy - 105, 240, 190), (110, 470, 470, 372), 'ember', a, g=1.7, pop=clamp((t - PH_BANG) / 0.28))
    return cv
PH_RING, PH_BANG = 0.8, 0.95

MONT = [  # 시작, 조각, 조각 시각, 자르기, 놓을 곳, 테두리, 감마
    (0.00, 'wr', 2.0, (560, 290, 640, 360), (110, 120, 1100, 620), 'bracket', 1.9),
    (1.15, 'red', 0.6, FULL, (700, 330, 1100, 620), 'ember', 1.5),
    (2.05, 'wt', 2.5, (718, 60, 300, 422), (640, 80, 640, 900), 'double', 1.9),
    (2.90, 'stand', 0.2, (711, 390, 240, 180), (980, 230, 800, 600), 'bracket', 1.9),
    (3.55, 'lightsout', 6.5, (700, 0, 380, 380), (180, 170, 740, 740), 'ember', 1.0),
    (4.15, 'pull', 8.3, FULL, (320, 180, 1280, 720), 'line', 1.6),
    (4.65, 'wr', 4.0, (827, 443, 200, 150), (600, 240, 720, 540), 'ember', 2.0),
    (5.10, None, 0, None, None, None, None)]
@scene(9, 5.4)    # 빠른 장면들
def s9(t):
    cv = new()
    for i in range(len(MONT) - 1):
        st, name, ct, crop, dst, style, g = MONT[i]
        if st <= t < MONT[i + 1][0]:
            lt = t - st; f = clip(name, ct + lt)
            ambient(cv, f, 0.2, g if g != 1.0 else None)
            z = 1 + 0.05 * lt; x, y, w, h = crop
            panel(cv, f, (x + w * (1 - 1 / z) / 2, y + h * (1 - 1 / z) / 2, w / z, h / z), dst, style, 1.0, g if g != 1.0 else None, pop=clamp(lt / 0.12 + 0.5))
    return cv

@scene(10, 3.9)   # 정적 → 화면 가득 → 암전
def s10(t):
    cv = new(); ct = t + FLASH0 - 2.75
    f = clip('stand', ct)
    if ct < FLASH0:
        a = fade(t, 0, 0.5); k = smooth(t / 2.75)
        panel(cv, f, lerp4((671, 390, 320, 180), (711, 412, 240, 135), k), lerp4((660, 371, 600, 338), (540, 304, 840, 472), k), 'bracket', a, g=1.9)
    elif ct < FLASH1:
        big = cv2.resize(f, (W, H), interpolation=cv2.INTER_NEAREST)
        dx, dy = int(16 * math.sin(t * 97)), int(10 * math.cos(t * 131)); s = 9
        b, g_, r = cv2.split(big)
        big = cv2.merge([np.roll(b, s + dx, 1), np.roll(g_, dx, 1), np.roll(r, -s + dx, 1)])
        cv[:] = np.roll(big, dy, 0)
    return cv
FLASH0, FLASH1 = 3.067, 3.55

@scene(11, 4.0)   # 문구
def s11(t):
    cv = new(); a = fade(t, 0.2, 0.7, 3.4, 0.6)
    text(cv, '마중불이 타는 동안만', 60, W / 2, 420, a, 'c')
    text(cv, '나는 이 집에 머물 수 있다', 60, W / 2, 512, fade(t, 0.7, 0.7) * a, 'c')
    w = int(200 * ease((t - 0.9) / 1.0)); cv2.line(cv, (W // 2 - w, 640), (W // 2 + w, 640), col(EMBER, a), 2)
    return cv

_logo = None
@scene(12, 6.8)   # 제목: 실제 게임 장면(혼자 타는 마중불) 위에 로고와 이름만
def s12(t):
    global _logo
    if _logo is None:
        im = cv2.imread(f'{MJ}/Assets/Art/UI/title_logo.png', cv2.IMREAD_UNCHANGED)
        im = cv2.resize(im, (int(im.shape[1] * 1.6), int(im.shape[0] * 1.6)), interpolation=cv2.INTER_LANCZOS4)
        _logo = (im[:, :, :3].astype(np.float32), im[:, :, 3:4].astype(np.float32) / 255)
    f = clip('endfire', t + 0.6); z = smooth(t / 6.8)
    cv = view(f, lerp4((360, 270, 800, 450), (376, 279, 768, 432), z), (W, H))
    a = fade(t, 0.9, 0.9)
    rgb, al = _logo; h, w = rgb.shape[:2]; x, y = 1440 - w // 2, 300
    roi = cv[y:y + h, x:x + w].astype(np.float32); m = al * a
    cv[y:y + h, x:x + w] = (roi * (1 - m) + rgb * m).astype(np.uint8)
    text(cv, '제작 황윤선', 30, 1440, 650, fade(t, 1.8, 0.8), 'c', color=DIM, track=3)
    return cv2.convertScaleAbs(cv, alpha=fade(t, 0, 0.9, 5.4, 1.4))

ORDER = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]

def frame_of(n, t, i=0):
    cv = SC[n][0](t)
    post(cv, i, grain=0.0 if (n == 10 and FLASH0 - 2.75 + 2.75 <= t + FLASH0 - 2.75 < FLASH1) else 0.13)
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
        n, t = int(sys.argv[2]), float(sys.argv[3]); cv2.imwrite(sys.argv[4], frame_of(n, t, int(t * FPS)), [cv2.IMWRITE_JPEG_QUALITY, 90])
    elif len(sys.argv) > 1 and sys.argv[1] == 'times':
        acc = 0.0
        for n in ORDER: print(n, round(acc, 3), SC[n][1]); acc += SC[n][1]
        print('total', acc)
    else:
        for n in ([int(a) for a in sys.argv[1:]] or ORDER): render(n)

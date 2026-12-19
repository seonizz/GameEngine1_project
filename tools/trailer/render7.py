#!/usr/bin/env python3
"""마중불 트레일러 8판. 게임 화면은 거의 다 화면 가득, 글은 검은 화면에 혼자 뜨는 짧은 카드 네 장뿐.
테두리가 있는 작은 창은 두 가지를 동시에 봐야 하는 한 장면(창으로 가는 아이 + 창밖의 그것)에만 쓴다.
python3 render7.py [장면 번호들] / still <장면> <초> <out.jpg> / times"""
import sys, os, math, subprocess
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render6 as B
from render6 import (clip, view, put, panel, fade, ease, smooth, lerp, lerp4, clamp, new, col, lut, W, H, FPS, BONE, DIM, FULL, GRAIN, MJ,
                     tx, spr, blit, flick, glitch, flash, logo_like, still, FX, rnd, RED)

SONG = '/tmp/f4/ofl_songmyung_SongMyung-Regular.ttf'      # 자막: 송명 + 닳은 효과(글꼴 후보 비교의 3번)
B.CAP = SONG
OUT = '/tmp/tr2/out7'; os.makedirs(OUT, exist_ok=True)

yy, xx = np.mgrid[0:H, 0:W]
_v = 1 - 0.34 * np.clip((((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2) / 2, 0, 1) ** 1.4
VIG = cv2.merge([np.clip(_v * 255, 0, 255).astype(np.uint8)] * 3)
def post(cv, n, card=False):
    if FX['hit'] > 0: glitch(cv, n, FX['hit'])
    if not card: cv[:] = cv2.multiply(cv, VIG, scale=1 / 255)
    if FX['bright'] != 1.0: cv[:] = cv2.convertScaleAbs(cv, alpha=FX['bright'])
    cv[:] = cv2.addWeighted(cv, 1.0, GRAIN[n % len(GRAIN)], 0.09, -0.09 * 128)

def fb(name, ct, crop=FULL, g=None): return view(clip(name, ct), crop, (W, H), g)
def push(a, b, k): return lerp4(a, b, smooth(k))

def card(t, lines, size=60, hold_in=0.15, color=BONE):
    """검은 화면에 글만. 0.3초 동안 떠오르고, 장면 끝에서 바로 잘린다."""
    cv = new(); y0 = H / 2 - (len(lines) * size * 1.5) / 2 - 6
    for i, ln in enumerate(lines):
        tx(cv, ln, size, W / 2, y0 + i * size * 1.5, fade(t, hold_in + 0.45 * i, 0.3), 'c', color=color, font=SONG, ghost=0)
    return cv

SC = {}
def scene(n, dur, is_card=False):
    def deco(fn): SC[n] = (fn, dur, is_card); return fn
    return deco

@scene(1, 5.0)     # 차가운 시작: 아이가 마중불을 켠다 → 불가에서 걸어 올라오는 검은 형체
def s1(t, n):
    if t < 3.3:
        cv = fb('fire', 0.9 + 1.3 * t, push((187, 205, 907, 510), (252, 241, 777, 437), t / 3.3))
        lit = 1.92
        FX['bright'] = fade(t, 0.1, 0.9) * (0.92 + (0.45 * (1 - clamp((t - lit) / 0.35)) if t >= lit else 0))
        tx(cv, '8월 13일', 34, 120, 950, fade(t, 0.6, 0.4), color=DIM, font=SONG, ghost=0)
    else:
        cv = fb('follow', 2.2 + 1.25 * (t - 3.3), push((410, 262, 500, 281), (440, 272, 440, 247.5), (t - 3.3) / 1.7))
    return cv

_ob = None
@scene(2, 3.4)     # お盆 카드: 글자 뒤에 창밖의 그것 → 3프레임 끼움
def s2(t, n):
    global _ob
    if _ob is None: _ob = logo_like('お盆', '오 봉', 250)
    if t < 0.2: return new()
    if 2.45 <= t < 2.55: FX['hit'] = 0.6; return flash('face', n)
    after = t >= 2.55
    bga = (0.30 if after else 0.04 + 0.08 * smooth(t / 2.45)) * (0.8 + 0.2 * rnd(n, 4))
    cv = cv2.convertScaleAbs(view(still('lightsout', 6.5), (500, 0, 680, 382), (W, H)), alpha=bga)
    rgb, al = _ob; h, w = rgb.shape[:2]
    jx, jy = (int((rnd(n // 2, 1) - 0.5) * 4), int((rnd(n // 2, 2) - 0.5) * 3)) if after else (0, 0)
    blit(cv, _ob, W // 2 - w // 2 + jx, 250 + jy, flick(t, 0.2) * (0.5 if after else 1.0))
    tx(cv, '죽은 자가 돌아오는 밤', 48, W / 2, 700, fade(t, 1.0, 0.4) * (0.45 if after else 1.0), 'c', font=SONG, ghost=0)
    if t < 0.3: FX['hit'] = 0.3
    return cv

@scene(3, 1.6, True)
def s3(t, n): return card(t, ['아이는 나를 보지 못한다'])

@scene(4, 1.2)     # 곁에 서 있어도 아이는 모른다
def s4(t, n): return fb('fan', 0.88 + t, (200, 95, 640, 360))

@scene(5, 1.4, True)
def s5(t, n): return card(t, ['소리는 닿는다'])

@scene(6, 3.6)     # 선풍기 → 아이가 알아채고 온다
def s6(t, n): return fb('fan', 2.05 + 1.15 * t, push((200, 95, 640, 360), (226, 110, 588, 331), t / 3.6))

@scene(7, 2.6)     # 벽시계
def s7(t, n): return fb('clock', 1.6 + 1.6 * t, push((300, 120, 640, 360), (320, 131, 600, 337.5), t / 2.6))

@scene(8, 2.2)     # 텔레비전
def s8(t, n): return fb('tv', 2.6 + 1.5 * t, push((420, 120, 640, 360), (438, 130, 604, 340), t / 2.2))

@scene(9, 4.0)     # 넓게 → 창 쪽으로 바짝
def s9(t, n):
    if t < 1.4: return fb('glimpse', 1.0 + t)
    if t < 1.4 + 2 / FPS: FX['hit'] = 0.35
    return fb('glimpse', 1.0 + t, push((130, 432, 250, 140.6), (146, 441, 218, 122.6), (t - 1.4) / 2.6), 1.35)

@scene(10, 4.2)    # 불이 나간다 → 창밖의 그것
def s10(t, n):
    cv = fb('lightsout', 1.3 + t)
    if 0.7 < t < 1.25: FX['bright'] = (1.0, 0.25, 0.9, 0.15, 0.6, 0.1, 1.0, 0.3)[int(t * FPS) % 8]
    if 2.2 <= t < 2.33: FX['hit'] = 0.5
    return cv

HB = [0.8, 1.85, 2.9, 3.95]
@scene(11, 5.0)    # 창으로 걸어가는 아이 + 창밖에서 기다리는 그것(작은 창은 여기에만)
def s11(t, n):
    f = clip('pull', 2.5 + 1.25 * t)
    cv = view(f, FULL, (W, H), 1.5)
    if t >= 0.9:
        a = fade(t, 0.9, 0.25) * (0.85 + 0.15 * rnd(n, 7))
        panel(cv, f, push((671, 390, 320, 320), (706, 418, 250, 250), t / 5.0), (1392, 552, 448, 448), 'ember', a, 1.9)
    for hb in HB:
        if hb <= t < hb + 0.12: FX['bright'] = 0.72
    return cv

@scene(12, 4.6)    # 전화기를 울린다 → 아이가 소리 쪽으로 걸어온다
def s12(t, n):
    ct = 2.6 + t
    if t < 2.0: return fb('phone', ct, FULL, 1.55)
    if t < 3.4:
        cx, cy = lerp4((300, 520), (250, 395), clamp((ct - 4.6) / 0.9))[:2]
        return fb('phone', ct, (cx - 210, cy - 118, 420, 236), 1.7)
    return fb('phone', ct + 0.6, push(FULL, (60, 34, 1160, 652.5), (t - 3.4) / 1.2), 1.55)

MONT = [  # 시작, 조각(또는 끼움), 조각 시각, 자르기, 감마
    (0.00, 'wr', 2.0, (560, 290, 640, 360), 1.9), (1.00, 'red', 0.6, FULL, 1.5), (1.80, '!face', 0, None, None),
    (1.87, 'wt', 2.5, (560, 100, 560, 315), 1.9), (2.62, 'stand', 0.2, (671, 390, 320, 180), 1.9), (3.22, '!watch', 0, None, None),
    (3.29, 'lightsout', 6.5, (700, 6, 380, 214), None), (3.84, 'pull', 8.3, FULL, 1.6), (4.29, 'wr', 4.0, (807, 463, 240, 135), 2.0),
    (4.69, '!hand', 0, None, None), (4.76, 'stand', 1.2, (751, 430, 160, 90), 2.0), (5.10, 'lightsout', 7.2, (790, 30, 200, 112.5), None),
    (5.40, 'wr', 4.6, (847, 480, 160, 90), 2.2), (5.65, None, 0, None, None), (9.0, None, 0, None, None)]
@scene(13, 5.6)    # 빠른 장면들
def s13(t, n):
    for i in range(len(MONT) - 1):
        st, name, ct, crop, g = MONT[i]
        if not (st <= t < MONT[i + 1][0]): continue
        if name is None: return new()
        if name[0] == '!': FX['hit'] = 0.5; return flash(name[1:], n)
        lt = t - st; z = 1 + 0.07 * lt; x, y, w, h = crop
        if lt < 2 / FPS: FX['hit'] = 0.25
        return fb(name, ct + lt, (x + w * (1 - 1 / z) / 2, y + h * (1 - 1 / z) / 2, w / z, h / z), g)
    return new()

FLASH0, FLASH1, PRE = 3.067, 3.55, 2.45
@scene(14, 3.6)    # 정적 → 화면 가득 → 암전
def s14(t, n):
    ct = t + FLASH0 - PRE; f = clip('stand', ct)
    if ct < FLASH0:
        FX['bright'] = 0.85 * fade(t, 0, 0.5)
        return view(f, push((671, 390, 320, 180), (711, 412, 240, 135), t / PRE), (W, H), 1.9)
    if ct < FLASH1:
        big = cv2.resize(f, (W, H), interpolation=cv2.INTER_NEAREST)
        dx, dy = int(16 * math.sin(t * 97)), int(10 * math.cos(t * 131)); s = 9
        b, g_, r = cv2.split(big); FX['hit'] = 0.35
        return np.roll(cv2.merge([np.roll(b, s + dx, 1), np.roll(g_, dx, 1), np.roll(r, -s + dx, 1)]), dy, 0)
    return new()

@scene(15, 2.8, True)
def s15(t, n): return card(t, ['마중불이 꺼지기 전에'], 64, 0.3)

_logo = None
@scene(16, 6.0)    # 제목
def s16(t, n):
    global _logo
    if _logo is None:
        im = cv2.imread(f'{MJ}/Assets/Art/UI/title_logo.png', cv2.IMREAD_UNCHANGED)
        im = cv2.resize(im, (int(im.shape[1] * 1.6), int(im.shape[0] * 1.6)), interpolation=cv2.INTER_LANCZOS4)
        _logo = (im[:, :, :3].astype(np.float32), im[:, :, 3:4].astype(np.float32) / 255)
    cv = fb('endfire', t + 0.6, push((360, 270, 800, 450), (376, 279, 768, 432), t / 6.0))
    w = _logo[0].shape[1]; blit(cv, _logo, 1440 - w // 2, 300, fade(t, 0.8, 0.5))
    tx(cv, '제작 황윤선', 30, 1440, 650, fade(t, 1.8, 0.5), 'c', color=DIM, font=SONG, ghost=0)
    FX['bright'] = fade(t, 0, 0.6, 4.8, 1.2)
    return cv

ORDER = list(range(1, 17))

def frame_of(n, t, i):
    FX['hit'] = 0.0; FX['bright'] = 1.0
    cv = np.ascontiguousarray(SC[n][0](t, i))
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
        n, t = int(sys.argv[2]), float(sys.argv[3]); cv2.imwrite(sys.argv[4], frame_of(n, t, int(round(t * FPS))), [cv2.IMWRITE_JPEG_QUALITY, 90])
    elif len(sys.argv) > 1 and sys.argv[1] == 'times':
        acc = 0.0
        for n in ORDER: print(n, round(acc, 3), SC[n][1]); acc += SC[n][1]
        print('total', acc)
    else:
        for n in ([int(a) for a in sys.argv[1:]] or ORDER): render(n)

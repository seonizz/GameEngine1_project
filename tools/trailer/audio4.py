#!/usr/bin/env python3
"""트레일러 소리: 게임에 들어 있는 음악·효과음만 쓴다(Assets/Audio). 출력 audio.wav (48kHz 스테레오)."""
import subprocess, numpy as np, wave, sys
SR = 48000; A = '/tmp/mj/Assets/Audio'; TOTAL = 60.6

def load(path, ss=0.0, dur=None):
    cmd = ['ffmpeg', '-loglevel', 'error', '-ss', str(ss)] + (['-t', str(dur)] if dur else []) + ['-i', path, '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-']
    return np.frombuffer(subprocess.run(cmd, capture_output=True, check=True).stdout, np.float32).reshape(-1, 2).astype(np.float64)

def looped(path, ss, dur):
    """되풀이 곡을 ss부터 dur초만큼(끝을 넘으면 처음으로 이어서)."""
    full = load(path); n = int(dur * SR); i0 = int(ss * SR) % len(full)
    idx = (i0 + np.arange(n)) % len(full); return full[idx]

def fade(x, fin=0.0, fout=0.0):
    x = x.copy(); a = int(fin * SR); b = int(fout * SR)
    if a: x[:a] *= np.linspace(0, 1, a)[:, None]
    if b: x[-b:] *= np.linspace(1, 0, b)[:, None]
    return x

mix = np.zeros((int(TOTAL * SR), 2))
def put(x, at, gain=1.0):
    i = int(at * SR)
    if i >= len(mix): return
    j = min(len(mix), i + len(x)); mix[i:j] += x[:j - i] * gain

def rms(x): return float(np.sqrt((x ** 2).mean()) + 1e-9)
def sfx(name): 
    x = load(f'{A}/Sfx/{name}.wav'); return x / max(1e-9, np.abs(x).max())     # 최대값 1로 맞춘 뒤 gain으로 크기를 정한다


T = dict(s1=0.0, s2=5.4, s3=9.2, s4=14.4, s5=20.2, s6=24.6, s7=29.4, s8=34.8, s9=40.6, s10=46.6, s11=50.5, s12=54.1)
LIGHTS_OUT = T['s6'] + 0.75; SCARE = T['s10'] + 2.75

def slow(x, k):                       # k배 느리게(음높이도 같이 내려간다)
    n = int(len(x) * k); i = np.linspace(0, len(x) - 1, n)
    return np.stack([np.interp(i, np.arange(len(x)), x[:, c]) for c in (0, 1)], 1)
def lowpass(x, w):
    ker = np.ones(w) / w; return np.stack([np.convolve(x[:, c], ker, 'same') for c in (0, 1)], 1)
def norm(x): return x / max(1e-9, np.abs(x).max())

# 게임 소리를 가공해 만든 것: 낮은 쿵(차단기 소리를 4배 느리게), 빨려드는 소리(놀람 소리를 거꾸로), 지직(잡음 0.07초)
boom = norm(fade(lowpass(slow(sfx('breaker'), 4.0), 90), 0.005, 0.8))
st = sfx('sting'); riser = norm(fade(slow(st[::-1], 1.3), 1.0, 0.02))
rs = np.random.default_rng(3)
def tick(d=0.07):
    n = int(d * SR); z = rs.normal(0, 1, n); z = z - np.convolve(z, np.ones(8) / 8, 'same'); z = np.stack([z, np.roll(z, 5)], 1)
    return norm(fade(z, 0.002, 0.03))
stab = norm(fade(st[:int(0.28 * SR)], 0.0, 0.12))          # 끼움 화면용: 놀람 소리의 앞 0.28초만

K = 2 ** (2 / 12)                    # 음악을 온음(반음 둘) 낮춘다. 느리게 돌려 낮추므로 빠르기도 약 11% 느려진다
def dark(path, ss, dur):
    y = slow(looped(path, ss, dur / K + 0.2), K)[:int(dur * SR)]
    return norm(0.55 * y + 0.45 * lowpass(y, 9))          # 높은 소리를 조금 덜어 낸다

# 바탕: 풀벌레 → お盆 카드에서 끊김 → 알리기 곡 → (불이 나가며 끊김) → 정전 곡 → (정적) → 알리기 곡
amb = looped(f'{A}/Ambience/amb_night.ogg', 2.0, T['s2']); amb = norm(amb)
put(fade(amb, 1.0, 0.03), 0.0, 0.30)
un = dark(f'{A}/Music/bgm_unease.ogg', 6.0, LIGHTS_OUT - T['s3'])
put(fade(un, 0.05, 0.05), T['s3'], 0.40)
te = dark(f'{A}/Music/bgm_tension.ogg', 0.0, T['s10'] - (T['s6'] + 2.2))
put(fade(te, 0.6, 0.08), T['s6'] + 2.2, 0.46)
un2 = dark(f'{A}/Music/bgm_unease.ogg', 13.0, TOTAL - (T['s11'] + 0.4))
put(fade(un2, 1.2, 2.6), T['s11'] + 0.4, 0.42)
amb2 = norm(looped(f'{A}/Ambience/amb_night.ogg', 9.0, TOTAL - T['s12'])); put(fade(amb2, 0.8, 2.0), T['s12'], 0.16)

# 1 불
put(fade(sfx('ignite'), 0, 0.4), T['s1'] + 1.92, 0.42)
put(boom, T['s1'] + 3.3, 0.30); put(tick(), T['s1'] + 3.3, 0.16)
for k in (3.6, 4.2, 4.8): put(sfx('step'), T['s1'] + k, 0.22)
# 2 お盆
put(boom, T['s2'] + 0.2, 0.55)
put(riser[-int(1.45 * SR):], T['s2'] + 2.75 - 1.45, 0.30)
put(stab, T['s2'] + 2.75, 0.50); put(tick(0.1), T['s2'] + 2.75, 0.3); put(boom, T['s2'] + 2.85, 0.4)
# 3 선풍기
cl = sfx('clatter'); put(cl, T['s3'] + 1.1, 0.5); put(cl, T['s3'] + 1.55, 0.38); put(cl, T['s3'] + 2.0, 0.25)
# 4 벽시계·텔레비전
put(sfx('chime'), T['s4'] + 0.8, 0.5)
n = int(1.3 * SR); nz = rs.normal(0, 1, n)
nz = np.convolve(nz, np.ones(3) / 3, 'same') * (0.55 + 0.45 * (rs.random(n) > 0.02)) * np.exp(-np.arange(n) / (0.55 * SR))
nz = norm(np.stack([nz, np.roll(nz, 7)], 1)); put(fade(nz, 0.02, 0.3), T['s4'] + 3.0, 0.22)
put(tick(), T['s4'] + 2.0, 0.12)
# 5 창밖
put(boom, T['s5'] + 1.0, 0.42); put(tick(), T['s5'] + 1.0, 0.18); put(sfx('tap'), T['s5'] + 1.5, 0.4); put(sfx('tap'), T['s5'] + 1.85, 0.28)
# 6 정전
put(sfx('breaker'), LIGHTS_OUT, 0.42)
kn = sfx('knock'); put(kn, T['s6'] + 2.2, 0.45); put(boom, T['s6'] + 2.2, 0.5); put(tick(0.1), T['s6'] + 2.2, 0.2)
# 7 창으로
put(stab, T['s7'], 0.32); put(tick(), T['s7'], 0.25)
hb = sfx('heartbeat')
for k in (1.6, 2.65, 3.7, 4.75): put(hb, T['s7'] + k, 0.30)
put(kn, T['s7'] + 1.0, 0.36)
# 8 전화기
rg = fade(sfx('ring'), 0, 0.3); put(rg, T['s8'] + 0.8, 0.45); put(rg, T['s8'] + 2.6, 0.3)
put(tick(), T['s8'] + 0.95, 0.12)
# 9 빠른 장면
CUTS = [0.0, 1.0, 1.87, 2.62, 3.29, 3.84, 4.29, 4.76, 5.10, 5.40]; FL = [1.80, 3.22, 4.69]
for i, m in enumerate(CUTS): put(hb, T['s9'] + m, 0.34 + 0.035 * i)
for m in FL: put(stab, T['s9'] + m, 0.30); put(tick(), T['s9'] + m, 0.25)
put(kn, T['s9'] + 3.29, 0.4); put(kn, T['s9'] + 5.10, 0.42); put(boom, T['s9'] + 4.29, 0.4)
put(riser[-int(2.2 * SR):], T['s9'] + 5.65 - 2.2, 0.26)
# 10 정적 → 놀람
put(st, SCARE, 1.0); put(fade(sfx('breaker'), 0, 0.6), SCARE, 0.85); put(kn, SCARE, 0.6); put(boom, SCARE, 0.8)
# 11 문구
put(boom, T['s11'] + 0.4, 0.35)

peak = np.abs(mix).max(); mix *= 0.84 / peak
with wave.open('audio4.wav', 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
parts = dict(fire=(0, 5.4), card=(5.4, 9.2), day=(9.2, 24.6), blackout=(24.6, 40.6), montage=(40.6, 46.6), silence=(46.7, SCARE - 0.05), scare=(SCARE, SCARE + 0.6), end=(50.5, 60.6))
print('peak before norm %.2f' % peak, ' '.join('%s %.1f' % (k, 20 * np.log10(rms(mix[int(a * SR):int(b * SR)]))) for k, (a, b) in parts.items()))

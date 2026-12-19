#!/usr/bin/env python3
"""트레일러 소리: 게임에 들어 있는 음악·효과음만 쓴다(Assets/Audio). 출력 audio.wav (48kHz 스테레오)."""
import subprocess, numpy as np, wave, sys
SR = 48000; A = '/tmp/mj/Assets/Audio'; TOTAL = 64.5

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


T = dict(s1=0.0, s2=5.8, s3=9.2, s4=15.0, s5=21.8, s6=26.6, s7=32.0, s8=38.0, s9=44.4, s10=49.8, s11=53.7, s12=57.7)
LIGHTS_OUT = T['s6'] + 0.9; SCARE = T['s10'] + 2.75
MONT = [0.0, 1.15, 2.05, 2.90, 3.55, 4.15, 4.65]

# 음악: 알리기 곡 → (불이 나가며 끊김) → 정전 곡 → (정적) → 알리기 곡
un = looped(f'{A}/Music/bgm_unease.ogg', 6.0, LIGHTS_OUT + 0.15); un /= np.abs(un).max()
put(fade(un, 1.2, 0.15), 0.0, 0.40)
te = looped(f'{A}/Music/bgm_tension.ogg', 0.0, T['s10'] - (LIGHTS_OUT + 1.0)); te /= np.abs(te).max()
put(fade(te, 1.5, 0.3), LIGHTS_OUT + 1.0, 0.46)
un2 = looped(f'{A}/Music/bgm_unease.ogg', 13.0, TOTAL - (T['s11'] - 0.4)); un2 /= np.abs(un2).max()
put(fade(un2, 1.0, 2.8), T['s11'] - 0.4, 0.42)

# 효과음(게임 파일). 텔레비전 잡음만 파일이 없어(게임에서는 코드로 만든다) 여기서도 잡음을 만들어 쓴다.
cl = sfx('clatter'); put(cl, T['s1'] + 1.1, 0.5); put(cl, T['s1'] + 1.55, 0.38); put(cl, T['s1'] + 2.0, 0.25)
put(fade(sfx('ignite'), 0, 0.4), T['s3'] + 1.9, 0.4)
put(sfx('step'), T['s3'] + 3.3, 0.22); put(sfx('step'), T['s3'] + 3.9, 0.22); put(sfx('step'), T['s3'] + 4.5, 0.22)
put(sfx('chime'), T['s4'] + 0.8, 0.5)
rs = np.random.default_rng(3); n = int(1.3 * SR); nz = rs.normal(0, 1, n)
nz = np.convolve(nz, np.ones(3) / 3, 'same') * (0.55 + 0.45 * (rs.random(n) > 0.02)) * np.exp(-np.arange(n) / (0.55 * SR))
nz = np.stack([nz, np.roll(nz, 7)], 1); nz /= np.abs(nz).max()
put(fade(nz, 0.02, 0.3), T['s4'] + 3.2, 0.22)
put(sfx('tap'), T['s5'] + 1.0, 0.45); put(sfx('tap'), T['s5'] + 1.35, 0.3)
put(sfx('breaker'), LIGHTS_OUT, 0.42)
kn = sfx('knock'); put(kn, T['s6'] + 2.3, 0.45); put(kn, T['s7'] + 1.0, 0.42)
hb = sfx('heartbeat')
t = T['s7'] + 2.0
while t < T['s8'] - 0.5: put(hb, t, 0.26); t += 1.05                                      # 창으로 걸어가는 동안: 느린 심장 소리
rg = fade(sfx('ring'), 0, 0.3); put(rg, T['s8'] + 0.8, 0.45); put(rg, T['s8'] + 2.6, 0.3)   # 전화기
for i, m in enumerate(MONT): put(hb, T['s9'] + m, 0.36 + 0.045 * i)                          # 빠른 장면: 컷마다 심장 소리
put(kn, T['s9'] + MONT[4], 0.4)
put(sfx('sting'), SCARE, 1.0); put(fade(sfx('breaker'), 0, 0.6), SCARE, 0.85); put(kn, SCARE, 0.6)

peak = np.abs(mix).max(); mix *= 0.84 / peak
with wave.open('audio.wav', 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
parts = ((0, 5.8), (5.8, 15), (15, 26.6), (26.6, 32), (32, 38), (38, 44.4), (44.4, 49.8), (49.9, SCARE - 0.05), (SCARE, SCARE + 0.6), (53.7, 64.5))
print('peak before norm %.2f' % peak, 'rms by part(dB):', ' '.join('%.1f' % (20 * np.log10(rms(mix[int(a * SR):int(b * SR)]))) for a, b in parts))

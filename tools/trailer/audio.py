#!/usr/bin/env python3
"""트레일러 소리: 게임에 들어 있는 음악·효과음만 쓴다(Assets/Audio). 출력 audio.wav (48kHz 스테레오)."""
import subprocess, numpy as np, wave, sys
SR = 48000; A = '/tmp/mj/Assets/Audio'; TOTAL = float(sys.argv[1]) if len(sys.argv) > 1 else 63.0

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

T = dict(s01=0.00, s02=4.97, s03=8.27, s04=12.10, s05=15.97, s06=21.93, s07=24.73, s08=29.70, s10=35.30, s09=37.90, s11=43.07, s12=46.23, s13=48.83, s14=51.40, s15=52.70, s16=56.50)
LIGHTS_OUT = T['s08'] + 2.5; SCARE = T['s13'] + 2.12

# 음악: 알리기 곡 → (불이 나가며 끊김) → 정전 곡 → (정적) → 알리기 곡의 콧노래
un = looped(f'{A}/Music/bgm_unease.ogg', 6.0, LIGHTS_OUT + 0.15); un /= np.abs(un).max()
put(fade(un, 1.2, 0.15), 0.0, 0.40)
te = looped(f'{A}/Music/bgm_tension.ogg', 0.0, T['s13'] - (LIGHTS_OUT + 1.2)); te /= np.abs(te).max()
put(fade(te, 1.5, 0.25), LIGHTS_OUT + 1.2, 0.46)
un2 = looped(f'{A}/Music/bgm_unease.ogg', 13.0, TOTAL - (T['s15'] - 0.5)); un2 /= np.abs(un2).max()
put(fade(un2, 1.0, 2.6), T['s15'] - 0.5, 0.42)

# 효과음
cl = sfx('clatter'); put(cl, T['s01'] + 1.05, 0.5); put(cl, T['s01'] + 1.5, 0.38)                 # 선풍기
put(fade(sfx('ignite'), 0, 0.4), T['s03'] + 1.5, 0.4)                                             # 마중불
put(sfx('chime'), T['s05'] + 0.8, 0.5)                                                             # 벽시계
put(sfx('breaker'), LIGHTS_OUT, 0.42)                                                              # 불이 나감
kn = sfx('knock'); put(kn, T['s10'] + 0.3, 0.45); put(kn, T['s11'] + 0.1, 0.5)                      # 창을 두드림
put(fade(sfx('ring'), 0, 0.3), T['s09'] + 0.3, 0.45)                                               # 전화기
hb = sfx('heartbeat')
t = T['s11'] + 0.9; gap = 0.95; g = 0.3
while t < SCARE - 0.75:                                                                            # 심장 소리: 점점 빠르고 크게, 놀람 직전에 멎는다
    put(hb, t, g); t += gap; gap = max(0.52, gap * 0.9); g = min(0.62, g + 0.05)
put(sfx('sting'), SCARE, 1.0); put(fade(sfx('breaker'), 0, 0.6), SCARE, 0.85); put(kn, SCARE, 0.6)                                                                      # 창밖 그림

peak = np.abs(mix).max(); mix *= 0.84 / peak                                                       # 최대 -1.5dBFS
with wave.open('audio.wav', 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
sec = [rms(mix[int(a * SR):int(b * SR)]) for a, b in ((0, 5), (5, 16), (16, 30), (30, 36), (36, 43), (43, 48.8), (48.8, 50.9), (50.9, 52.7), (52.7, 63))]
print('peak before norm %.2f' % peak, 'rms by part(dB):', ' '.join('%.1f' % (20 * np.log10(s)) for s in sec))

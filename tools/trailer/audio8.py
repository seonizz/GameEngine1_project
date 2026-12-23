#!/usr/bin/env python3
"""트레일러 소리: 게임에 들어 있는 음악·효과음만 쓴다(Assets/Audio). 출력 audio.wav (48kHz 스테레오)."""
import subprocess, numpy as np, wave, sys
SR = 48000; A = '/tmp/mj/Assets/Audio'; TOTAL = 72.3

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



T = dict(fire=0.0, obon=5.0, cgA=8.4, ch1=10.8, ch2=13.0, cgC=15.8, pre=18.2, c2=19.4, fan=21.6, clock=25.2, tv=27.8, glimpse=30.0, ch3=34.0, cgB=36.2, out=39.0, pull=43.2, phone=48.2, mont=52.8, scare=58.4, cgD=60.9, c3=63.5, title=66.3)
LIGHTS_OUT = T['out'] + 0.75; SCARE = T['scare'] + 1.35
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


# 바탕: 풀벌레 → お盆 카드에서 끊김 → 알리기 곡(한 음 낮춤) → 불이 나가며 끊김 → 정전 곡 → 정적 → 알리기 곡
put(fade(norm(looped(f'{A}/Ambience/amb_night.ogg', 2.0, T['obon'])), 1.0, 0.03), 0.0, 0.30)
put(fade(dark(f'{A}/Music/bgm_unease.ogg', 6.0, LIGHTS_OUT - T['cgA']), 1.2, 0.05), T['cgA'], 0.40)
put(fade(dark(f'{A}/Music/bgm_tension.ogg', 0.0, T['scare'] - (T['out'] + 2.2)), 0.6, 0.08), T['out'] + 2.2, 0.46)
put(fade(dark(f'{A}/Music/bgm_unease.ogg', 13.0, TOTAL - (T['cgD'] + 0.3)), 1.2, 2.6), T['cgD'] + 0.3, 0.42)
put(fade(norm(looped(f'{A}/Ambience/amb_night.ogg', 9.0, TOTAL - T['title'])), 0.8, 2.0), T['title'], 0.16)

put(fade(sfx('ignite'), 0, 0.4), T['fire'] + 1.92, 0.42)
put(boom, T['fire'] + 3.3, 0.34)
for k in (3.5, 4.05, 4.6): put(sfx('step'), T['fire'] + k, 0.24)
put(boom, T['obon'] + 0.2, 0.55)
put(riser[-int(1.4 * SR):], T['obon'] + 2.45 - 1.4, 0.30)
put(stab, T['obon'] + 2.45, 0.50); put(tick(0.1), T['obon'] + 2.45, 0.3); put(boom, T['obon'] + 2.55, 0.4)
put(boom, T['ch1'] + 0.05, 0.30); put(boom, T['ch2'] + 0.05, 0.30); put(boom, T['c2'] + 0.15, 0.30); put(boom, T['c2'] + 0.6, 0.22)
put(boom, T['ch3'] + 0.1, 0.5); put(sfx('knock'), T['ch3'] + 0.1, 0.4); put(tick(0.1), T['ch3'] + 0.1, 0.22)
cl = sfx('clatter'); put(cl, T['fan'] + 0.05, 0.5); put(cl, T['fan'] + 0.5, 0.38); put(cl, T['fan'] + 0.95, 0.25)
put(sfx('chime'), T['clock'] + 0.2, 0.5)
n = int(1.3 * SR); nz = rs.normal(0, 1, n)
nz = np.convolve(nz, np.ones(3) / 3, 'same') * (0.55 + 0.45 * (rs.random(n) > 0.02)) * np.exp(-np.arange(n) / (0.55 * SR))
put(fade(norm(np.stack([nz, np.roll(nz, 7)], 1)), 0.02, 0.3), T['tv'] + 0.2, 0.22)
put(boom, T['glimpse'] + 1.4, 0.45); put(sfx('tap'), T['glimpse'] + 1.9, 0.4); put(sfx('tap'), T['glimpse'] + 2.25, 0.28)
put(sfx('breaker'), LIGHTS_OUT, 0.42)
kn = sfx('knock'); put(kn, T['out'] + 2.2, 0.45); put(boom, T['out'] + 2.2, 0.5)
hb = sfx('heartbeat')
for k in (0.8, 1.85, 2.9, 3.95): put(hb, T['pull'] + k, 0.30)
put(kn, T['pull'] + 0.9, 0.34)
rg = fade(sfx('ring'), 0, 0.3); put(rg, T['phone'] + 0.8, 0.45); put(rg, T['phone'] + 2.6, 0.3)
CUTS = [0.0, 1.0, 1.87, 2.62, 3.29, 3.84, 4.29, 4.76, 5.10, 5.40]; FL = [1.80, 3.22, 4.69]
for i, m in enumerate(CUTS): put(hb, T['mont'] + m, 0.34 + 0.035 * i)
for m in FL: put(stab, T['mont'] + m, 0.30); put(tick(), T['mont'] + m, 0.25)
put(kn, T['mont'] + 3.29, 0.4); put(kn, T['mont'] + 5.10, 0.42); put(boom, T['mont'] + 4.29, 0.4)
put(riser[-int(2.2 * SR):], T['mont'] + 5.6 - 2.2, 0.26)
put(st, SCARE, 1.0); put(fade(sfx('breaker'), 0, 0.6), SCARE, 0.85); put(kn, SCARE, 0.6); put(boom, SCARE, 0.8)
put(boom, T['c3'] + 0.3, 0.35)

# 스토리 컷 네 장: 불 붙는 소리, 낮은 쿵, 창을 두드리는 소리, 심장 소리
put(boom, T['cgA'] + 0.05, 0.28); put(fade(sfx('ignite'), 0, 0.4), T['cgA'] + 0.3, 0.20)
put(boom, T['cgC'] + 0.05, 0.28)
put(boom, T['cgB'] + 0.1, 0.5); put(sfx('tap'), T['cgB'] + 0.9, 0.36); put(sfx('tap'), T['cgB'] + 1.25, 0.26); put(sfx('tap'), T['cgB'] + 1.95, 0.3)
put(boom, T['cgD'] + 0.3, 0.38); put(hb, T['cgD'] + 0.5, 0.3); put(hb, T['cgD'] + 1.55, 0.3)

peak = np.abs(mix).max(); mix *= 0.84 / peak
with wave.open('audio8.wav', 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype(np.int16).tobytes())
print('peak before norm %.2f' % peak, 'scare rms %.1f' % (20 * np.log10(rms(mix[int(SCARE * SR):int((SCARE + 0.6) * SR)]))), 'silence %.1f' % (20 * np.log10(rms(mix[int((T['scare'] + 0.1) * SR):int((SCARE - 0.05) * SR)]))))

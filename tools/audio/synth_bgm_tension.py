#!/usr/bin/env python3
"""무서운 배경 음악 두 곡을 코드로 만든다(ADR 0030). 외부 소리 파일을 쓰지 않는다. 놀라게 하는 큰 소리는 넣지 않는다.

  python3 tools/audio/synth_bgm_tension.py <출력 폴더>

bgm_unease.wav  알리기(64초 되풀이)
  - 아주 낮은 지속음 두 개가 0.4Hz 차이로 울려 소리가 느리게 커졌다 작아진다(맥놀이)
  - 그 위로 증4도(레-라♭)가 가끔 스며든다
  - 조율이 조금 낮은 오르골 소리가 미야코부시 음계로 드문드문 울리고, 몇 음은 끝이 아래로 처진다
  - 멀리서 누가 콧노래로 자장가 같은 가락을 부르다 중간에 그친다(두 번)
  - 귀울림 같은 아주 가는 높은 음, 숨 같은 잡음
bgm_tension.wav 정전(48초 되풀이)
  - 반음·증4도로 부딪히는 낮은 화음(레-미♭-라♭)이 빠르게 맥놀이친다
  - 끝없이 올라가는 것처럼 들리는 음(셰퍼드 음)이 낮게 깔린다: 한 바퀴에 한 옥타브씩 오르는 소리를 옥타브 간격으로 겹친 것
  - 높은 현이 떨며 반음 부딪힘으로 커졌다 작아진다
  - 거꾸로 돌린 오르골 소리(작게 시작해 커지다 끊긴다), 속삭임 같은 잡음, 콧노래가 증4도 낮게 한 번
  - 불규칙한 간격으로 멀리서 둔하게 울리는 소리
지속음의 주파수는 모두 되풀이 길이에 딱 맞는 값(1/길이의 배수)이라 이음매가 없다. 난수 씨앗이 고정이라 늘 같은 파일이 나온다.
"""
import sys, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(31)
TAIL = 6.0

def taxis(sec): return np.arange(int(sec * SR)) / SR
def snap(f, L): return round(f * L) / L                       # 되풀이 길이에 정수 번 들어가는 주파수로 맞춘다
def env(n, a, r):
    e = np.ones(n); a = int(a * SR); r = int(r * SR)
    if a: e[:a] = np.linspace(0, 1, a)
    if r: e[-r:] *= np.linspace(1, 0, r)
    return e

def bandnoise(sec, lo, hi):
    n = int(sec * SR); X = np.fft.rfft(rng.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    X[(f < lo) | (f > hi)] = 0
    y = np.fft.irfft(X, n); return y / (np.abs(y).max() + 1e-9)

def reverb(x, wet, sec=3.2, damp=2.0):
    n_ir = int(sec * SR); tt = np.arange(n_ir) / SR
    ir = rng.standard_normal(n_ir) * np.exp(-tt * damp); ir[:int(0.03 * SR)] = 0
    N = 1 << (len(x) + n_ir - 1).bit_length()
    y = np.fft.irfft(np.fft.rfft(x, N) * np.fft.rfft(ir, N), N)[:len(x)]
    y *= np.abs(x).max() / (np.abs(y).max() + 1e-9)
    return (1 - wet) * x + wet * y

def add(buf, x, at, gain=1.0):
    i = int(at * SR)
    if i >= len(buf): return
    j = min(len(buf), i + len(x)); buf[i:j] += x[:j - i] * gain

def pan_add(L, R, x, at, pan, gain=1.0):
    add(L, x, at, gain * np.cos(pan * np.pi / 2)); add(R, x, at, gain * np.sin(pan * np.pi / 2))

def loopify(x, loop):
    """loop+TAIL초 소리를 loop초 고리로: 끝을 넘긴 부분이 줄어드는 동안 처음이 커진다(지속음은 주기가 맞아 그대로 이어진다)."""
    Ln = int(loop * SR); T = int(TAIL * SR); f = np.linspace(0, 1, T)
    y = x[:Ln].copy(); y[:T] = x[:T] * f + x[Ln:Ln + T] * (1 - f); return y

def write(path, L, R):
    peak = max(np.abs(L).max(), np.abs(R).max()) + 1e-9
    d = np.stack([L, R], 1) / peak * 0.7
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((d * 32767).astype(np.int16).tobytes())

# 미야코부시 음계(레 기준): 레 미♭ 솔 라 시♭
D4, Eb4, G4, A4, Bb4, D5, Eb5 = 293.66, 311.13, 392.0, 440.0, 466.16, 587.33, 622.25

def musicbox(freq, sec=4.5, droop=0.0, flat=0.985):
    """오르골 한 음: 배음이 조금 어긋난 사인파들이 빠르게 줄어든다. flat만큼 조율이 낮고, droop(반음 수)만큼 끝이 아래로 처진다."""
    t = taxis(sec); f = freq * flat * 2 ** (-droop / 12 * np.clip((t - 0.4) / (sec - 0.4), 0, 1) ** 1.5)
    ph = 2 * np.pi * np.cumsum(f) / SR; out = np.zeros_like(t)
    for mult, amp, dec in ((1, 1.0, 1.3), (2.01, 0.45, 2.2), (3.02, 0.2, 3.5), (5.4, 0.12, 6.0)):
        out += amp * np.sin(ph * mult) * np.exp(-t * dec)
    out[:int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR)); return out

def hum(notes, transpose=1.0):
    """콧노래: (주파수, 길이) 목록을 한 숨에 이어 부른다. 배음을 '음' 소리의 포먼트(300Hz·900Hz 근처)로 눌러 닫힌 입소리처럼 만든다."""
    total = sum(d for _, d in notes); t = taxis(total); f = np.zeros_like(t); amp = np.zeros_like(t); at = 0.0; prev = None
    for fr, d in notes:
        i, j = int(at * SR), int((at + d) * SR); seg = np.full(j - i, fr * transpose)
        if prev is not None:                                       # 음과 음 사이를 미끄러지듯 잇는다
            g = min(j - i, int(0.18 * SR)); seg[:g] = prev + (fr * transpose - prev) * (1 - np.cos(np.linspace(0, np.pi, g))) / 2
        f[i:j] = seg; amp[i:j] = 0.75 + 0.25 * np.sin(np.linspace(0, np.pi, j - i)); prev = fr * transpose; at += d
    f *= 1 + 0.006 * np.sin(2 * np.pi * 5.1 * t + 0.5) * np.clip(t / 1.5, 0, 1)     # 떨림은 조금 뒤에 붙는다
    f *= 1 + 0.002 * np.cumsum(rng.standard_normal(len(t))) / np.sqrt(SR)           # 사람 목소리의 미세한 흔들림
    ph = 2 * np.pi * np.cumsum(f) / SR; out = np.zeros_like(t); fm = float(np.mean(f))
    for h in range(1, 11):
        fh = h * fm
        w = np.exp(-((fh - 300) / 260) ** 2) + 0.35 * np.exp(-((fh - 900) / 320) ** 2) + 0.03
        out += w / h ** 0.5 * np.sin(h * ph)
    return out * amp * env(len(t), 0.9, 1.4)

def sub_drone(t, L, f, beat):
    a, b = snap(f, L), snap(f + beat, L)
    return np.sin(2 * np.pi * a * t) + np.sin(2 * np.pi * b * t) + 0.4 * np.sin(2 * np.pi * snap(2 * f, L) * t + 0.7)

def unease(path):
    LOOP = 64.0; t = taxis(LOOP + TAIL); n = len(t)
    Lb = np.zeros(n); Rb = np.zeros(n)
    drone = sub_drone(t, LOOP, 36.71, 0.4) * 0.07 + sub_drone(t, LOOP, 73.42, 0.25) * 0.11 + sub_drone(t, LOOP, 146.83, 0.3) * 0.035   # 작은 스피커는 60Hz 아래를 못 내므로 한 옥타브 위에도 깐다
    tri = (np.sin(2 * np.pi * snap(146.83, LOOP) * t) + np.sin(2 * np.pi * snap(207.65, LOOP) * t)) * 0.1      # 레3 + 라♭3
    tri *= np.clip(np.sin(2 * np.pi * t / 32.0 - 0.6), 0, 1) ** 2
    ring = np.sin(2 * np.pi * snap(3136.0, LOOP) * t) * 0.006 * np.clip(np.sin(2 * np.pi * t / 21.3333 + 1.0), 0, 1) ** 3   # 귀울림
    Lb += drone + tri + ring; Rb += drone + tri * 0.9 + ring * 1.1
    wetL = np.zeros(n); wetR = np.zeros(n)
    box = ((8, A4, 0, .35), (9.6, Bb4, 0, .6), (12.4, A4, 0.6, .45), (22, D5, 0, .7), (23.5, Bb4, 0, .3), (25.2, G4, 0, .55), (27.5, Eb4, 1.0, .4),
           (41, A4, 0, .6), (42.3, Bb4, 0, .4), (44.8, Eb5, 0, .65), (47.2, D5, 1.4, .5), (57, D4, 0.8, .45))
    for at, f, droop, pan in box: pan_add(wetL, wetR, musicbox(f, 4.5, droop), at, pan, 0.5)
    lull = [(A4, 1.6), (Bb4, 1.2), (A4, 1.4), (G4, 2.2), (Eb4, 1.8), (D4, 3.0)]
    pan_add(wetL, wetR, hum(lull), 14.0, 0.7, 0.3)
    pan_add(wetL, wetR, hum(lull[:4]), 49.5, 0.25, 0.24)               # 두 번째는 가락 중간에서 그친다
    for at in (6, 31, 53):
        b = bandnoise(5.0, 250, 1100) * env(int(5 * SR), 2.2, 2.4); pan_add(wetL, wetR, b, at, rng.uniform(0.2, 0.8), 0.12)
    Lm = Lb + reverb(wetL, 0.65, 4.0, 1.5); Rm = Rb + reverb(wetR, 0.65, 4.0, 1.5)
    write(path, loopify(Lm, LOOP), loopify(Rm, LOOP))

def shepard(t, L, base=55.0, octaves=6, center=220.0, width=1.1):
    """끝없이 올라가는 음: k번째 소리의 주파수는 base·2^(k + t/L). 위상을 식으로 구해 t와 t+L에서 소리가 똑같다."""
    out = np.zeros_like(t)
    for k in range(octaves):
        f = base * 2 ** (k + t / L)
        ph = 2 * np.pi * base * L / np.log(2) * 2 ** (k + t / L)
        out += np.exp(-(np.log2(f / center) / width) ** 2) * np.sin(ph)
    return out

def tension(path):
    LOOP = 48.0; t = taxis(LOOP + TAIL); n = len(t)
    low = sub_drone(t, LOOP, 36.71, 0.9) * 0.07 + sub_drone(t, LOOP, 73.42, 0.6) * 0.1 + sub_drone(t, LOOP, 146.83, 0.7) * 0.03
    low += 0.09 * np.sin(2 * np.pi * snap(77.78, LOOP) * t) + 0.08 * np.sin(2 * np.pi * snap(103.83, LOOP) * t) + 0.03 * np.sin(2 * np.pi * snap(155.56, LOOP) * t)   # 미♭2, 라♭2
    rise = shepard(t, LOOP) * 0.075 * (0.8 + 0.2 * np.sin(2 * np.pi * snap(5.5, LOOP) * t))
    hi = sum(np.sin(2 * np.pi * snap(f, LOOP) * t + p) for f, p in ((1174.66, 0), (1244.51, 1.3), (1661.22, 2.1)))   # 레6·미♭6·라♭6
    hi *= (0.55 + 0.45 * np.sin(2 * np.pi * snap(8.0, LOOP) * t)) * np.clip(np.sin(2 * np.pi * t / 16.0 - 0.8), 0, 1) ** 2 * 0.03
    Lb = low + rise + hi * 0.8; Rb = low + rise * 0.95 + hi * 1.2
    wetL = np.zeros(n); wetR = np.zeros(n)
    for at, f, pan in ((9, A4, .3), (19.5, Eb4, .7), (30, Bb4, .4), (40.5, D4, .65)):     # 거꾸로 돌린 오르골
        r = musicbox(f, 3.2, 0.5)[::-1].copy(); r[-int(0.02 * SR):] *= np.linspace(1, 0, int(0.02 * SR))
        pan_add(wetL, wetR, r, at, pan, 0.4)
    for at, pan in ((7, .15), (24, .85), (37, .3)):                                         # 속삭임: 잡음을 말소리 빠르기로 끊는다
        d = 4.0; w = bandnoise(d, 1500, 4200); tt = taxis(d)
        syl = np.clip(np.sin(2 * np.pi * (4.3 + 1.2 * np.sin(2 * np.pi * 0.31 * tt)) * tt), 0, 1) ** 2
        pan_add(wetL, wetR, w * syl * env(len(w), 1.2, 1.6), at, pan, 0.09)
    pan_add(wetL, wetR, hum([(A4, 2.0), (Bb4, 1.5), (A4, 1.8), (G4, 2.6), (Eb4, 3.2)], 2 ** (-6 / 12)), 26.0, 0.55, 0.26)   # 증4도 낮은 콧노래
    bt = taxis(1.2); thud = np.sin(2 * np.pi * (38 + 22 * np.exp(-bt * 18)) * bt) * np.exp(-bt * 5)
    for at in (6.5, 13.8, 17.1, 28.4, 35.0, 38.2, 45.3): pan_add(wetL, wetR, thud, at, 0.5, 0.22)   # 불규칙하게, 멀리서
    Lm = Lb + reverb(wetL, 0.6, 3.6, 1.7); Rm = Rb + reverb(wetR, 0.6, 3.6, 1.7)
    write(path, loopify(Lm, LOOP), loopify(Rm, LOOP))

if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    unease(f"{out}/bgm_unease.wav"); tension(f"{out}/bgm_tension.wav")

#!/usr/bin/env python3
"""집 안 배경 음악(bgm_game)을 코드로 만든다. 외부 소리 파일을 쓰지 않는다.

  python3 tools/audio/synth_bgm_game.py out.wav

구성: 낮은 5도 화음의 긴 소리(레 2·라 2·레 3) 위에, 뜯는 현 소리(Karplus-Strong 합성)가
미야코부시 음계(레·미♭·솔·라·시♭)로 드문드문 울린다. 48초 길이이고, 끝의 울림을 처음에 겹쳐
이음매 없이 되풀이된다. 난수 씨앗이 고정이라 실행할 때마다 같은 파일이 나온다.
"""
import sys, wave
import numpy as np

SR = 44100
LOOP = 48.0            # 되풀이 길이(초)
TAIL = 8.0             # 끝의 울림을 처음에 겹칠 길이(초)
rng = np.random.default_rng(13)

def pluck(freq, seconds, bright=0.5, decay=0.996):
    """Karplus-Strong: 한 주기 길이의 잡음을 되먹이며 평균을 내면 뜯는 현 소리가 된다."""
    n = int(round(SR / freq))
    period = rng.uniform(-1, 1, n)
    for _ in range(int(2 + (1 - bright) * 6)):          # 처음 잡음을 부드럽게(밝기 조절)
        period = 0.5 * (period + np.roll(period, 1))
    period -= period.mean()
    out = np.empty(int(seconds * SR) + n)
    for i in range(0, len(out), n):
        out[i:i + n] = period[:len(out) - i]
        period = decay * 0.5 * (period + np.roll(period, 1))
    out = out[:int(seconds * SR)]
    out[:64] *= np.linspace(0, 1, 64)
    return out / (np.abs(out).max() + 1e-9)

def comb(x, delay, g):
    y = x.copy()
    for i in range(delay, len(y), delay):
        seg = y[i:i + delay]
        seg += g * y[i - delay:i - delay + len(seg)]
    return y

def allpass(x, delay, g):
    y = np.zeros_like(x)
    for i in range(0, len(x), delay):
        seg = slice(i, min(i + delay, len(x)))
        m = seg.stop - seg.start
        xd = x[i - delay:i - delay + m] if i >= delay else np.zeros(m)
        yd = y[i - delay:i - delay + m] if i >= delay else np.zeros(m)
        y[seg] = -g * x[seg] + xd + g * yd
    return y

def reverb(x, shift):
    wet = sum(comb(x, d + shift, 0.86) for d in (1557, 1617, 1491, 1422)) / 4
    wet = allpass(wet, 225 + shift // 3, 0.5)
    return allpass(wet, 556 + shift // 2, 0.5)

D3, A3, D4, Eb4, G4, A4, Bb4, D5 = 146.83, 220.0, 293.66, 311.13, 392.0, 440.0, 466.16, 587.33
# (시작 시각(초), 음, 세기, 좌우 위치 0~1)
NOTES = [
    (0.0, D4, 0.9, 0.45), (0.0, D3, 0.5, 0.5), (3.0, A4, 0.6, 0.6), (4.5, Bb4, 0.7, 0.62), (6.0, A4, 0.5, 0.58),
    (10.0, G4, 0.6, 0.4), (12.0, Eb4, 0.7, 0.38), (13.5, D4, 0.8, 0.42), (16.0, D3, 0.5, 0.5),
    (19.0, D5, 0.55, 0.66), (21.0, Bb4, 0.6, 0.62), (22.5, A4, 0.65, 0.58), (26.0, G4, 0.5, 0.4), (27.5, A4, 0.6, 0.45),
    (31.0, Eb4, 0.75, 0.36), (32.5, D4, 0.8, 0.42), (32.5, D3, 0.5, 0.5), (37.0, A3, 0.7, 0.55),
    (40.0, D4, 0.6, 0.45), (41.5, Eb4, 0.55, 0.4), (43.0, D4, 0.7, 0.44),
]

total = int((LOOP + TAIL) * SR)
dry = np.zeros((total, 2))
for t, f, vel, pan in NOTES:
    s = pluck(f, 6.0, bright=0.35 + 0.3 * vel) * vel
    a = int(t * SR)
    dry[a:a + len(s), 0] += s * np.cos(pan * np.pi / 2)
    dry[a:a + len(s), 1] += s * np.sin(pan * np.pi / 2)
mix = np.stack([0.55 * dry[:, 0] + 0.6 * reverb(dry[:, 0], 0), 0.55 * dry[:, 1] + 0.6 * reverb(dry[:, 1], 23)], axis=1)

n = int(LOOP * SR)
loop = mix[:n].copy()
loop[:total - n] += mix[n:]                              # 끝의 울림을 처음에 겹친다(이음매 없이 되풀이)

# 긴 소리: 주파수를 1/LOOP Hz의 배수로 맞춰 되풀이 지점에서 위상이 이어지게 한다
t = np.arange(n) / SR
q = lambda f: round(f * LOOP) / LOOP
pad = np.zeros((n, 2))
for f, amp in ((73.42, 1.0), (110.0, 0.7), (146.83, 0.5)):
    for det, side in ((-0.19, 0), (0.19, 1)):
        tone = sum(np.sin(2 * np.pi * q((f + det) * h) * t) / h ** 2 for h in (1, 2, 3, 4))
        pad[:, side] += amp * tone
swell = 0.65 + 0.35 * np.sin(2 * np.pi * (3 / LOOP) * t - np.pi / 2)   # 16초 주기로 부풀었다 가라앉는다
pad *= swell[:, None]
out = loop / np.abs(loop).max() + 0.22 * pad / np.abs(pad).max()
out *= 0.7 / np.abs(out).max()

with wave.open(sys.argv[1] if len(sys.argv) > 1 else "bgm_game.wav", "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((out * 32767).astype("<i2").tobytes())

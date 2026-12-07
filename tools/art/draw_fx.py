#!/usr/bin/env python3
"""불꽃·등롱 불빛을 코드로 그린다(UI 그림은 tools/art/draw_ui.py)(생성 AI를 쓰지 않는다). 난수 씨앗 고정.

  python3 tools/art/draw_fx.py            # Assets/Art/Fx/flame_0..3.png, lantern_lit_0..1.png
"""
import math, os, random
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
FX = os.path.join(ROOT, "Assets", "Art", "Fx")
UI = os.path.join(ROOT, "Assets", "Art", "UI")
PROPS = os.path.join(ROOT, "Assets", "Art", "Props")
os.makedirs(FX, exist_ok=True); os.makedirs(UI, exist_ok=True)

OUTER, MID, INNER, CORE = (196, 62, 24, 255), (236, 122, 32, 255), (255, 196, 74, 255), (255, 244, 190, 255)
EMBER = (255, 170, 60, 255)

def flame(frame):
    """32x48. 불꽃 밑동은 아래에서 16px 위(칸 가운데). 프레임마다 끝이 좌우로 흔들리고 높이가 달라진다."""
    rnd = random.Random(100 + frame)
    im = Image.new("RGBA", (32, 48), (0, 0, 0, 0)); px = im.load()
    base_y, cx = 32, 16
    sway = [0.0, 1.6, 0.3, -1.7][frame]
    height = [22, 25, 21, 24][frame]
    for layer, (color, wk, hk) in enumerate(((OUTER, 1.0, 1.0), (MID, 0.72, 0.8), (INNER, 0.46, 0.58), (CORE, 0.22, 0.32))):
        h = height * hk
        for y in range(int(h) + 1):
            t = y / h                                     # 0 = 밑동, 1 = 끝
            half = 6.2 * wk * (math.sin(math.pi * min(1.0, t * 1.15 + 0.12)) ** 0.8) * (1 - t) ** 0.35
            x0 = cx + sway * t * t + math.sin((t * 5 + frame * 1.7)) * 0.6 * t
            for x in range(int(round(x0 - half)), int(round(x0 + half)) + 1):
                if 0 <= x < 32 and 0 <= base_y - y < 48: px[x, base_y - y] = color
    for _ in range(3):                                    # 불티
        x, y = cx + rnd.randint(-6, 6), base_y - height - rnd.randint(1, 7)
        if 0 <= x < 32 and 0 <= y < 48: px[x, y] = EMBER
    return im

for i in range(4): flame(i).save(os.path.join(FX, f"flame_{i}.png"))

# 불 켜진 등롱: 등롱 그림의 밝은 종이 부분만 따뜻한 색으로 밝힌다(같은 크기라 그대로 겹쳐 그린다)
src = Image.open(os.path.join(PROPS, "lantern.png")).convert("RGBA")
for i, gain in enumerate((1.0, 0.88)):
    im = Image.new("RGBA", src.size, (0, 0, 0, 0)); o = im.load(); s = src.load()
    w, h = src.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = s[x, y]
            lum = (r * 3 + g * 4 + b) / 8
            if a < 128 or lum < 120: continue             # 종이(밝은 부분)만
            d = math.hypot((x - w / 2) / 9.0, (y - 20) / 13.0)   # 가운데(촛불)에서 멀수록 덜 밝다
            k = max(0.0, 1.0 - 0.55 * d) * gain
            o[x, y] = (255, int(150 + 90 * k), int(40 + 110 * k), int(120 + 135 * k))
    im.save(os.path.join(FX, f"lantern_lit_{i}.png"))

print("ok")

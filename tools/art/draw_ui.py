#!/usr/bin/env python3
"""UI 한 벌(창·띠·선택 막대·게이지·아이콘)을 코드로 그린다. 생성 AI를 쓰지 않는다 (ADR 0024).

  python3 tools/art/draw_ui.py        # Assets/Art/UI/*.png

생김새: "옛 게임기의 화면 표시"를 요즘 방식으로 정리한 것.
  - 옛 것: 1픽셀 선, 픽셀 커서(▶)·픽셀 불꽃, 모서리의 꺾쇠 표시, 픽셀 글꼴(Galmuri11, 씬 빌더가 연결).
  - 요즘 것: 그라데이션·광택·둥근 모서리를 쓰지 않는 평평한 면, 색은 세 가지(먹색·뼈색·불씨 빨강)뿐,
    선은 옅게 하고 강조는 빨강 하나로만 한다.
모든 선은 화면 픽셀과 1:1로 맞춰 그린다(늘려 그리지 않는다). 가져올 때 100 PPU·Bilinear.
9조각 테두리 값은 HouseSceneBuilder의 SetSkin 호출과 맞춘다. 창(window)은 둘레 16픽셀이 그림자 자리다(HouseUI.SkinMargin).
(ADR 0019·0022의 금색 그라데이션 그림과 recolor_ui.py는 이 스크립트로 대체되었다.)
"""
import os
from PIL import Image, ImageDraw, ImageFilter

UI = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Art", "UI")
os.makedirs(UI, exist_ok=True)

INK = (12, 9, 10)          # 먹색(면)
BONE = (233, 225, 210)     # 뼈색(선·글자)
RED = (206, 58, 40)        # 불씨 빨강(강조 하나)


def rgba(c, a):
    return (c[0], c[1], c[2], int(round(255 * a)))


def save(im, name):
    im.save(os.path.join(UI, name + ".png"))


def brackets(d, x0, y0, x1, y1, length, color, inset=0):
    """사각형 네 모서리에 꺾쇠(ㄱ 모양) 표시를 1픽셀로 그린다."""
    x0 += inset; y0 += inset; x1 -= inset; y1 -= inset
    for (cx, cy, sx, sy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        d.line([(cx, cy), (cx + sx * (length - 1), cy)], fill=color)
        d.line([(cx, cy), (cx, cy + sy * (length - 1))], fill=color)


def panel(size, margin, fill_a, shadow, tick, line_a=0.20):
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    x0, y0, x1, y1 = margin, margin, size - margin - 1, size - margin - 1
    if shadow:                                                  # 아래로 조금 내린 부드러운 그림자(면을 바탕에서 띄운다)
        sh = Image.new("L", (size, size), 0)
        ImageDraw.Draw(sh).rectangle([x0, y0 + 3, x1, y1 + 3], fill=150)
        sh = sh.filter(ImageFilter.GaussianBlur(6))
        im.paste(Image.new("RGBA", (size, size), (0, 0, 0, 255)), (0, 0), sh)
    d = ImageDraw.Draw(im)
    if fill_a > 0:
        d.rectangle([x0, y0, x1, y1], fill=rgba(INK, fill_a))
    # 12/13(ADR 0028): 바깥 선 + 꺾쇠 + 빨간 점이 겹쳐 어수선했다. 선을 쓰면 꺾쇠를 빼고, 선이 없으면 옅은 꺾쇠만 둔다. 빨간 점은 없앤다
    if line_a > 0:
        d.rectangle([x0, y0, x1, y1], outline=rgba(BONE, line_a))
    else:
        brackets(d, x0, y0, x1, y1, tick, rgba(BONE, 0.5), inset=3)
    return im


# 창(대사·메뉴·도움말): 128, 둘레 16은 그림자. 9조각 48
save(panel(128, 16, 0.94, True, 10, line_a=0), "window")
# 미니맵 틀: 면 없이 선과 꺾쇠만. 9조각 20
save(panel(64, 4, 0.0, False, 7, line_a=0.25), "frame")

# 띠(앞 칸 안내·알림·방 이름): 가운데가 진하고 양 끝으로 흐려지는 평평한 띠, 위아래 1픽셀 선. 9조각 80/10
W, H = 240, 40
im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
for x in range(W):
    edge = min(x, W - 1 - x)
    k = min(1.0, edge / 70.0)                                   # 양 끝 70픽셀에 걸쳐 흐려진다(직선으로)
    for y in range(H):
        a, c = 0.82 * k, INK                                    # 12/13(ADR 0029): 위아래 1픽셀 선을 뺐다(글마다 선이 둘씩 붙어 어수선했다)
        px[x, y] = rgba(c, a)
save(im, "banner")

# 왼쪽 정렬 띠(목표 띠. 지금은 꺼 두었다): 왼쪽 2픽셀 빨간 기둥 + 오른쪽으로 흐려지는 면. 9조각 16/8/120/8
W, H = 300, 40
im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
for x in range(W):
    k = 1.0 if x < W - 130 else max(0.0, (W - 1 - x) / 130.0)
    for y in range(H):
        px[x, y] = rgba(RED, 1) if x < 2 else rgba(INK, 0.75 * k)
save(im, "banner_left")

# 고른 항목 막대: 왼쪽 3픽셀 빨간 기둥 + 옅은 빨간 면이 오른쪽으로 흐려진다. 9조각 24/8/140/8
W, H = 300, 40
im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
for x in range(W):
    k = 1.0 if x < W - 140 else max(0.0, (W - 1 - x) / 140.0)
    for y in range(H):
        px[x, y] = rgba(BONE, 0.07 * k) if x >= 2 else rgba(RED, 1)   # 12/13: 붉은 면을 뺐다(왼쪽 기둥과 커서만 붉다)
save(im, "select")

# 게이지 틀(12/13 다시 그림): 사방을 두른 밝은 테두리가 채움보다 눈에 띄어 "기본 도형"처럼 보였다.
# 높이 6의 어두운 속, 아래 밑줄 하나, 양 끝의 눈금으로 바꾼다. 크기(32x18)와 9조각 9는 그대로다
im = Image.new("RGBA", (32, 18), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rectangle([1, 6, 30, 11], fill=rgba(INK, 0.6))
d.line([(0, 12), (31, 12)], fill=rgba(BONE, 0.35))
d.line([(0, 4), (0, 12)], fill=rgba(BONE, 0.6))
d.line([(31, 4), (31, 12)], fill=rgba(BONE, 0.6))
save(im, "gauge_frame")
# 게이지 채움: 불씨 빨강, 맨 윗줄만 밝게(평평하되 덩어리로 보이게). 9조각 5
im = Image.new("RGBA", (16, 10), rgba(RED, 1)); d = ImageDraw.Draw(im)
d.line([(0, 0), (15, 0)], fill=rgba((240, 120, 80), 1))
save(im, "gauge_fill")


def pixel_icon(rows, palette, scale=2):
    """픽셀 아이콘: 1칸을 scale픽셀로 키운다(가장자리를 흐리지 않는다)."""
    h, w = len(rows), max(len(r) for r in rows)
    im = Image.new("RGBA", (w * scale, h * scale), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in palette:
                d.rectangle([x * scale, y * scale, x * scale + scale - 1, y * scale + scale - 1], fill=palette[ch])
    return im


R, B, O, Y = rgba(RED, 1), rgba(BONE, 1), rgba((236, 120, 50), 1), rgba((255, 214, 140), 1)
save(pixel_icon(["r....", "rr...", "rrr..", "rrrr.", "rrrrr", "rrrr.", "rrr..", "rr...", "r...."], {"r": R}), "cursor")
save(pixel_icon(["bbbb", "bbbb", "bbbb", "bbbb"], {"b": B}, 3), "pip_on")
save(pixel_icon(["bbbb", "b..b", "b..b", "bbbb"], {"b": rgba(BONE, 0.6)}, 3), "pip_off")
save(pixel_icon(["...r....", "...rr...", "..rrr...", "..rorr..", ".rroorr.", ".rooyor.", "rooyyoor", "rooyyoor", ".rooyor.", "..rrrr.."],
                {"r": R, "o": O, "y": Y}), "icon_fire")
save(pixel_icon(["...r...", "..rrr..", ".rr.rr.", "rr...rr", "r.....r"], {"r": R}, 3), "arrow")   # 위를 가리키는 꺾쇠(화면 밖 목표)
save(pixel_icon(["rrrrr", ".rrr.", "..r.."], {"r": R}), "more")                                 # 대사 다음 표시(▼)

# 키 모양: 1픽셀 선 + 아래 3픽셀 두께(눌리는 키처럼). 9조각 9/11/9/9
im = Image.new("RGBA", (32, 34), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rectangle([0, 0, 31, 33], fill=rgba(INK, 0.85), outline=rgba(BONE, 0.75))
d.rectangle([1, 30, 30, 32], fill=rgba(BONE, 0.28))
save(im, "keycap")

# 가름선: 1픽셀 선이 양 끝으로 흐려지고, 가운데에 빨간 점 3×3과 그 양옆 틈
W = 240
im = Image.new("RGBA", (W, 9), (0, 0, 0, 0)); px = im.load()
for x in range(W):
    if abs(x - W // 2) <= 6:
        continue
    k = 1.0 - abs(x - W / 2) / (W / 2)
    px[x, 4] = rgba(BONE, 0.45 * min(1.0, k * 2.2))
for x in range(W // 2 - 1, W // 2 + 2):
    for y in range(3, 6):
        px[x, y] = rgba(BONE, 0.7)                                # 12/13: 가운데 점을 빨강에서 뼈색으로
save(im, "divider")

# 왼쪽 그늘(타이틀·결말 글자 뒤): 왼쪽이 진하고 오른쪽으로 사라진다
W, H = 640, 64
im = Image.new("RGBA", (W, H)); px = im.load()
for x in range(W):
    a = 0.9 * (1 - x / (W - 1)) ** 1.6
    for y in range(H):
        px[x, y] = rgba((0, 0, 0), a)
save(im, "shade")
print("wrote", UI)

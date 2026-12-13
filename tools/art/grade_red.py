#!/usr/bin/env python3
"""타이틀 배경과 결말 그림을 게임 화면의 색(검정 + 불씨 빨강, ADR 0022)에 맞춘다 (ADR 0025). 생성 AI를 쓰지 않는다.

  python3 tools/art/grade_red.py      # ArtSource/ui-original/*.png → Assets/Art/UI/*.png

원본(푸른 밤 도트 그림)은 ArtSource/ui-original/ 에 그대로 두고, 여기서 읽어 색만 바꿔 쓴다. 여러 번 돌려도 결과가 같다.
방법: 픽셀마다 밝기를 구해 "검정 → 검붉은색 → 불씨 주황 → 뼈색" 순서의 색으로 바꾸고,
원래 따뜻한 색이던 픽셀(불, 살빛)은 원래 색을 일부 남긴다. 픽셀 위치와 윤곽은 바꾸지 않는다(도트 그대로).
필요: Pillow.
"""
import os
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
SRC = os.path.join(ROOT, "ArtSource", "ui-original")
DST = os.path.join(ROOT, "Assets", "Art", "UI")
RAMP = [(0.00, (8, 5, 6)), (0.22, (62, 15, 14)), (0.45, (146, 42, 30)), (0.68, (222, 176, 142)), (1.00, (244, 234, 216))]
KEEP_WARM = 0.45          # 따뜻한 픽셀이 원래 색을 남기는 정도(0~1)
GAIN = 1.7                # 원본이 어두운 그림이라 밝기를 먼저 올린다
GAMMA = 0.95              # 1보다 크면 어두운 곳이 더 어두워진다


def ramp(t):
    for (t0, c0), (t1, c1) in zip(RAMP, RAMP[1:]):
        if t <= t1:
            k = (t - t0) / (t1 - t0)
            return tuple(c0[i] + (c1[i] - c0[i]) * k for i in range(3))
    return RAMP[-1][1]


def grade(path_in, path_out):
    im = Image.open(path_in).convert("RGBA")
    px = im.load()
    cache = {}
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            key = (r, g, b)
            if key not in cache:
                luma = (0.30 * r + 0.59 * g + 0.11 * b) / 255.0
                c = ramp(min(1.0, luma * GAIN) ** GAMMA)
                warm = max(0.0, min(1.0, (r - b) / 110.0)) * KEEP_WARM
                cache[key] = tuple(int(round(c[i] * (1 - warm) + key[i] * warm)) for i in range(3))
            px[x, y] = cache[key] + (a,)
    im.save(path_out)


if __name__ == "__main__":
    for name in sorted(os.listdir(SRC)):
        if name.endswith(".png"):
            grade(os.path.join(SRC, name), os.path.join(DST, name))
            print("graded", name)

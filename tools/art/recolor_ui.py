#!/usr/bin/env python3
"""UI 그림의 남색 바탕을 붉은 기가 도는 검정으로 바꾼다 (ADR 0022).

draw_ui.py가 그린 그림(Assets/Art/UI)에서 푸른 어두운 픽셀만 골라 바꾸고, 금색 선과 주황 점은 그대로 둔다.
draw_ui.py를 다시 돌렸으면 이 스크립트도 다시 돌린다.

  python3 tools/art/recolor_ui.py

필요: Pillow.
"""
from PIL import Image

FILES = ["window", "frame", "banner", "banner_left", "select", "shade", "keycap", "gauge_frame"]


def main():
    for name in FILES:
        path = f"Assets/Art/UI/{name}.png"
        try:
            im = Image.open(path).convert("RGBA")
        except FileNotFoundError:
            continue
        px = im.load()
        changed = 0
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, a = px[x, y]
                if a == 0 or not (b >= r and b >= g):          # 푸른 쪽으로 기운 픽셀만(금색·주황은 r이 가장 크다)
                    continue
                luma = int(0.3 * r + 0.59 * g + 0.11 * b)
                px[x, y] = (min(255, int(luma * 1.05) + 5), int(luma * 0.78), int(luma * 0.76), a)
                changed += 1
        im.save(path)
        print(f"{name}: {changed} px")


if __name__ == "__main__":
    main()

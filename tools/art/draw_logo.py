#!/usr/bin/env python3
"""타이틀 로고 그림(Assets/Art/UI/title_logo.png)을 그린다 (ADR 0021).

큰 글자 "迎え火"(무카에비, 마중불)와 작은 한글 "마 중 불"을 한 장으로 만든다. 글꼴 파일은 저장소에 넣지 않고
그릴 때만 쓴다(둘 다 SIL OFL 1.1, docs/research/assets.md).

  python3 tools/art/draw_logo.py <ShipporiMinchoB1-Regular.ttf> <GowunBatang-Regular.ttf> [출력 경로]

필요: Pillow.
"""
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

S = 2                      # 2배로 그려 줄인다(가장자리를 매끈하게)
W, H = 520, 190            # 화면 픽셀과 1:1


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return 1
    jp = ImageFont.truetype(sys.argv[1], 124 * S)
    kr = ImageFont.truetype(sys.argv[2], 21 * S)
    out = sys.argv[3] if len(sys.argv) > 3 else "Assets/Art/UI/title_logo.png"

    mask = Image.new("L", (W * S, H * S), 0)
    d = ImageDraw.Draw(mask)
    x = 10 * S
    for ch, gap in (("迎", 6), ("え", -2), ("火", 0)):          # 글자 사이를 조금씩 벌린다
        d.text((x, 2 * S), ch, font=jp, fill=255)
        x += int(d.textlength(ch, font=jp)) + gap * S
    right = x

    img = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    glow = mask.filter(ImageFilter.GaussianBlur(9 * S))         # 글자 뒤의 검붉은 번짐
    img.paste(Image.new("RGBA", img.size, (110, 14, 12, 255)), (0, 0), glow.point(lambda v: int(v * 0.75)))
    dark = mask.filter(ImageFilter.GaussianBlur(2 * S))         # 글자 바로 뒤의 어두운 테
    img.paste(Image.new("RGBA", img.size, (6, 4, 6, 255)), (0, 0), dark.point(lambda v: min(255, int(v * 1.4))))
    img.paste(Image.new("RGBA", img.size, (236, 230, 214, 255)), (0, 0), mask)

    d2 = ImageDraw.Draw(img)
    sub = "마 중 불"
    tw = d2.textlength(sub, font=kr)
    ty = 154 * S
    d2.line([(14 * S, ty + 13 * S), (right - tw - 16 * S, ty + 13 * S)], fill=(204, 176, 122, 150), width=S)   # 가는 금선
    d2.text((right - tw - 2 * S, ty), sub, font=kr, fill=(204, 176, 122, 255))

    img.resize((W, H), Image.LANCZOS).save(out)
    print("wrote", out)
    return 0


if __name__ == "__main__":
    sys.exit(main())

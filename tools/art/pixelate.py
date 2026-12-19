#!/usr/bin/env python3
"""화면 가득 뜨는 그림(창밖의 형체·얼굴·뻗는 손)을 해상도를 낮춰 도트 그림처럼 만든다(ADR 0030).

  python3 tools/art/pixelate.py [--width 320] [--colors 48] <원본 폴더> <출력 폴더>

원본(ArtSource/ui-original/*.jpg)을 가로 width 픽셀로 줄이고(면적 평균), 색을 colors개로 묶은 뒤(그림마다 팔레트를 뽑는다, 디더링 없음. 12~24색은 불과 손의 색이 사라져 48색으로 정했다),
1280x720으로 최근접 확대해 PNG로 쓴다. 게임 그림이 화면 2픽셀 = 그림 1픽셀이라, 320이면 그 두 배 굵기의 점이 된다.
"""
import sys, os, argparse
from PIL import Image, ImageEnhance

NAMES = ["cg_window", "scare_face", "scare_reach"]

def pixelate(src, dst, width, colors):
    im = Image.open(src).convert("RGB")
    h = round(width * 9 / 16)
    small = im.resize((width, h), Image.BOX)                      # 면적 평균: 점 하나가 원본 여러 픽셀의 평균
    small = ImageEnhance.Contrast(small).enhance(1.1)             # 줄이면서 흐려진 명암을 조금 되살린다
    small = ImageEnhance.Color(small).enhance(1.15)               # 색을 묶으면 붉은빛이 탁해져서 미리 조금 올린다
    small = small.quantize(colors=colors, method=Image.MEDIANCUT, kmeans=4, dither=Image.NONE).convert("RGB")
    small.resize((1280, 720), Image.NEAREST).save(dst)

if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--width", type=int, default=320)
    ap.add_argument("--colors", type=int, default=48)
    ap.add_argument("src"); ap.add_argument("out")
    a = ap.parse_args()
    for n in NAMES:
        s = os.path.join(a.src, n + ".jpg")
        if os.path.exists(s): pixelate(s, os.path.join(a.out, n + ".png"), a.width, a.colors)

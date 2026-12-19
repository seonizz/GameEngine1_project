#!/usr/bin/env python3
"""방·복도·벽의 경계가 어두운 화면에서도 읽히게 하는 타일을 그린다(ADR 0031). 32x32, 외부 그림 없음.

  python3 tools/art/draw_tiles.py Assets/Art/Tiles

어두운 붉은 조명 아래에서는 색(초록 다다미·갈색 마루)의 차이가 사라지고 밝기 차이만 남는다. 그래서 밝기와 선으로 나눈다.
  wall_front.png      벽의 앞면: 밝은 회벽 + 위아래 짙은 나무 띠(바닥보다 뚜렷이 밝다)
  wall_top.png        벽의 윗면: 아주 짙은 면(바닥보다 뚜렷이 어둡다)
  wall_edge_l/r/t.png 벽 윗면의 가장자리 선(투명 바탕). 옆 칸이 벽이 아닌 쪽에만 얹는다 → 벽 윤곽선
  floor_corridor.png  복도 바닥: 가로로 긴 널, 거실·부엌 마루보다 밝고 회색빛(floor_wood.png를 돌리고 색을 바꿔 만든다)
  floor_sill_h/v.png  문지방: 벽 사이의 문틈 칸. 짙은 나무에 밝은 선 두 줄(h는 가로 벽의 문틈, v는 세로 벽의 문틈)
  floor_shade.png     벽 앞면 바로 아래 바닥에 얹는 그림자(투명 바탕, 위가 짙다)
"""
import sys, os, random
from PIL import Image, ImageEnhance

def noise(c, amt, rnd):
    d = rnd.randint(-amt, amt); return tuple(max(0, min(255, v + d)) for v in c)

def wall_front(path):
    rnd = random.Random(1); im = Image.new("RGB", (32, 32)); px = im.load()
    plaster, beam, beam_hi, base = (128, 118, 102), (38, 27, 22), (70, 52, 40), (30, 22, 19)
    for y in range(32):
        for x in range(32):
            if y < 4: c = beam_hi if y == 3 else beam                      # 위의 나무 띠(도리)
            elif y >= 26: c = beam_hi if y == 26 else base                 # 아래의 굽도리
            else:
                c = plaster
                if (x * 7 + y * 13) % 29 == 0: c = (116, 107, 93)          # 회벽의 얼룩
                if y == 4: c = (96, 88, 76)                                # 띠 아래 그늘
                c = noise(c, 3, rnd)
            px[x, y] = c
    im.save(path)

def wall_top(path):
    rnd = random.Random(2); im = Image.new("RGB", (32, 32)); px = im.load()
    for y in range(32):
        for x in range(32): px[x, y] = noise((20, 15, 14), 2, rnd)
    im.save(path)

def wall_edges(outdir):
    line, line2 = (150, 122, 92, 255), (84, 66, 52, 255)
    for name in ("l", "r", "t"):
        im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); px = im.load()
        for i in range(32):
            if name == "l": px[0, i] = line; px[1, i] = line2
            if name == "r": px[31, i] = line; px[30, i] = line2
            if name == "t": px[i, 0] = line; px[i, 1] = line2
        im.save(os.path.join(outdir, f"wall_edge_{name}.png"))

def floor_corridor(src, path):
    im = Image.open(src).convert("RGB").rotate(90)                          # 널 방향을 가로로
    im = ImageEnhance.Color(im).enhance(0.45)                              # 회색빛으로
    im = ImageEnhance.Brightness(im).enhance(1.5)                          # 방 마루보다 밝게
    px = im.load()
    for x in range(32):                                                    # 널 이음매를 조금 또렷하게
        for y in (0, 16): px[x, y] = tuple(int(v * 0.72) for v in px[x, y])
    im.save(path)

def floor_sill(path, vertical):
    rnd = random.Random(3); im = Image.new("RGB", (32, 32)); px = im.load()
    wood, rail, groove = (58, 42, 32), (158, 128, 94), (24, 17, 14)
    for y in range(32):
        for x in range(32):
            c = noise(wood, 3, rnd)
            if y in (9, 22): c = rail                                      # 미닫이 홈의 밝은 선 두 줄
            if y in (10, 23): c = groove
            if y in (0, 31): c = groove
            px[x, y] = c
    (im.rotate(90) if vertical else im).save(path)

def floor_shade(path):
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); px = im.load()
    for y in range(9):
        a = int(150 * (1 - y / 9) ** 1.3)
        for x in range(32): px[x, y] = (0, 0, 0, a)
    im.save(path)

if __name__ == "__main__":
    out = sys.argv[1]
    wall_front(os.path.join(out, "wall_front.png")); wall_top(os.path.join(out, "wall_top.png")); wall_edges(out)
    floor_corridor(os.path.join(out, "floor_wood.png"), os.path.join(out, "floor_corridor.png"))
    floor_sill(os.path.join(out, "floor_sill_h.png"), False); floor_sill(os.path.join(out, "floor_sill_v.png"), True)
    floor_shade(os.path.join(out, "floor_shade.png"))

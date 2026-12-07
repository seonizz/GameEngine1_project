#!/usr/bin/env python3
"""마중불 그림 파일 도구 (수업 11주차 "파일 검사"·"기준 애셋" 단계용)

필요한 것: Python 3, Pillow (pip install pillow)

  python3 tools/art/art.py check Assets/Art/Actors/player_down.png [...]
      캔버스 크기, 실제 투명 여부, 가장자리 배경색, 발 높이, 좌우 치우침, 색 수를 표로 보여 준다.
      규격은 docs/art-plan.md 2절: 인물 32x48, 소품 32x32·32x48·32x64(키 큰 가구). --size 32x48 로 직접 정할 수 있다.
      하나라도 "실패"면 종료 코드 1.

  python3 tools/art/art.py fit ArtSource/player_down.png Assets/Art/Actors/player_down.png --size 32x48
      받은 원본(큰 그림, 단색 배경)을 게임 규격으로 가공한다:
      배경색 지우기 → 내용만 잘라내기 → 캔버스에 맞게 줄이기 → 색 수 줄이기 → 아래 가운데에 놓기.
      원본은 바꾸지 않는다. 결과는 반드시 check 와 page 로 눈으로 확인한다.

  python3 tools/art/art.py page .scratch/art/compare.html Assets/Art/Actors/*.png
      어두운 바탕과 밝은 바탕에 8배로 올려 놓은 비교 페이지를 만든다(가짜 투명 배경 확인용).

이 도구가 보장하지 않는 것: 그림이 게임에서 읽히는지는 Unity Play 화면에서 직접 본다.
"""
import argparse
import html
import os
import sys
from collections import Counter

from PIL import Image

ALPHA_SOLID = 128          # 이 값 이상이면 불투명으로 센다
SIZES_ACTOR = [(32, 48)]
SIZES_PROP = [(32, 32), (32, 48), (32, 64)]   # 낮은 가구·작은 물건 / 중간 / 키 큰 가구(책장·옷장·찬장·불단)


def parse_size(text):
    w, h = text.lower().split("x")
    return int(w), int(h)


def expected_sizes(path, size_arg):
    if size_arg:
        return [parse_size(size_arg)]
    p = path.replace("\\", "/")
    if "/Actors/" in p:
        return SIZES_ACTOR
    return SIZES_PROP


def inspect(path, size_arg=None):
    """파일 하나를 재서 dict로 돌려준다. 'fails'에 실패 이유가 들어간다."""
    im = Image.open(path)
    has_alpha = im.mode in ("RGBA", "LA") or (im.mode == "P" and "transparency" in im.info)
    rgba = im.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()
    solid = [[px[x, y][3] >= ALPHA_SOLID for x in range(w)] for y in range(h)]
    total = w * h
    clear = sum(1 for y in range(h) for x in range(w) if px[x, y][3] == 0)
    partial = sum(1 for y in range(h) for x in range(w) if 0 < px[x, y][3] < 255)

    edge = [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(1, h - 1) for x in (0, w - 1)]
    edge_solid = [px[x, y][:3] for (x, y) in edge if solid[y][x]]
    edge_ratio = len(edge_solid) / max(1, len(edge))
    edge_color = Counter(edge_solid).most_common(1)[0][0] if edge_solid else None

    rows = [y for y in range(h) if any(solid[y])]
    cols = [x for x in range(w) if any(solid[y][x] for y in range(h))]
    foot_gap = (h - 1 - rows[-1]) if rows else None          # 맨 아래 불투명 행 밑의 빈 행 수
    head_gap = rows[0] if rows else None
    # 좌우 치우침: 내용의 가운데 - 캔버스 가운데 (픽셀, +면 오른쪽)
    off_x = ((cols[0] + cols[-1] + 1) / 2 - w / 2) if cols else None
    colors = len({px[x, y][:3] for y in range(h) for x in range(w) if solid[y][x]})

    fails, notes = [], []
    sizes = expected_sizes(path, size_arg)
    if (w, h) not in sizes:
        fails.append("캔버스 %dx%d (규격 %s)" % (w, h, " 또는 ".join("%dx%d" % s for s in sizes)))
    if not has_alpha or clear == 0:
        fails.append("투명한 픽셀이 없다(배경이 그려져 있음)")
    if edge_ratio > 0.5:
        msg = "가장자리의 %d%%가 불투명 %s (배경 미제거 의심)" % (round(edge_ratio * 100), "#%02X%02X%02X" % edge_color)
        # 인물은 캔버스를 꽉 채우지 않으므로 실패로 본다. 책장처럼 캔버스 너비를 다 쓰는 가구는 참고로만 남긴다
        # (네 모서리가 모두 불투명하면 배경이 남은 것이므로 그때는 실패).
        corners_solid = solid[0][0] and solid[0][w - 1] and solid[h - 1][0] and solid[h - 1][w - 1]
        (fails if ("/Actors/" in path.replace("\\", "/") or corners_solid) else notes).append(msg)
    if not rows:
        fails.append("불투명한 픽셀이 없다")
    else:
        if foot_gap != 0:
            msg = "맨 아래 픽셀이 바닥선에서 %dpx 떠 있다" % foot_gap
            # 인물은 발이 바닥선에 닿아야 한다. 소품은 벽시계처럼 떠 있는 것이 있어 참고로만 남긴다.
            # 걷기 프레임(_w1·_w2)은 발을 1px 드는 그림이라 참고로만 남긴다.
            p = path.replace("\\", "/")
            (fails if ("/Actors/" in p and "_w" not in os.path.basename(p)) else notes).append(msg)
        if abs(off_x) > 1:
            notes.append("좌우 %.1fpx 치우침" % off_x)
    if partial > 0:
        notes.append("반투명 픽셀 %d개(도트 그림이면 0이어야 함)" % partial)
    if colors > 32:
        notes.append("색 %d개(계획은 전체 24색 안팎)" % colors)
    return dict(path=path, size=(w, h), has_alpha=has_alpha, clear=clear / total, partial=partial,
                edge_ratio=edge_ratio, edge_color=edge_color, foot_gap=foot_gap, head_gap=head_gap,
                off_x=off_x, colors=colors, fails=fails, notes=notes)


def cmd_check(args):
    bad = 0
    print("| 파일 | 캔버스 | 투명 픽셀 | 가장자리 불투명 | 발 높이 | 좌우 | 색 수 | 결과 |")
    print("|---|---|---|---|---|---|---|---|")
    for path in args.files:
        try:
            r = inspect(path, args.size)
        except Exception as e:                      # 못 여는 파일도 표에 남긴다
            print("| %s | - | - | - | - | - | - | 실패: 열 수 없음 (%s) |" % (path, e))
            bad += 1
            continue
        result = "통과" if not r["fails"] else "실패: " + "; ".join(r["fails"])
        if r["notes"]:
            result += " / 참고: " + "; ".join(r["notes"])
        print("| %s | %dx%d | %d%% | %d%% | %s | %s | %d | %s |" % (
            r["path"], r["size"][0], r["size"][1], round(r["clear"] * 100), round(r["edge_ratio"] * 100),
            "-" if r["foot_gap"] is None else "%dpx" % r["foot_gap"],
            "-" if r["off_x"] is None else "%+.1fpx" % r["off_x"], r["colors"], result))
        bad += 1 if r["fails"] else 0
    print()
    print("검사한 것: 캔버스 크기(규격과 일치), 실제 투명 픽셀 유무, 가장자리 불투명 비율과 색, 맨 아래 불투명 행과 바닥선의 간격, 좌우 치우침, 불투명 픽셀의 색 수.")
    print("검사하지 않은 것: 그림 내용, 게임 화면에서의 가독성, Unity 가져오기 설정.")
    return 1 if bad else 0


def key_color(rgba, key):
    if key and key != "auto":
        k = key.lstrip("#")
        return tuple(int(k[i:i + 2], 16) for i in (0, 2, 4))
    w, h = rgba.size
    px = rgba.load()
    corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1]]
    return Counter(c[:3] for c in corners).most_common(1)[0][0]


def cmd_fit(args):
    tw, th = parse_size(args.size)
    src = Image.open(args.src).convert("RGBA")
    px = src.load()
    w, h = src.size
    had_clear = any(px[x, y][3] == 0 for x in (0, w - 1) for y in (0, h - 1))
    if not had_clear:                               # 배경이 그려져 있으면 그 색을 지운다
        kr, kg, kb = key_color(src, args.key)
        tol = args.tol
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if abs(r - kr) + abs(g - kg) + abs(b - kb) <= tol:
                    px[x, y] = (0, 0, 0, 0)
        print("배경색 #%02X%02X%02X (허용 차 %d)을 지웠다" % (kr, kg, kb, tol))
    else:
        print("원본 모서리가 이미 투명하다. 배경색은 지우지 않았다")
    box = src.getbbox()
    if box is None:
        print("오류: 배경을 지우니 남는 픽셀이 없다. --key 와 --tol 을 확인", file=sys.stderr)
        return 1
    cut = src.crop(box)
    scale = min(tw / cut.width, th / cut.height)
    nw, nh = max(1, round(cut.width * scale)), max(1, round(cut.height * scale))
    small = cut.resize((nw, nh), Image.BOX if scale < 1 else Image.NEAREST)
    # 알파를 0 또는 255로 나누고 색 수를 줄인다
    alpha = small.getchannel("A").point(lambda v: 255 if v >= ALPHA_SOLID else 0)
    rgb = small.convert("RGB").quantize(colors=args.colors, method=Image.MEDIANCUT, dither=Image.NONE).convert("RGB")
    out = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    piece = Image.merge("RGBA", (*rgb.split(), alpha))
    out.paste(piece, ((tw - nw) // 2, th - nh))      # 아래 가운데
    os.makedirs(os.path.dirname(os.path.abspath(args.dst)), exist_ok=True)
    out.save(args.dst)
    print("%s (%dx%d) → %s (%dx%d, 내용 %dx%d, 색 %d개 이하)" % (args.src, w, h, args.dst, tw, th, nw, nh, args.colors))
    return 0


PAGE_CSS = """
body{font-family:system-ui,sans-serif;background:#2b2b2b;color:#ddd;margin:24px}
h1{font-size:18px} table{border-collapse:collapse} td,th{padding:8px 12px;border-bottom:1px solid #444;text-align:left;font-size:13px;vertical-align:middle}
.sw{display:inline-block;padding:12px;margin-right:8px} .dark{background:#111} .light{background:#e8e8e8} .mag{background:#f0f}
img{image-rendering:pixelated;display:block}
"""


def cmd_page(args):
    out_dir = os.path.dirname(os.path.abspath(args.out))
    os.makedirs(out_dir, exist_ok=True)
    rows = []
    for path in args.files:
        r = inspect(path, args.size)
        rel = os.path.relpath(path, out_dir).replace("\\", "/")
        w, h = r["size"]
        k = args.scale
        img = '<img src="%s" width="%d" height="%d" alt="">' % (html.escape(rel), w * k, h * k)
        cells = "".join('<span class="sw %s">%s</span>' % (c, img) for c in ("dark", "light", "mag"))
        verdict = "통과" if not r["fails"] else "실패: " + "; ".join(r["fails"])
        if r["notes"]:
            verdict += " / 참고: " + "; ".join(r["notes"])
        rows.append("<tr><td>%s<br>%dx%d, 색 %d개</td><td>%s</td><td>%s</td></tr>" % (
            html.escape(path), w, h, r["colors"], cells, html.escape(verdict)))
    doc = ("<!doctype html><meta charset='utf-8'><title>마중불 그림 비교</title><style>%s</style>"
           "<h1>마중불 그림 비교 (%d배, 어두운 바탕 / 밝은 바탕 / 마젠타)</h1>"
           "<p>세 바탕 모두에서 테두리에 배경색이 남지 않아야 한다. 체크무늬가 보이면 투명이 아니라 그려 넣은 것이다.</p>"
           "<table><tr><th>파일</th><th>바탕 세 가지</th><th>파일 검사</th></tr>%s</table>") % (PAGE_CSS, args.scale, "".join(rows))
    with open(args.out, "w", encoding="utf-8") as f:
        f.write(doc)
    print("비교 페이지: %s (%d개)" % (args.out, len(rows)))
    return 0


def main():
    ap = argparse.ArgumentParser(description="마중불 그림 파일 검사·가공·비교")
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("check"); c.add_argument("files", nargs="+"); c.add_argument("--size")
    f = sub.add_parser("fit"); f.add_argument("src"); f.add_argument("dst"); f.add_argument("--size", required=True)
    f.add_argument("--colors", type=int, default=24); f.add_argument("--key", default="auto"); f.add_argument("--tol", type=int, default=48)
    p = sub.add_parser("page"); p.add_argument("out"); p.add_argument("files", nargs="+"); p.add_argument("--size"); p.add_argument("--scale", type=int, default=8)
    args = ap.parse_args()
    return {"check": cmd_check, "fit": cmd_fit, "page": cmd_page}[args.cmd](args)


if __name__ == "__main__":
    sys.exit(main())

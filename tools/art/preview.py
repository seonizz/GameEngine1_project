#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""집 전체를 조명 없이 한 장으로 그려 본다(가구 배치·그림 크기 확인용. Unity 화면을 대신하지 않는다).
usage: python3 tools/art/preview.py out.png [배율=2]   (저장소 루트에서 실행, Pillow 필요)
지도·소품 표·Decor 표는 Assets/Editor/HouseSceneBuilder.cs 에서 읽는다."""
import os, re, sys
from PIL import Image
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
ART = os.path.join(ROOT, 'Assets', 'Art')
src = open(os.path.join(ROOT, 'Assets', 'Editor', 'HouseSceneBuilder.cs'), encoding='utf-8').read()
m = re.search(r'const\s+string\s+Map\s*=(.*?);', src, re.S)
rows = [r for r in ''.join(re.findall(r'"((?:[^"\\]|\\.)*)"', m.group(1))).replace('\\n', '\n').split('\n') if r]
H, W = len(rows), len(rows[0])
props = dict(re.findall(r"\{ '(.)', P\(\"(\w+)\"", src))
decor = [(a, int(x), int(r), f == 'f', flat != 'false') for f, a, x, r, flat in
         re.findall(r'D([cf])\("(\w+)", (\d+), (\d+)(?:, \d+)?(?:, (false))?\)', src)]
_cache = {}
def art(d, n):
    p = os.path.join(ART, d, n + '.png')
    if p not in _cache: _cache[p] = Image.open(p).convert('RGBA') if os.path.exists(p) else None
    return _cache[p]
def floor(x, r, outside):
    if outside: return 'grass'
    if r in (15, 16): return 'floor_wood'
    if r >= 18 and 32 <= x <= 36: return 'floor_entrance'
    if r <= 13 and 16 <= x <= 20: return 'floor_tile'
    if r >= 18 and x >= 38: return 'floor_tile'
    if r >= 18 and 18 <= x <= 30: return 'floor_wood'
    if r <= 13 and 22 <= x <= 30: return 'floor_wood'
    return 'floor_tatami'
inhouse = lambda x, r: 6 <= x <= 41 and 6 <= r <= 25
im = Image.new('RGBA', (W * 32, H * 32), (10, 10, 10, 255))
def put(sp, x, r):                      # 칸 (x, r)의 아래 가운데에 맞춘다. 넓으면 오른쪽으로, 높으면 위로
    if sp is None: return
    ox = x * 32 + 16 - sp.width // 2 + max(0, sp.width - 32) // 2
    im.alpha_composite(sp, (ox, (r + 1) * 32 - sp.height)) if 0 <= ox and (r + 1) * 32 - sp.height >= 0 else im.paste(sp, (ox, (r + 1) * 32 - sp.height), sp)
objs = []
for r in range(H):
    for x in range(W):
        ch = rows[r][x]; border = x in (0, W - 1) or r in (0, H - 1)
        if ch == '#':
            if not border: put(art('Tiles', 'wall_front' if rows[r + 1][x] != '#' else 'wall_top'), x, r)
        elif ch == 'S': im.paste((44, 33, 26, 255), (x * 32, r * 32, x * 32 + 32, r * 32 + 32))
        else: put(art('Tiles', floor(x, r, not inhouse(x, r))), x, r)
        if ch == 'w':
            side = rows[r - 1][x] == '#' and rows[r + 1][x] == '#'
            objs.append((r, 0, art('Props', 'window_side' if side else 'window'), x))
        elif ch in 'DE': objs.append((r, 0, art('Props', 'door'), x))
        elif ch == 'C': objs.append((r, 0, art('Props', 'table'), x)); objs.append((r, 1, art('Props', 'cup'), x))
        elif ch in props: objs.append((r, 0, art('Props', props[ch]), x))
        elif ch == 'P': objs.append((r, 2, art('Actors', 'player_up'), x))
        elif ch == 'F': objs.append((r, 2, art('Actors', 'child_sit'), x))
        elif ch == 'V': objs.append((r, 2, art('Actors', 'watcher_up'), x))
for a, x, r, nonblock, flat in decor:
    if nonblock and flat: put(art('Props', a), x, r)
    else: objs.append((r, 0, art('Props', a), x))
for r, k, sp, x in sorted(objs, key=lambda o: (o[0], o[1])): put(sp, x, r)
S = int(sys.argv[2]) if len(sys.argv) > 2 else 2
im.resize((im.width * S, im.height * S), Image.NEAREST).save(sys.argv[1]); print(sys.argv[1], im.size, 'x', S)

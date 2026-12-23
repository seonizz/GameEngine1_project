#!/usr/bin/env python3
"""마중불 트레일러 15판 = 14판의 お盆 카드 자리에 '마중불을 피우는 아이' 컷 + 작은 제목(迎え火·마중불)과 「오봉, 죽은 자가 돌아오는 밤」. 따로 있던 같은 컷(장면 20)은 뺀다.
python3 render14.py [장면...] / still <장면> <초> <파일> / times"""
import sys, os, subprocess
sys.path.insert(0, '/tmp/tr2')
import cv2, numpy as np
import render13 as B13
from render13 import *
from render13 import SC, scene, SONG, frame_of
from render10 import kb

OUT = '/tmp/tr2/out14'; os.makedirs(OUT, exist_ok=True)
ORDER = [1, 2, 17, 18, 21, 4, 5, 6, 7, 8, 9, 19, 22, 10, 11, 12, 13, 14, 23, 15, 16]
_small = None
_lshade = np.clip(0.42 + 0.58 * (np.arange(W, dtype=np.float32) / 760.0), 0, 1)[None, :, None]

@scene(2, 4.2)     # 작고 움직이지 않는 제목: 불을 피우는 아이 그림 왼쪽 어두운 곳에
def s2(t, n):
    global _small
    if _small is None:
        im = cv2.imread(f'{MJ}/Assets/Art/UI/title_logo.png', cv2.IMREAD_UNCHANGED)
        im = cv2.resize(im, (int(im.shape[1] * 0.95), int(im.shape[0] * 0.95)), interpolation=cv2.INTER_AREA)
        _small = (im[:, :, :3].astype(np.float32), im[:, :, 3:4].astype(np.float32) / 255)
    cv = kb('A', (-150, 0, 2100, 1181), (-110, 28, 2000, 1125), t / 4.2, fin=0.5, t=t)
    cv = (cv.astype(np.float32) * _lshade).astype(np.uint8)
    blit(cv, _small, 96, 356, fade(t, 0.7, 1.1))
    tx(cv, '오봉, 죽은 자가 돌아오는 밤', 38, 100, 356 + _small[0].shape[0] + 34, fade(t, 1.7, 0.8), font=SONG, ghost=0, color=col(BONE, 0.82))
    FX['bright'] = 0.95 + 0.05 * rnd(n // 2, 3)
    return cv

def render(n):
    fn, dur, _ = SC[n]; N = int(round(dur * FPS)); tmp = f'{OUT}/s{n:02d}.tmp.mp4'
    p = subprocess.Popen(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
                          '-c:v', 'libx264', '-crf', '20', '-preset', 'fast', '-pix_fmt', 'yuv420p', '-r', str(FPS), '-an', tmp], stdin=subprocess.PIPE)
    for i in range(N): p.stdin.write(frame_of(n, i / FPS, i).tobytes())
    p.stdin.close()
    if p.wait() != 0: raise SystemExit(f'scene {n} failed')
    os.replace(tmp, f'{OUT}/s{n:02d}.mp4'); print('scene', n, 'ok', N, 'frames', flush=True)

if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'still':
        n, t = int(sys.argv[2]), float(sys.argv[3]); cv2.imwrite(sys.argv[4], frame_of(n, t, int(round(t * FPS))), [cv2.IMWRITE_JPEG_QUALITY, 92])
    elif len(sys.argv) > 1 and sys.argv[1] == 'times':
        acc = 0.0
        for n in ORDER: print(n, round(acc, 3), SC[n][1]); acc += SC[n][1]
        print('total', round(acc, 3))
    else:
        for n in ([int(a) for a in sys.argv[1:]] or [2]): render(n)

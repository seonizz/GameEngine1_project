# 외부 에셋 기록

외부에서 가져온 파일은 제작자·원문 위치·이용 조건을 여기에 적은 뒤에만 커밋한다(CLAUDE.md).

## 글꼴
| 파일 | 이름 | 제작자 | 원문 | 이용 조건 | 받은 날 | 쓰는 곳 |
|---|---|---|---|---|---|---|
| `Assets/Fonts/Galmuri11.ttf` | Galmuri11 (갈무리11) 2.40.3 | Lee Minseo (quiple) | 저장소 `quiple/galmuri`, npm 패키지 `galmuri` 2.40.3의 `dist/Galmuri11.ttf` | SIL Open Font License 1.1. 상업 이용·수정·재배포·게임에 포함 가능. 글꼴 파일만 따로 판매 불가. 수정본에 원래 이름(Reserved Font Name이 있으면)을 쓸 수 없음. 라이선스 전문을 함께 배포: `Assets/Fonts/Galmuri-LICENSE.txt` | 2026-11-24 | 게임 UI 전체(`HouseUI.fontAsset`, 씬 빌더가 연결) |
| `Assets/Fonts/Diphylleia-Regular.ttf` | Diphylleia | The Diphylleia Project Authors (github.com/JAMO-TYPEFACE/Diphylleia) | Google Fonts 저장소 `google/fonts`의 `ofl/diphylleia/Diphylleia-Regular.ttf` (https://github.com/google/fonts/tree/main/ofl/diphylleia) | SIL Open Font License 1.1. 상업 이용·수정·재배포·게임에 포함 가능. 글꼴 파일만 따로 판매 불가. 라이선스 전문: `Assets/Fonts/Diphylleia-OFL.txt` | 2026-12-02 | 제목 "마중불", 날짜 카드, 결말 이름, 일시 정지·도움말 제목, 방 이름(`HouseUI.titleFontAsset`) |
| `Assets/Fonts/GowunBatang-Regular.ttf` | Gowun Batang (고운바탕) | The Gowun Batang Project Authors (github.com/yangheeryu/Gowun-Batang) | 같은 저장소의 `ofl/gowunbatang/GowunBatang-Regular.ttf` (https://github.com/google/fonts/tree/main/ofl/gowunbatang) | SIL Open Font License 1.1(조건 같음). 라이선스 전문: `Assets/Fonts/GowunBatang-OFL.txt` | 2026-12-02 | 본문 전체(`HouseUI.fontAsset`) |
| `Assets/Fonts/EastSeaDokdo-Regular.ttf` | East Sea Dokdo (동해독도) | YoonDesign Inc. | Google Fonts 저장소 `google/fonts`의 `ofl/eastseadokdo/EastSeaDokdo-Regular.ttf` (https://github.com/google/fonts/tree/main/ofl/eastseadokdo) | SIL Open Font License 1.1. 상업 이용·수정·재배포·게임에 포함 가능. 글꼴 파일만 따로 판매 불가. 라이선스 전문을 함께 배포: `Assets/Fonts/EastSeaDokdo-OFL.txt` | 2026-11-30 | 타이틀의 제목 "마중불"과 결말 이름(`HouseUI.titleFontAsset`, 씬 빌더가 연결) |

- East Sea Dokdo를 고른 이유: 마른 붓으로 쓴 글씨라 불·제사라는 소재와 어울리고, 도트 그림 위에서도 제목으로 읽힌다. 같은 날 비교한 후보는 Nanum Brush Script(가는 붓글씨), Song Myung(날카로운 명조), Yeon Sung(굵은 간판 글씨)이고 모두 같은 저장소의 OFL 글꼴이다. 수정하지 않고 그대로 쓴다. 본문·메뉴는 Galmuri11 그대로다.
- 고른 이유(Galmuri11): 한글을 지원하는 도트(비트맵풍) 글꼴이라 32px 도트 그림과 어울린다. 수정하지 않고 그대로 쓴다.
- 확인 전: Windows 빌드에 글꼴이 포함되어 한글이 깨지지 않는지.

## 그림·소리
- 외부에서 가져온(남이 만들어 둔) 그림·소리는 없다. 그림은 Comfy Cloud(Nano Banana 2 Lite)로, 소리 9개는 Comfy Cloud의 ElevenLabs 효과음 모델로 생성했고 기록은 `docs/production-log.md`의 AI 제작 로그에 있다. 집 안 음악(`bgm_game.ogg`)은 `tools/audio/synth_bgm_game.py`로 합성했다.
- 확인 전: 생성한 그림·소리를 과제 제출물과 공개 저장소에 넣어도 되는지는 Comfy Cloud와 각 모델 제공사의 이용 약관을 따른다. 제출 전에 제작자가 구독 요금제의 약관에서 확인한다.

- 2026-12-02: 제목 글꼴을 Diphylleia로, 본문 글꼴을 Gowun Batang으로 바꿨다(ADR 0019). East Sea Dokdo와 Galmuri11은 파일을 남겨 두었고, 새 글꼴 파일이 없을 때만 쓰인다. 수정하지 않고 그대로 쓴다. 제작자 칸은 각 OFL 파일의 저작권 줄을 그대로 옮겼다.
- 2026-12-04: 타이틀 로고 그림 `Assets/Art/UI/title_logo.png`은 두 글꼴로 그린 그림이다(`tools/art/draw_logo.py`). 큰 글자 "迎え火" = Shippori Mincho B1 Regular(Copyright 2021 The Shippori Mincho Project Authors (https://github.com/fontdasu/ShipporiMincho), 받은 곳 https://github.com/google/fonts/tree/main/ofl/shipporiminchob1, SIL Open Font License 1.1), 작은 글자 "마 중 불" = Gowun Batang(위 표). Shippori Mincho B1 글꼴 파일은 프로젝트에 넣지 않았다(그림만 넣음). OFL은 글꼴로 만든 그림의 사용을 제한하지 않는다.
- 2026-12-04: 놀람·컷인 그림 3장(`scare_face.jpg`, `cg_window.jpg`, `scare_reach.jpg`)은 Comfy Cloud(Nano Banana 2 Lite)로 생성했다. 기록은 제작 기록의 AI 제작 로그 56~58.
- 2026-12-13: `Assets/Art/UI/title.png`과 `ending_*.png` 4장은 `tools/art/grade_red.py`로 색만 바꾼 것이다(ADR 0025). 색을 바꾸기 전 그림은 `ArtSource/ui-original/`에 있고, 그 그림의 생성 기록은 제작 기록의 AI 제작 로그에 있다.

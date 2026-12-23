# 마중불 (迎え火, 무카에비)

오봉 밤, 마중불을 따라 집으로 돌아온 '나'는 아이에게 보이지 않습니다. 집 안의 물건을 울려 소리로 아이를 이끌고, 정전이 되면 창밖에서 아이를 부르는 '그것'보다 먼저 아이를 차단기까지 데려가야 합니다.

Unity로 만든 2D 민속 공포 어드벤처이고, 한 판은 3~5분입니다. 중앙대학교 게임엔진 I(2026년 2학기) 개인 프로젝트입니다.

## 트레일러

[![마중불 트레일러 미리보기](docs/media/trailer-preview.gif)](docs/media/majungbul-trailer.mp4)

위 그림은 소리 없는 12초 미리보기입니다. 전체 트레일러(70초, 소리 포함)는 [docs/media/majungbul-trailer.mp4](docs/media/majungbul-trailer.mp4)에 있습니다.

트레일러에 나오는 인물·장면 일러스트는 트레일러용으로만 만든 그림이고, 게임 화면에는 나오지 않습니다. 게임 화면은 도트 그래픽입니다.

## 조작

| 키 | 동작 |
|---|---|
| 방향키 / WASD | 이동 (Shift를 누르면 달리기) |
| E / Space / Enter | 앞 칸 조사, 소리 내기, 대사 넘기기 |
| M | 미니맵 (정전부터 나옵니다) |
| Esc | 일시 정지 메뉴 (끝내기 포함) |
| R | 결말 화면에서 다시 하기 |

## 규칙

- 산 사람은 나를 보지 못합니다. 소리가 난 곳으로 올 뿐입니다.
- "아이 부르기"가 뜨는 물건만 아이에게 들립니다. 아이가 들으면 머리 위에 ! 가 뜨고 그 물건으로 걸어옵니다.
- 불이 나가면, 빛나는 물건을 차례로 울려 아이를 차단기까지 이끕니다.
- 창밖의 그것이 아이를 부르면 소리로 돌려세웁니다. 아이가 창에 세 번 닿으면 끝납니다.
- 마중불이 다 타기 전에 끝내야 합니다.

결말은 세 가지입니다.

## 실행

- 편집기: Unity 6000.6.0f1로 이 폴더를 열고 `Assets/Scenes/House.unity`를 실행합니다. 씬을 다시 만들려면 메뉴 `Majungbul ▸ Build House Prototype`을 씁니다.
- Windows 빌드: 메뉴 `Majungbul ▸ Build Windows` → `Build/Windows/Majungbul.exe`

## 문서

- [docs/production-log.md](docs/production-log.md): 제작 기록(변경 이력, AI 활용, 검증 상태)
- [docs/adr/](docs/adr/): 결정 기록
- [docs/story.md](docs/story.md): 서사와 서사-규칙 대응표
- [docs/gdd-v1.md](docs/gdd-v1.md): 중간 기획서 원문
- [docs/research/assets.md](docs/research/assets.md): 외부 에셋(글꼴)의 출처와 이용 조건

## 제작

황윤선

코드와 문서는 Claude와 함께 만들었고, 그림과 소리의 대부분은 Comfy Cloud로 생성했습니다. 어디에 무엇을 썼는지, 직접 확인한 것과 확인하지 못한 것은 [제작 기록](docs/production-log.md)에 적었습니다.

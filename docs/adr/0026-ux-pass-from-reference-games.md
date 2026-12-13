# 0026. 다른 게임의 UI·UX 원칙으로 한 번 더 다듬기: 바닥 길 안내, 필요할 때만 보이는 HUD, 색 없이 읽히는 상태

- 상태: 채택 (2026-12-13). Unity에서는 아직 실행하지 않았다(12/7 ADR 0024, 12/13 ADR 0025와 함께 확인해야 한다).
- 기준: 수업 15주차 관문 G05(UI·화면·사운드: 소리·색 없이도 상태 구분), G02(핵심 경로), 13주차(플레이 기록을 근거로 장면 수정).
- 범위 동결과의 관계: 새 규칙·새 콘텐츠·새 생성 에셋은 없다. 모두 이미 있는 규칙의 "보여 주는 방식"을 고친 것이다. 바닥 길 안내 점은 `HouseFlow.guideTrail`을 끄면 12/13 이전과 같아진다.
- 관련: `Core/Grid.cs`(`GridMap.PathTo`), `HouseBeacon.cs`(`ShowTrail`), `HouseFlow.cs`(`guideTrail`, `guideTrailSteps`, `EnterDay1`, `UpdateSliceFire`, `NoisePrompt`), `HouseUI.cs`(`ShowMinimap`, `SetWindowCount`, `SetPrompt`, 결말 화면), `HouseSession.cs`(`MoveHintShown`).

## 맥락
제작자 요청(12/13): "다른 괜찮은 게임들의 UI·UX를 알아보고 개선할 수 있는 것을 적용해 달라. 내일(12/14)이 피드백이다."
참고한 글에서 이 게임에 옮길 수 있는 원칙을 뽑고, 현재 화면(12/5 실행 캡처와 코드)과 대조했다.

| 원칙 | 출처(아래 목록) | 이 게임의 현재 상태 | 판단 |
|---|---|---|---|
| HUD는 빈 화면에서 시작해, 늘 보여야 할 이유가 있는 것만 둔다 | [1][2] | 알리기 구간은 불 켜진 방 하나에서 끝나는데 미니맵이 처음부터 떠 있다 | 수정 |
| 공포 게임은 HUD가 적을수록 화면 속 사건에 눈이 간다(Signalis의 빈 화면) | [3] | 목표 줄·불 막대·미니맵·E 안내가 동시에 보인다 | 미니맵을 필요한 때로 미룸 |
| 정보는 UI 글자보다 게임 세계 안에서 주는 편이 낫다(공간 UI) | [1][4] | 정전 길 안내가 "벽 너머를 가리키는 화살표" + 목표 줄 문장이다. 12/5 실행에서 어느 문으로 돌아가야 하는지 화살표로는 알 수 없었다 | 바닥에 길 점 |
| 행동에 반응이 없으면 플레이어는 고장으로 읽는다 | [5] | "E 이미 쓴 물건"은 키 모양이 붙어 있어 누르라는 뜻으로 읽히지만 눌러도 달라지는 것이 없다 | 키 모양 제거 |
| 조작 설명을 앞에 몰아 두지 않고, 처음 필요한 순간에 알린다 | [6][7] | 이동 키는 도움말 창에만 있다(타이틀에서 직접 열어야 보인다) | 첫 조작 가능 순간 1회 알림 |
| 색만으로 상태를 전하지 않는다 | [8], 수업 G05 | 불이 1/4 남으면 막대가 붉게 깜빡이기만 한다. 창에 닿은 횟수는 알림이 사라지면 화면에 남지 않는다 | 글로 남김 |
| 같은 뜻은 같은 모양으로 | [1] | 결말 화면만 키 안내가 글자("R  다시 하기      Shift+R  처음부터")이고, 한 판짜리에는 없는 "처음부터"가 적혀 있다 | 키 모양으로 통일 |

## 결정
| # | 바꾼 것 | 내용 |
|---|---|---|
| 1 | 바닥 길 안내 점 | 정전 때 주인공 자리에서 "지금 울릴 물건" 앞 칸까지 걸어갈 길을 바닥에 작은 마름모 점으로 찍는다(가까운 14걸음). 밝은 점이 물건 쪽으로 차례로 흐른다. 길은 `GridMap.PathTo`(Core, 테스트 3개)로 구한다. 규칙은 그대로다 |
| 2 | 미니맵은 정전부터 | 한 판짜리의 알리기 구간에서는 미니맵을 끄고, 정전이 시작되면 켜면서 "M  지도" 알림을 3초 보인다. M 키는 언제나 듣는다 |
| 3 | 첫 조작 안내 | 처음 움직일 수 있게 되는 순간 "방향키로 움직인다 · Shift 달리기"를 5초 보인다. 프로그램을 켜 둔 동안 한 번만(`HouseSession.MoveHintShown`) |
| 4 | 마중불 경고 | 남은 불이 1/4이 되는 순간 "마중불이 얼마 남지 않았다" 알림과 화면 맥박 1회 |
| 5 | 창 횟수 표시 | 아이가 창에 닿으면 불 막대 오른쪽에 "창 1/3"이 남는다. 0번일 때는 보이지 않는다 |
| 6 | 이미 쓴 물건 | 안내에서 E 키 모양을 빼고 글을 흐리게 한다 |
| 7 | 결말 화면 키 안내 | "R" 키 모양 + "다시 하기". 한 판짜리에서는 "Shift+R  처음부터"를 보이지 않는다 |
| 8 | 왼쪽 위 목표 묶음 다시 배치 | 제작자가 Unity 캡처를 보내며 "왜 이리 구리지"라고 함(12/13 14:52). 원인 = 왼쪽 선이 넷(목표 글·힌트·불 아이콘·막대가 제각각), 세는 말("남은 소리 3")이 할 일과 같은 색, 막대의 밝은 테두리가 채움보다 눈에 띔, 힌트가 사라지면 글과 막대 사이가 빔. 수정 = 왼쪽 선 하나(28), 순서를 목표 글 → 불 막대 → 힌트로, 세는 말은 불씨 빨강, 막대는 높이 6·밑줄·양 끝 눈금(`gauge_frame.png`을 `draw_ui.py`로 다시 그림). 앞뒤 비교 그림: `0026-hud-before-after.png`(Unity 화면이 아니라 같은 글꼴·그림으로 그린 시안) |

## 하지 않은 것
- 놀람 그림(실사풍)과 도트 화면의 어울림: 과제 4에서 교수님께 여쭌 질문이라 답을 듣고 정한다.
- 목표 화살표는 그대로 둔다(1번 길 점이 화살표의 빈틈을 메운다). 길 점이 과하다는 답을 들으면 `guideTrail`을 끈다.
- 설정 화면(음량·화면 크기), 키 바꾸기, 게임패드: 새 기능이라 범위 동결에 걸린다.

## 확인
- Unity 밖: `bash tools/verify/verify.sh` 통과(Core 테스트 42개, House·빌더 타입 검사, 지도 검사).
- Unity: 미확인. 봐야 할 것 = 길 점이 바닥 위·가구 아래에 그려지는지와 밝기, 알리기 구간에 미니맵이 없는지, 정전에서 미니맵과 "M 지도"가 뜨는지, "창 1/3" 글의 자리(불 막대 오른쪽), 이미 쓴 물건 안내의 왼쪽 여백, 결말 화면의 R 키 모양 자리.

## 참고한 글 (2026-12-13 열람)
1. StraySpark, "The Invisible Interface" — https://www.strayspark.studio/blog/game-ui-ux-design-principles
2. Pluralsight, "Designing a HUD That Works for Your Game" — https://www.pluralsight.com/resources/blog/software-development/designing-a-hud-that-works-for-your-game
3. Steventus, "Glancing Signalis (Part 1)" — https://steventus.substack.com/p/glancing-signalis-part-1-immersion
4. Game Developer, "User interface design in video games"(Fagerholt·Lorentzon의 diegetic/spatial/meta 분류 소개) — https://gamedeveloper.com/design/user-interface-design-in-video-games
5. mattqdev, "UX for Games: Why Your Simulator's First 30 Seconds Are Failing" — https://mattqdev.github.io/blog/how-to-make-good-roblox-games-with-ux
6. UX Collective, "Using video games to learn about product onboarding" — https://uxdesign.cc/using-video-games-to-learn-about-product-onboarding-15e3d431ae79
7. UX Planet, "What Gaming Has Taught Me About User Onboarding" — https://uxplanet.org/what-gaming-has-taught-me-about-user-onboarding-42fdf7f55bc9
8. Game Developer, The Long Dark HUD·UI 글 — https://gamedeveloper.com/design/long-dark-survival-game-hud-ui

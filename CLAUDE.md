# Majungbul — 마중불

게임엔진1(김정호 교수님) 개인 과제. Unity 2D 민속 공포 어드벤처 「마중불」. 최종 제출은 16주차(12월 중순): Windows 실행 파일, Unity 프로젝트, 한 판 진행 영상, 상세 GDD, 제작 기록.

이 폴더(`GameEngine1/Majungbul`)가 저장소 루트이자 Unity 프로젝트 루트다. 바깥 `GameEngine1` 폴더의 주차 실습 프로젝트는 이 과제와 무관하며 읽거나 수정하지 않는다.

## 문서
- `docs/gdd-v1.md` — 10/30 제출한 중간 GDD 원문. 수정하지 않는다(변경 이력의 기준점).
- `docs/story.md` — 확정된 서사(v3, 반전 구조)와 서사-규칙 대응표. 서사는 목표와 규칙 이해에 필요한 범위만 둔다.
- `docs/gdd-v2.md` — 최종 상세 GDD의 원본(작성 예정). 파일명의 v2는 문서 판 번호이고 내용은 v3 설계(ADR 0005~0007) 기준이다. 규칙이 바뀌면 이 파일, 관련 ADR, 제작 기록의 변경 이력을 함께 갱신한다.
- `docs/production-log.md` — 제작 기록(변경 이력, AI 활용, 검증 상태). 수업 최종 제출물.
- `docs/course-requirements.md` — 수업 8주차 GDD 가이드의 필수 항목·평가 기준과 현재 충족 상태.
- `docs/art-plan.md` — 아트 기획(규격 제안, 만들 것 목록, 제작 순서·일정). 초안이며 방향 확정본은 `.scratch/art/art-direction.md`에 쓴다.
- `docs/audio-plan.md` — 소리 기획(효과음·음악 id 목록, 규격, 일정). 소리 파일 이름은 이 문서의 id를 따른다.
- `docs/improvement-candidates.md` — 고도화 후보와 결정 상태. `docs/roadmap.md` — 수업 주차에 맞춘 일정과 남은 티켓.
- `docs/adr/` — 결정 기록(변경 이력의 근거). 0001~0004는 v1·v2 기록(대체됨), 현재 설계는 0005~0031.
- 작성 예정: `docs/research/`(출처가 달린 조사 결과, 에셋은 `docs/research/assets.md`), `GLOSSARY.md`(용어집). 만들기 전까지 코드 이름은 story.md와 아래 용어를 따른다.

## 환경
- Unity 6000.6.0f1, URP 2D Renderer, Input System 1.20, Unity Test Framework 1.8.
- Windows PC. 기준 해상도 1280×720. 탑다운 4방향 격자 이동, 집 한 채·방 여러 개(ADR 0005).
- 네임스페이스 `Majungbul`(규칙 `Majungbul.Core`, 런타임 `Majungbul.House`). 쫓아오는 "그것"(아이의 진짜 부모, v2까지의 "기다리는 이")의 코드 이름은 `Watcher`.

## 현재 코드 상태
- 현재 게임은 탑다운 프로토타입이다(ADR 0005~0007). 규칙 `Assets/Scripts/Core/Grid.cs`(GridMap·Dir4·Gaze·HoldTimer·EndingRule)·`Night.cs`(NoiseBudget·KnockNight·ChaseRule·FireClock·Danger, ADR 0011)·`Rooms.cs`(방 구역 이름)·`SoundChain.cs`(정전 때 지금 울릴 물건, ADR 0020), 런타임 `Assets/Scripts/House/`(진행은 `HouseFlow`), 메뉴 `Majungbul ▸ Build House Prototype` → `Assets/Scenes/House.unity`. 48×32 문자 지도와 소품·조사 문장 표는 `Assets/Editor/HouseSceneBuilder.cs`에 있다.
- 진행(`HousePhase`, ADR 0011~0013 반영): 타이틀 메뉴(처음부터·이어서·도움말, 배경 `Assets/Art/UI/title.png`) → 서사 카드 1장(오봉) → 오프닝 컷신(글 없이 인물의 움직임으로 규칙을 보여 줌, E 건너뛰기) → 첫날(소리·찻잔으로 아이가 물건 3개를 알아채게 함) → 둘째 날(노크 5번, 간격이 줄어듦. 막든 열리든 다음으로 넘어가고, 연 횟수만큼 사흘째 추적이 빨라짐) → 15일(달라진 것 5개 중 3개 조사 → 정전, 창밖의 그것이 아이를 부르는 동안 소리 사슬로 아이를 차단기까지) → 사흘째(송별불 240초가 밤 내내 줄어듦. 쫓김, 그것이 가까우면 심장 소리. 붙잡히면 문밖으로 내쳐짐. 반전 전에 불이 꺼지면 그 밤을 다시 시작) → 불단 사진을 E 1.5초 눌러 세우면 반전 → 남은 불 동안 결말 4종(배웅·빼앗은 불·남은 자리·꺼진 불, `EndingRule`). 반전 후 상자를 열면 아이가 상자로 오고 불 타이머가 멈춘다. 소리 물건은 한 밤에 한 번만 아이를 부른다(첫날·둘째 날. 정전에는 다시 쓸 수 있다, ADR 0016). 소리 고리는 아이에게 들리는 물건에만 뜬다. 공포 연출(놀람·발소리·떨리는 불빛)은 ADR 0016. 씬을 다시 불러와도 남는 상태는 `HouseSession`(밤 번호, 노크 결과, 본 결말).
- 그림·소리 파일 대체(11/23, Unity 확인 전): `Assets/Art/Props/<소품 id>.png`, `Assets/Art/Actors/<인물>_<방향>.png`, `Assets/Audio/{Sfx,Ambience,Music}/<id>.*`가 있으면 씬 빌더가 연결하고, 없으면 도형·코드 생성 소리를 쓴다. 파일을 넣은 뒤에는 씬을 다시 만든다. 그림 검사·가공은 `python3 tools/art/art.py`.
- 연출 비교(수업 12주차): `HouseFlow.noiseFeedback`(None·RingBurst·FlyToChild)과 `HouseFx`. 연출은 판정을 바꾸지 않는다.
- 지도의 `=` 는 막힌 칸이다: 여러 칸짜리 가구의 나머지 칸(빌더 `PropExtends`)이거나 조사할 수 없는 꾸밈 가구(빌더 `Decor` 표). 지도 검사가 표와 지도를 맞춰 본다. 가구·인물은 칸의 세로 위치로 그리는 순서를 정한다(`HouseActor.DepthOrder`). 집 전체를 조명 없이 한 장으로 보려면 `python3 tools/art/preview.py out.png`.
- UI(ADR 0027로 왼쪽 위 목표 줄은 없어짐. 아래 한 줄 참고): 앞 칸 E 안내, 오른쪽 위 미니맵(M 토글, 목표 점 깜빡임, 쫓아오는 그것은 표시하지 않음), 송별불 막대, 누르고 있기 막대, 타이틀 화면, Esc 일시 정지(Q 끝내기), R 이 밤부터 다시, Shift+R 처음부터. Editor 확인용 키: F2·F3·F4(밤 건너뛰기), F6(그것 30초 멈춤). 일시 정지 메뉴의 "저장하기"는 지금 밤을 남긴다(ADR 0014·0017). 그림은 `Assets/Art/`, 없으면 도형(`Assets/Prototype/Art`). 소리는 `Assets/Audio/`의 파일(음악 4·풀벌레 1·효과음 15, ADR 0014·0018), 없는 id는 코드 생성(`HouseAudio.cs`).
- 방 조명(ADR 0015): 규칙 `Core/RoomLight.cs`(아이가 있는 방만 밝음 → 가 본 방은 어둑함 → 둘째 밤부터 모두 어둑함, 정전 때 꺼짐), 표현 `HouseRoomLights`(방 구역 `Rooms`마다 조명 하나, 씬 빌더가 만든다). 인물은 `HouseActorPop`(윤곽·자체 밝기·그림자)으로 배경과 구분한다. 목표는 `ui.SetGoal("제목 (n/m)|도움말")` 한 문자열로 쓰고 목표 창이 나눠 보인다. 불꽃·등롱 불빛·창틀 그림은 `python3 tools/art/draw_fx.py`로 그린다.
- 정전 길 안내·밝기·들림 표시(ADR 0020): `HouseFlow.UpdateGuide`가 `Core.SoundChain.Next`로 "지금 울릴 물건"을 정해 `HouseBeacon`(빛·고리·마름모)·미니맵·목표 창에 보인다. 앞 칸 안내는 `NoisePrompt`가 "아이 부르기 / 소리 내기 (아이에게 안 들림)"로 나누고, 누른 결과는 `ui.ShowNotice` 한 줄로 알린다. 밝기 상수는 씬 빌더의 `GlobalLight`·`PlayerLight*`와 `HouseRoomLights`·`HousePost`·`HouseFlow.blackoutDim`.
- 분량(ADR 0023): 기본은 3~5분 한 판이다(`HouseFlow.shortSlice`). 알리기(3개) → 같은 밤에 정전 → 결말 3종(`Core/SliceRule.cs`: 전기를 되살리면 "빼앗은 불", 아이가 창에 세 번 닿으면 "남은 자리", 마중불 180초가 다 타면 "꺼진 불"). 아래 "진행(`HousePhase`)"의 네 밤짜리는 `shortSlice`를 끄면 돈다. 귀신 얼굴은 얼굴을 덮은 흰 천이다(노 가면 아님).
- 관문 수정(ADR 0025): 한 판짜리는 메뉴를 줄인다(`HouseUI.SetCompactMenus`), R 키는 결말 화면에서만(`RestartKeyAllowed`), 다시 하기는 `HouseSession.ResetRun()`으로 처음 상태, 실패는 창에 3회(`sliceFailPulls`), 도움말은 `sliceHelpRules`. 타이틀·결말 그림은 `python3 tools/art/grade_red.py`(원본 `ArtSource/ui-original/`)로 색을 맞춘다.
- UX 다듬기(ADR 0026): 정전 때 바닥 길 안내 점(`GridMap.PathTo` → `HouseBeacon.ShowTrail`, `HouseFlow.guideTrail`로 끔), 한 판짜리의 미니맵은 정전부터(`HouseUI.ShowMinimap`), 첫 조작 안내 1회(`HouseSession.MoveHintShown`), 마중불 1/4 경고, 불 막대 옆 "창 n/3"(`HouseUI.SetWindowCount`). Unity 미확인.
- HUD(ADR 0027과 그 수정 절): 왼쪽 위 목표 줄과 불 막대는 없다. 남은 불은 화면 아래 가장자리의 불씨 선(`HouseUI.BuildEmberLine`, `fireLine`을 끄면 왼쪽 아래 초 `BuildCandle`. 둘 다 `SetFireBar`가 값을 넣는다), 목표 글은 바뀔 때만 위쪽 가운데에 `goalShowSeconds` 동안, 창 횟수는 초 아래 마름모(`SetWindowCount`), 들리는 물건의 안내 끝 " )))"는 소리 표시를 붙이라는 표시(`SetPrompt`). 첫 독백은 `monoDay13Start`. Unity 미확인.
- 정리(ADR 0028): 글꼴은 본문 글꼴 하나(`HouseUI.usePixelFont`가 꺼져 있다. `Px()`는 아무 일도 하지 않는다), 창은 옅은 꺾쇠만, 빨강은 선택 표시와 확인 글에만. 결말 글은 `HouseFlow.sliceEnd*`. 끝내기는 `QuitGame()`(편집기에서는 Play 멈춤). Unity 미확인.
- 한 번에 글 하나(ADR 0029): 위쪽 가운데는 알림과 목표 글이 번갈아 쓴다(알림이 떠 있으면 목표 글은 기다린다, `HouseUI.UpdateHud`). 방 이름은 왼쪽 위. 새 글을 화면에 더할 때는 같은 순간 같은 곳에 다른 글이 뜨지 않는지 먼저 확인한다. 키 안내는 오른쪽 아래(`HouseUI.ShowKeyHint`)에만 둔다.
- 은은한 공포(ADR 0030): 밝기를 낮추고 화면 가득 뜨는 놀람은 끈다(`blackoutFaceScare`·`pullStartScare`·`peakScares` 모두 꺼짐). 대신 알리기 동안 창밖에 서 있다 사라지는 그것(`HouseFlow.UpdateGlimpse`), 전등 흐려짐(`HouseRoomLights.Dip`), 불이 줄수록 어두워짐(`UpdateGloom` → `HousePost.SetGloom`), 정전 긴장(`BlackoutTension`, 심장 소리), 큰 순간의 음악 끊김(`_hush`). 곡 `bgm_unease`(알리기)·`bgm_tension`(정전)은 `python3 tools/audio/synth_bgm_tension.py`. 갑툭튀는 창 두 번째 순간의 창밖 그림 하나뿐이다(`windowScare`). 놀라게 하는 연출을 더 넣지 않는다. 화면 가득 뜨는 그림 3장(`cg_window`·`scare_face`·`scare_reach`)은 `python3 tools/art/pixelate.py ArtSource/ui-original Assets/Art/UI`로 해상도를 낮춘 도트풍 PNG다. 바닥 길 안내 점(`guideTrail`)은 꺼 둔다. Unity 미확인.
- 방·복도 경계(ADR 0031): 벽·복도·문지방 타일은 `python3 tools/art/draw_tiles.py Assets/Art/Tiles`로 그린다(밝기와 선으로 구분). 문틈 칸(집 안인데 `Rooms.NameAt`이 null)은 문지방, 복도는 `floor_corridor`, 벽 윤곽선·벽 아래 그림자는 씬 빌더의 `Overlay`. `preview.py`도 같은 규칙이다. Unity 미확인.
- 트레일러(12/19): 에디터 전용 녹화 `Assets/Scripts/House/HouseTrailerRecorder.cs`(Play 중 F10 → `.scratch/trailer/clip_NN/`에 JPG, 빌드 제외). 조립 스크립트 `tools/trailer/build.py`·`audio.py`, 결과 `Trailer/마중불 트레일러.mp4`. 2판(12/19): F11이 HUD·대사 창·마름모를 화면에서만 감춘다(`HouseUI.SetCleanHud`, `HouseBeacon.HideMarks`), 조립은 `tools/trailer/render2.py`·`audio2.py`, 결과 `Trailer/마중불 트레일러 v2.mp4`. 폴더에 파일이 수천 개라 ffmpeg의 `%06d.jpg` 입력은 멈춘다(파이썬으로 읽어 image2pipe로 넘긴다).
- 화면 분위기(ADR 0022): 검정 + 붉은 촛불빛(Shadow Corridor 참고). 색·세기는 씬 빌더의 `GlobalLight`와 인물 빛, `HouseRoomLights`, `HousePost`에 있다. UI 그림은 `python3 tools/art/draw_ui.py`로 다시 그린다(ADR 0024: 먹색·뼈색·불씨 빨강, 1픽셀 선. `recolor_ui.py`는 더 쓰지 않는다). 시스템 글자는 픽셀 글꼴(`HouseUI.uiFontAsset`, `Px`), 이야기 글은 바탕체.
- 공포 그림·로고·HUD(ADR 0021): 화면 가득 뜨는 그림은 `HouseUI.scareArt`(0 얼굴, 1 창밖의 형체, 2 뻗는 손)이고 번쩍은 `ScareFace`, 천천히 뜨는 컷인은 `ShowCg`·`HideCg`. 타이틀 로고는 `python3 tools/art/draw_logo.py <일본어 글꼴> <한글 글꼴>`로 그린 그림(`titleLogo`)이고 제목 글꼴은 타이틀에서만 쓴다. 목표는 한 줄 띠 + 몇 초 뒤 사라지는 도움말 한 줄. 에디터 전용 F7(15일 밤 바로 정전)·F9(화면을 `.scratch/captures/`에 저장).
- UI(ADR 0017 배치·동작, ADR 0019 생김새: 매끈한 먹색 면 + 샴페인 금색 가는 선, 화면 픽셀과 1:1인 그림, 제목 글꼴 Diphylleia·본문 글꼴 Gowun Batang, 결말 그림 `Assets/Art/UI/ending_*.png`): 그림 한 벌은 `python3 tools/art/draw_ui.py`로 그리고 씬 빌더의 `SetSkin`이 `HouseUI`에 연결한다(9조각 테두리 값은 두 곳을 함께 고친다). 창은 `Panel`, 띠·막대는 `Skinned`, 그림 한 장은 `Icon`, 키 모양은 `Keycap`, 글은 `Label`(그림자 기본)로 만든다. 일시 정지 메뉴 입력은 `HouseUI.PauseTick`이 받고 `HouseFlow.UpdatePause`가 실행한다.
- 화면 연출(ADR 0014, 규칙과 무관): 후처리 `HousePost`(카메라에 붙고 URP Volume을 실행할 때 만든다), 흔들림·확대 `HouseCamera.Shake/Zoom`, 불빛 흔들림 `HouseFlicker`, 대사 글자 찍힘 `HouseUI.Say`. 음악은 구간별로 바뀐다(`HouseFlow.MusicIdFor`). 집 안 음악은 `python3 tools/audio/synth_bgm_game.py out.wav`로 다시 만들 수 있다.
- 검증 상태: 상세는 `docs/production-log.md`. 12/13 Unity 편집기에서 결말 3종까지, Windows 빌드에서 한 판(빼앗은 불)과 종료까지 확인했다. Unity Test Runner와 소리는 아직 확인되지 않았다.
- 빌드: 메뉴 `Majungbul ▸ Build Windows`(`Assets/Editor/BuildWindows.cs`) → `Build/Windows/Majungbul.exe`, 결과 `build-report.txt`. `Build and Run Windows`는 빌드 뒤 바로 실행한다.
- 주인공은 칸을 막지 않는다(`HousePlayer.BlocksCell = false`). 아이·그것은 막는다.
- 측면 프로토타입(`GameFlow` 등, 메뉴 `Majungbul ▸ Build Prototype Scene` → `Mukaebi.unity`)은 v1 기준이며 참고용으로만 남긴다. 고치지 않는다.

## 코드 구조 규칙
- 새로 추가하거나 고치는 게임 규칙(단계 전환, 소리 반응 판정, 시선 대상, 노크·추적 진행, 입력 우선순위, 결말 판정)은 `Assets/Scripts/Core/`의 순수 C#(UnityEngine 미참조 asmdef)로 옮겨 가며 작성한다. HouseFlow는 점진적으로 Core에 위임하는 어댑터가 된다(현재 Core에 있는 진행 규칙은 결말 판정뿐이다). 한 번에 전면 재작성하지 않는다.
- MonoBehaviour는 입력 전달과 표현(스프라이트·소리·UI)만 담당한다.
- 시간 의존 로직은 `Tick(dt, ...)`로 받고, 모달 UI가 열린 동안에는 진행하지 않는다. UI 연출은 `Time.unscaledDeltaTime`을 쓴다.
- 조정값은 Inspector에 노출한다(하드코딩 금지).

## 사람이 하는 작업
- `.unity`, `.prefab`, `.asset`, `.meta`를 텍스트로 직접 편집하지 않는다. 씬 구성은 씬 빌더 Editor 스크립트를 고치거나, 사용자가 Editor에서 한다.
- 새 컴포넌트를 만들면 "Editor에서 할 일"(붙일 오브젝트, 연결할 필드)을 작업 끝에 적는다.
- 외부 에셋은 `docs/research/assets.md`에 제작자·원문 URL·이용 조건을 기록한 뒤에만 커밋한다.

## 테스트
- EditMode 테스트: `Assets/Tests/EditMode/` (Core asmdef 참조, Editor 전용 asmdef).
- 배치 실행(Editor가 이 프로젝트를 열고 있으면 실패하므로 먼저 닫는다. Unity 설치 경로는 Unity Hub에서 확인해 맞출 것):
  ```
  "C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml -logFile -
  ```
  `-quit`은 붙이지 않는다. Editor를 닫을 수 없으면 사용자에게 Test Runner 결과를 요청한다.
- Unity 없이 하는 확인: `bash tools/verify/verify.sh`(Linux·WSL, `sudo apt-get install -y mono-mcs` 필요). Core 컴파일과 CoreTests.cs 실행(NUnit 대체 shim), House 스크립트·씬 빌더의 Unity 스텁 대상 타입 검사, 지도 검사(모든 소품 도달, 첫날 아이가 듣는 소리 수, 둘째 날 노크 대상), 지도 생성기 비교를 하고 실패하면 종료 코드 1로 끝난다. 이 통과는 Unity Test Runner 통과를 대신하지 않는다.
- 지도는 `tools/mapgen/gen.py`에서 고친다. `python3 tools/mapgen/gen.py --cs` 출력을 `HouseSceneBuilder.cs`의 `Map`에 붙여 넣고, `--check`로 일치를 확인한 뒤 Unity에서 `Majungbul ▸ Build House Prototype`으로 씬을 다시 만든다.
- `docs/gdd-v2.md` 검증 기준 표의 각 행은 테스트 또는 수동 확인 절차에 대응하고, 상태를 "예정 / 확인 완료 / 수정 필요"로 표시한다. 하지 않은 테스트를 완료로 쓰지 않는다.

## 작업 방식
- 이슈 트래커: GitHub Issues (저장소 `seonizz/GameEngine1_project`). 남은 티켓 목록은 `docs/roadmap.md`.
- 티켓 하나 = 커밋 하나. 커밋 전 EditMode 테스트 통과.
- 범위 밖: 마을 탐색, 2층·여러 스테이지, 인벤토리·물건 운반, 상점, 저장(타이틀의 "이어서"가 쓰는 밤 번호와 노크 결과만 PlayerPrefs에 남긴다. 밤 안의 위치는 남기지 않는다. ADR 0013·0014), 자유 물리 조작, 회상 장면, 안내서 위조, 멀티플레이. 한 집 안의 여러 방과 그것(Watcher) 1명의 격자 추적은 허용한다(ADR 0005).
- AI 활용은 `docs/production-log.md`에 "도구 / 사용 범위 / 직접 수정·검증한 내용"으로 남긴다(수업 요구). 직접 하지 않은 수정·검증을 했다고 쓰지 않는다.
- 답변과 문서는 한국어로 쓴다.

# 0014. 일시 정지에 저장 키를 두고, 소리 파일을 넣고, 화면 연출(후처리·흔들림·확대·글자 찍힘)을 더한다

- 상태: 채택 (2026-11-30). Unity에서는 아직 실행하지 않았다.
- 수정: ADR 0013의 1번(타이틀에서 Esc는 게임을 끝낸다)과 2번(남기는 밤 2~4)을 바꾼다. `docs/audio-plan.md` 3절(UI 소리 없음)·4절(음악 2곡)을 바꾼다.
- 관련: `HouseFlow.cs`(`SaveNow`, `BeginDay1`, `MusicIdFor`, `Jolt`, `Tap`), `HouseSession.cs`(`SkipTitle`, 밤 1 저장), `HouseUI.cs`(`SetSounds`, 글자 찍힘, 타이틀 그림 움직임, `SetPauseNote`), `HouseCamera.cs`(`Shake`, `Zoom`), `HousePost.cs`, `HouseFlicker.cs`, `HouseAudio.cs`(`Tick`, `Tap`), `HouseSceneBuilder.cs`, `Assets/Audio/`, `tools/audio/synth_bgm_game.py`

## 맥락
제작자의 요청(11/30): 타이틀의 조작 안내는 "정하기"만 남긴다. 이어서 할 수 있게 저장하는 키를 하나 만든다. 소리를 넣는다(메뉴에서 고를 때의 소리, 물건을 툭 치는 소리, 메인 화면 음악, 집 안 음악, 송별불로 헤어질 때의 음악, 아이가 따라올 때의 음악). 연출을 제대로 만든다.

규칙(누가 어디로 가는가, 무엇이 결말을 정하는가)은 바꾸지 않는다. 이 결정에서 바뀌는 것은 저장 지점 하나와 보이고 들리는 것뿐이다.

## 결정

### 1. 타이틀 안내와 저장
1. 타이틀 아래 안내는 `E  정하기`만 보인다. ↑↓(W·S)로 고르는 것은 그대로다. 타이틀에서 Esc로 게임을 끝내는 동작은 없앴다(안내가 없는 키로 게임이 꺼지지 않게). 게임을 끝내는 방법은 일시 정지의 Q, 또는 창 닫기다.
2. **저장 키**: 일시 정지(Esc) 화면에서 S를 누르면 지금 밤을 남긴다. 화면 아래에 "저장했다. 타이틀의 '이어서'를 고르면 ○○의 처음부터 시작한다."가 뜬다.
   - 남는 것은 ADR 0013과 같다: 밤의 번호와 앞선 밤의 결과(숫자 4개). 밤 안에서의 위치·쓴 물건·불의 남은 시간은 남지 않는다. 그래서 문구에 "처음부터"를 적었다.
   - 밤이 시작될 때 자동으로 남기는 것도 그대로다. S는 "지금 남겼다"는 것을 플레이어가 직접 확인하는 수단이다.
3. **첫날 밤도 남긴다**: 오프닝 컷신이 끝나면 밤 1을 남긴다. "이어서 (8월 13일 밤)"을 고르면 타이틀·서사 카드·컷신 없이 첫날 밤에서 시작한다(`BeginDay1`). 첫날 밤에 R을 눌러도 같다(전에는 타이틀로 돌아갔다).

### 2. 소리
파일이 있으면 그 소리를, 없으면 코드로 만든 소리를 쓰는 구조(`HouseSoundBank`)는 그대로다. 파일 이름이 id다.

| id | 파일 | 쓰이는 곳 | 만든 방법 |
|---|---|---|---|
| bgm_title | `Music/bgm_title.ogg` | 타이틀 메뉴와 서사 카드 | ElevenLabs(Comfy Cloud) |
| bgm_game | `Music/bgm_game.ogg` | 집 안(첫날~15일. 정전 중에는 끈다) | 코드 합성(`tools/audio/synth_bgm_game.py`) |
| bgm_child | `Music/bgm_child.ogg` | 반전 뒤, 아이가 상자 쪽으로 따라올 때 | ElevenLabs |
| bgm_end | `Music/bgm_end.ogg` | 등롱이 켜져 송별불 곁을 떠날 때와 결말 화면 | ElevenLabs |
| ui_move | `Sfx/ui_move.wav` | 메뉴·선택창에서 옮길 때, 대사를 넘길 때 | ElevenLabs |
| ui_confirm | `Sfx/ui_confirm.wav` | 메뉴·선택창에서 정할 때, 저장했을 때 | ElevenLabs |
| clatter | `Sfx/clatter.wav` | 덜컹거리는 소리 물건(선풍기·세탁기·옷장 등)을 건드릴 때 | ElevenLabs |
| tap | `Sfx/tap.wav` | 소리 나지 않는 물건을 살펴볼 때의 "툭" | clatter의 첫 타격 0.2초를 잘라 만듦 |
| knock | `Sfx/knock.wav` | 둘째 날 노크, 정전 때 부름, 문밖에서 두드리기 | ElevenLabs |
| ignite | `Sfx/ignite.wav` | 송별불·등롱에 불이 붙을 때 | ElevenLabs |
| heartbeat | `Sfx/heartbeat.wav` | 사흘째 그것이 가까울 때 | ElevenLabs |

- 쫓기는 동안(사흘째, 문밖)에는 음악을 틀지 않는다. 심장 소리와 화면 가장자리만 남긴다(Inspector `Music During Chase`로 켤 수 있다).
- 반전 직후에는 조용하다. 아이를 부르면 bgm_child, 등롱이 켜지면 bgm_end로 넘어간다.
- 대사가 찍힐 때의 틱은 파일이 아니라 코드로 만든 짧은 소리(`HouseAudio.Tick`)다.
- 아이는 "툭"과 메뉴 소리를 듣지 못한다(규칙과 무관).
- **bgm_game을 생성본으로 쓰지 않은 이유**: 생성 결과가 거의 무음이었다(최대 진폭 0.015, 에너지의 90%가 60Hz 아래(가장 센 곳 43Hz)). 노트북 스피커로는 들리지 않는 소리라 쓰지 않고, 같은 자리에 코드로 합성한 곡을 넣었다. 다시 생성하는 것은 제작자 승인이 필요해 하지 않았다.

### 3. 화면 연출
| 연출 | 언제 | 구현 |
|---|---|---|
| 필름 입자·가장자리 어둡기·불빛 번짐·약한 채도 낮춤 | 항상 | `HousePost`(URP Volume을 실행할 때 코드로 만든다) |
| 가장자리가 더 어두워지고 색이 번짐 | 사흘째 그것이 가까울수록 | `HousePost.SetDanger`(Core `Danger.Level` 값을 그대로 받는다) |
| 화면 흔들림 | 노크·부름(약), 아이가 문·창을 열어 버렸을 때·정전 순간(중), 붙잡혀 내쳐질 때(강) | `HouseCamera.Shake` |
| 색 번짐 한 번 | 위의 중·강 흔들림, 그것이 집에 들어올 때, 반전, 송별불이 일찍 꺼졌을 때 | `HousePost.Pulse` |
| 화면이 다가감 | 불단 사진을 누르고 있는 동안(찬 만큼), 반전 순간(더 가까이) | `HouseCamera.Zoom` |
| 집 안의 색이 빠짐 → 돌아옴 | 반전부터 → 아이가 나를 위한 등롱을 켤 때 | `HousePost.SetDesaturate` |
| 불빛 흔들림, 불이 줄면 빛도 약해짐 | 마중불·송별불·등롱 | `HouseFlicker` |
| 대사가 한 글자씩 찍힘(E로 한 번에 보기) | 모든 대사·독백 | `HouseUI.Say` |
| 타이틀 그림이 서서히 밝아지고 아주 천천히 커짐 | 타이틀 | `HouseUI.TitleMenu` |

- 수치는 모두 Inspector 값이다(`HouseFlow`의 "화면 연출", `HousePost`, `HouseFlicker`, `HouseUI`의 `Type Chars Per Second`·`Ui Volume`·`Title Drift`).
- 후처리는 화면을 덮는 UI(대사 창, 목표 줄, 미니맵)에는 적용되지 않는다.
- 색이 빠졌다가 돌아오는 연출은 결말을 구분한다: 배웅(등롱이 켜짐)에서만 색이 돌아온다.

## 하지 않은 것
- 밤 안에서의 위치까지 남기는 저장(범위 밖 그대로).
- 대사 창과 겹칠 수 있어, 오프닝 밖의 컷신에는 위아래 검은 띠를 넣지 않았다.
- 소리 기획의 나머지 효과음(ring·static·chime·water·breaker·photo_stand·amb_night)은 아직 코드로 만든 소리다.

## 확인
- Unity 밖: `verify.sh` 통과(타입 검사, Core 테스트 28개). 소리 파일은 길이·최대 진폭·주파수 대역·되풀이 이음매의 차이를 수치로만 확인했다.
- Unity·귀로는 아직 확인하지 않았다. 볼 것:
  1. 후처리가 켜지는가(화면에 입자와 가장자리 어둠이 보이는가). 도트 그림이 뿌옇게 보이면 `HousePost`의 `Bloom`을 낮춘다.
  2. 일시 정지에서 S → 문구가 뜨고, Play를 껐다 켜면 "이어서 (그 밤)"이 뜨는가.
  3. "이어서 (8월 13일 밤)"이 컷신 없이 첫날 밤에서 시작하는가.
  4. 소리 11개가 제자리에서 나는가, 음량이 서로 맞는가, 음악 되풀이 지점이 튀지 않는가.
  5. 정하기 소리(ui_confirm)가 날카롭지 않은가(주된 음이 6.6kHz다). 날카로우면 `Ui Volume`을 낮추거나 다시 만든다.
  6. 대사가 찍히는 빠르기가 답답하지 않은가.

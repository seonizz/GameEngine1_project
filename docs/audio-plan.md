# 마중불 소리 기획 (2026-11-23, 범위 축소판)

> 근거: 수업 10주차(변경·유지·확인), 11주차(Comfy Cloud, 효과음은 12주차·영상은 15주차에 같은 연결), `docs/art-plan.md`, ADR 0010(제작자 피드백 "소리 물건을 모르겠다").
> 아직 생성한 소리는 없다. "(결정, 11/23)"은 제작자가 정한 것, "결정 대기"는 아직 정하지 않은 것이다.
> 변경 이력: 11/23 오전 초안은 효과음 37개·음악 8곡이었다. 같은 날 제작자가 "효과음은 10종 정도, 음악은 게임 도중과 게임이 끝났을 때 둘"로 줄였다. 이 판이 현재 계획이다.

## 1. 전제
- 소리는 그림과 같이 Comfy Cloud로 만든다. 효과음은 ElevenLabs 효과음, 음악은 ACE-Step 등 템플릿이 수업 도구 목록에 있다. 모델 목록은 생성 직전에 다시 조회한다.
- 구독은 한 달만 쓰고 자동 갱신을 끈다(결정, 11/23). 2026-11-23 현재 결제 오류로 구독이 시작되지 않았다.
- 모든 생성은 모델·프롬프트·예상 크레딧을 먼저 보여 주고 제작자 승인 뒤에 한다. 결과는 `docs/production-log.md`에 목적 / 도구·모델 / 입력(프롬프트 전문) / 결과(경로) / 판단으로 남긴다.

## 2. 지금 상태
- 소리는 전부 코드 생성이다(`HouseAudio.cs` 8개, `Sfx.cs` 5개).
- 소리 물건은 `HouseNoise` 종류(Clatter·Ring·Static·Chime·Water·Knock)별로 소리를 나눠 쓴다. 이 구조를 그대로 두고 종류마다 소리 파일 하나를 넣는다.

## 3. 효과음 10종 (결정, 11/23)
파일 이름 = id. `Assets/Audio/Sfx/<id>.wav` (배경음은 `Assets/Audio/Ambience/`).

| # | id | 소리 | 쓰이는 곳 |
|---|---|---|---|
| 1 | knock | 창·문 두드림 | 14일 노크 3번, 16일 문밖에서 두드리기 |
| 2 | ring | 전화벨 | 전화기(15일 소리 사슬 1) |
| 3 | static | 잡음 | 텔레비전, 라디오 |
| 4 | chime | 종 | 벽시계, 불단 놋쇠 종 |
| 5 | water | 물 | 욕조, 개수대 |
| 6 | clatter | 덜컹거림 | 선풍기, 세탁기, 옷장, 주전자, 찬장, 책장, 양동이, 상자, 문, 차단기 함 |
| 7 | breaker | 스위치가 내려가고 올라가는 소리 | 15일 정전 순간, 차단기 올림 |
| 8 | ignite | 불 붙는 소리 | 마중불, 송별불, 등롱 |
| 9 | photo_stand | 액자를 세우는 소리 | 반전 |
| 10 | amb_night | 여름밤 풀벌레(반복) | 배경음 |

- 줄이면서 뺀 것: 물건별 고유 소리 13개(종류별 5개를 함께 쓴다), 발소리(나·아이·그것), 불 타는 소리 반복, 그것의 기척, UI 소리, 집 안·바람 배경음.
- 파일을 만들지 않고 코드 생성 소리를 그대로 쓰는 것: 문이 열릴 때 바람(`HouseAudio.Wind`), 찻잔(`Sfx.Cup`).
- 남는 문제: 6번 덜컹거림을 물건 10개가 함께 쓴다. "소리 물건을 모르겠다"는 피드백은 화면 쪽(가까이 가면 뜨는 파동 고리, 12주차 연출 A·B)으로 보완한다. 3인 플레이테스트에서 물건 구분이 안 된다는 말이 나오면 clatter를 둘로 나누는 것부터 검토한다.

## 4. 음악 2곡 (결정, 11/23)
`Assets/Audio/Music/<id>.*`

| id | 구간 | 길이 | 성격 |
|---|---|---|---|
| bgm_game | 게임 도중(13일 시작 ~ 결말 직전) | 60~120초 반복 | 조용하고 음 수가 적음. 낮은 음역 위주(노크·벨과 겹치지 않게) |
| bgm_end | 게임이 끝났을 때(결말 화면) | 30~60초, 한 번 | 결말 4종 공통 |

- 서사 카드와 오프닝에는 음악을 틀지 않는다(풀벌레 배경음만). 바꾸려면 `HouseFlow.MusicIdFor`의 한 줄이다. (결정 대기)
- 정전 중에는 음악을 끈다. Inspector의 `Music During Blackout`으로 켤 수 있다. (제안, 결정 대기)
- 악기는 두세 개로 제한한다(피아노 또는 오르골 하나 + 지속음).

## 5. 규격
- 효과음: WAV, 모노, 44.1kHz. 단발 0.3~2초, 반복(amb_night) 6~10초, 이음매에서 끊기는 소리가 없는지 확인.
- 음악: 스테레오. Unity 가져오기에서 Vorbis 압축, Load Type Streaming.
- 음량: 전체를 같은 기준으로 맞춘 뒤 넣는다. 기준값은 첫 효과음 묶음을 들어 보고 정한다(결정 대기).
- 경로: 받은 원본 `AudioSource/`(Assets 밖), 가공본 `Assets/Audio/Sfx/`, `Assets/Audio/Ambience/`, `Assets/Audio/Music/`.

## 6. 코드 (2026-11-23 구현, Unity 확인 전)
- `HouseSoundBank`가 `Assets/Audio/` 아래 파일을 id로 찾는다. 씬 빌더(`Majungbul ▸ Build House Prototype`)가 목록을 채우므로 파일을 넣은 뒤 씬을 다시 만든다.
- `HouseFlow`는 id에 맞는 파일이 있으면 그 소리를, 없으면 코드 생성 소리를 쓴다. 3절의 10개와 4절의 2곡이 모두 연결되어 있다.
- 소품 id와 같은 이름의 파일(예: `washer.wav`)을 넣으면 그 물건만 그 소리를 쓴다. 지금 계획에는 없지만 clatter를 나눌 때 코드 수정 없이 쓸 수 있다.
- 음악은 단계가 바뀔 때 `Music Fade`(기본 1.5초) 동안 줄였다 키운다. 음량·시간은 Inspector 값이다.
- 없는 것: 단서 소리가 울릴 때 음악 음량 낮추기(결정 대기).

## 7. 교체 절차 (수업 10주차 방식)
한 번에 한 항목만 바꾸고, 바꿀 때마다 제작 판단 기록을 남긴다: 변경 목적 / 변경 / 유지(이유 포함) / 확인-작동 / 확인-경험 / 확인 전 / 채택·보류와 이유.

예: 노크 소리 교체
- 변경: 노크 소리 파일.
- 유지: 노크 간격·횟수(둘째 날 규칙이 간격에 의존한다), 아이가 듣는 거리.
- 확인-작동: 노크 3번이 모두 재생되고 Console에 오류가 없다.
- 확인-경험: 처음 듣는 사람이 어느 창에서 났는지 방향을 맞히는가.

## 8. 일정
| 주차 | 할 일 |
|---|---|
| 13 (11/23~27) | 결제 해결 후 효과음 1~6(소리 물건 종류) 시안, 하나씩 교체 |
| 14 (11/30~12/4) | 효과음 7~10, bgm_game |
| 15 (12/7~11) | bgm_end, 전체 음량 맞추기 |
| 16 (12/14~18) | 생성 없음 |

밀리면 줄이는 순서: bgm_end → photo_stand → breaker. knock·ring·clatter와 bgm_game은 줄이지 않는다.

## 9. 영상 (15주차)
- 제출물 "한 판 진행 영상"은 게임 화면 녹화이며 생성이 필요 없다.
- 생성 영상은 필수가 아니다. 그림·소리가 끝난 뒤 구독 기간과 크레딧이 남으면 시작 장면 후보 하나만 만든다.

## 10. 결정 대기
1. 단서 소리가 울릴 때 음악 음량을 낮출지.
2. 정전 중 음악을 끌지(지금 기본값은 끔).
3. 서사 카드에 음악을 틀지(지금은 안 틂).
4. 음량 기준값.

## 추가 (2026-11-30, ADR 0011)
- `heartbeat`: 사흘째 그것이 가까울 때 반복해서 트는 심장 소리 한 번(낮은 두 박, 0.4초 안팎). 파일 `Assets/Audio/Sfx/heartbeat.*`. 없으면 코드로 만든 소리(`HouseAudio.Heartbeat`)를 쓴다. 효과음은 이것까지 11개다.

## 추가 (2026-11-30 (2), ADR 0014) — 실제로 넣은 소리
제작자 요청으로 계획이 바뀌었다: UI 소리를 넣고(3절에서 뺐던 것), 음악을 2곡에서 4곡으로 늘렸다.

| id | 파일 | 길이 | 형식 | 만든 방법 |
|---|---|---|---|---|
| bgm_title | `Assets/Audio/Music/bgm_title.ogg` | 27초 반복 | 스테레오 OGG | ElevenLabs |
| bgm_game | `Assets/Audio/Music/bgm_game.ogg` | 48초 반복 | 스테레오 OGG | 코드 합성(`python3 tools/audio/synth_bgm_game.py out.wav`) |
| bgm_unease | `Assets/Audio/Music/bgm_unease.ogg` | 64초 반복 | 스테레오 OGG | 코드 합성(`python3 tools/audio/synth_bgm_tension.py <폴더>`), 한 판짜리 알리기 곡(ADR 0030) |
| bgm_tension | `Assets/Audio/Music/bgm_tension.ogg` | 48초 반복 | 스테레오 OGG | 같은 스크립트, 정전 곡(ADR 0030) |
| bgm_child | `Assets/Audio/Music/bgm_child.ogg` | 27초 반복 | 스테레오 OGG | ElevenLabs |
| bgm_end | `Assets/Audio/Music/bgm_end.ogg` | 27초 반복(뒤 7초가량 무음) | 스테레오 OGG | ElevenLabs |
| ui_move | `Assets/Audio/Sfx/ui_move.wav` | 0.48초 | 모노 WAV | ElevenLabs |
| ui_confirm | `Assets/Audio/Sfx/ui_confirm.wav` | 1.0초 | 모노 WAV | ElevenLabs |
| clatter | `Assets/Audio/Sfx/clatter.wav` | 0.53초 | 모노 WAV | ElevenLabs |
| tap | `Assets/Audio/Sfx/tap.wav` | 0.2초 | 모노 WAV | clatter의 첫 타격 |
| knock | `Assets/Audio/Sfx/knock.wav` | 1.6초 | 모노 WAV | ElevenLabs |
| ignite | `Assets/Audio/Sfx/ignite.wav` | 2.0초 | 스테레오 WAV | ElevenLabs |
| heartbeat | `Assets/Audio/Sfx/heartbeat.wav` | 0.6초 | 모노 WAV | ElevenLabs |

- 구간별 음악(ADR 0030 이후 한 판짜리): 알리기 bgm_unease → 정전 bgm_tension(심장 소리와 함께, 큰 순간에는 6초 끊김). 아래는 그 전의 배치.
- 구간별 음악: 타이틀·서사 카드 bgm_title → 오프닝 컷신은 풀벌레 소리만 → 첫날~15일 bgm_game(정전 중 끔) → 사흘째 쫓기는 동안 없음(심장 소리) → 반전 직후 없음 → 아이를 부르면 bgm_child → 등롱이 켜지면 bgm_end, 결말 화면까지.
- 10절의 결정 대기 3번(서사 카드에 음악)은 "타이틀 곡을 카드까지 튼다"로 정했다(Claude 제안, 제작자 확인 필요).
- 2026-12-01 갱신(ADR 0018): 음악 4곡을 ACE-Step 1.5 곡(42~56초 반복)으로 바꾸고, amb_night(`Assets/Audio/Ambience/`)·ring·chime·water·breaker·photo_stand·sting·door·step을 ElevenLabs 파일로 넣었다. 아래 줄에서 코드 소리로 남은 것은 static과 찻잔, 대사 틱뿐이다.
- (11/30 기준) 아직 코드로 만든 소리인 것: ring, static, chime, water, breaker, photo_stand, amb_night, 문 바람, 찻잔, 대사 틱.
- 음량 기준은 아직 없다. 들어 보고 `HouseFlow`의 `Music Volume`(0.35)·`Heartbeat Volume`(0.8)·`Tap Volume`(0.5), `HouseUI`의 `Ui Volume`(0.6)으로 맞춘다.
- 받은 원본(FLAC)은 프로젝트에 넣지 않았다. Comfy Cloud 계정의 생성 기록에 남아 있다(prompt_id는 제작 기록 생성 28~37).

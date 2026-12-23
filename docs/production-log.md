# 마중불 제작 기록

게임엔진1 최종 제출물. 변경 이력, AI 활용, 검증 상태, 플레이테스트를 날짜순으로 남긴다.
"작성 필요"는 제작자(학생)만 채울 수 있는 칸이다. 하지 않은 확인을 완료로 쓰지 않는다.

- 저장소: https://github.com/seonizz/GameEngine1_project
- 결정 기록: `docs/adr/` 0001~0010. 서사: `docs/story.md`. 중간 GDD 원문: `docs/gdd-v1.md`.

## 1. 변경 이력

| 날짜 | 판 | 무엇이 바뀌었나 | 근거 |
|---|---|---|---|
| 2026-10-30 | v1 | 중간 GDD 제출. 2D 측면 고정 시점, 방 하나, 첫날·사흘째, 컵 실험으로 가짜 가족 판별, 성공(귀환)·실패(손잡기) | `docs/gdd-v1.md` |
| ~2026-11-09 | v1 프로토타입 | v1 GDD 기준 측면 프로토타입 제작(`GameFlow.cs` 등, 씬 `Mukaebi.unity`) | `Assets/Scripts/`, `Assets/Editor/MajungbulSceneBuilder.cs` |
| 2026-11-09 | v2 설계 | 같은 얼굴 두 명(외형으로 구분 불가), 결말 배웅·남겨짐 2종 | ADR 0001(→0003으로 대체), 0002, 0003 |
| 2026-11-10 | v2 조정 | 사흘째 배치·시선 표현, 글 최소화 | ADR 0004 |
| 2026-11-10 | v3 설계 | 탑다운 4방향 격자, 집 한 채·방 여러 개, 약 20분, 추적. 서사를 반전 구조로("내가 남의 자리에 들어와 있었다"), 결말 4종 | ADR 0005, 0006, story.md v3 |
| 2026-11-10 | v3 프로토타입 | 탑다운 프로토타입(Core + House + HouseSceneBuilder, 48×32 지도). 커밋 "마중불 프로토타입" | `Assets/Scripts/Core/`, `Assets/Scripts/House/`, `Assets/Editor/HouseSceneBuilder.cs` |
| 2026-11-10 | v3 조정 | 둘째 날 노크가 결과와 관계없이 진행(피드백 표시), 소리 물건 추가(불단 종·선풍기), 앞 칸 E 안내, 마지막 구간을 상자 부르기로 단순화(여기까지 11/10 커밋에 포함) | ADR 0007 |
| 2026-11-11 | v3 조정 | 미니맵(오른쪽 위, M 토글). 커밋 "미니맵 추가 (오른쪽 위, M 키로 켜고 끔)" | ADR 0007 |
| 2026-11-11 | 문서 | 문서를 v3 기준으로 정리(CLAUDE.md, roadmap, course-requirements, improvement-candidates, story v3.1, ADR 0002~0004 상태, ADR 0007, 이 제작 기록) | — |
| 2026-11-11 | v3.2 | 시작 전 서사 카드 4장(오봉·두 불·돌아온 이의 규칙·나)을 "8월 13일 밤" 앞에 추가. 검증용 Unity 스텁에 `TextAnchor.MiddleLeft`, `Mathf.Floor`, `Mathf.RoundToInt` 추가 | ADR 0008 |
| 2026-11-18 | v3.3 | 8월 15일 구간 "차려진 자리": 달라진 것 5개 조사 → 정전, 소리 사슬로 아이를 차단기까지 이끌기. 조사 문장 단계 4→5(`day15Text`), 차단기 소품 `B`, 지도 검사 [6](정전 사슬). 제작자 측정 한 판 5~8분이 계기 | ADR 0009 |
| 2026-11-21 | v3.4 | 제작자 플레이 피드백 5개(관계·목적 불명, 소리 물건 모름, 방에 서사 없음, 불이 갑자기 나옴, 몰입 부족) 반영: 주인공 독백 13줄, 13일 목표 n/3, 16일 송별불 의미·반전 후 "불은 하나" 줄, 방 이름 표시(Core/Rooms.cs + 테스트 2개), 소리 물건 파동 고리, 방마다 이야기 물건 문장(반전 전/후), 복도 메모 `M` | ADR 0010 |
| 2026-11-23 | 아트 준비 | 아트 기획 초안(`docs/art-plan.md`). 그림은 Comfy Cloud로 만들기로 결정. 타일 32px, 화면을 세로 12칸에서 11.25칸(가로 20칸)으로 변경(씬 빌더 `ViewCellsHigh`) | `docs/art-plan.md` |
| 2026-11-30 | v4 연출·소리 | 일시 정지의 S 저장, 첫날 밤 이어 하기, 타이틀 안내 정리, 소리 파일 11개(음악 4·효과음 7)와 구간별 음악, 화면 연출(후처리·흔들림·확대·불빛 흔들림·글자 찍힘·반전 뒤 색 빠짐). 규칙은 그대로 | ADR 0014 |
| 2026-11-30 | v4 화면 | 방 조명(아이가 있는 방만 밝음), 인물 윤곽·자체 밝기, 목표 화살표, 목표 창·창틀 UI, 불꽃·등롱 그림. 규칙 추가는 방 밝기 단계(`RoomLights`)뿐 | ADR 0015 |
| 2026-12-01 | v5 난이도·공포 | 노크 5번, 정전 중 물건 재사용, 들리는 물건에만 고리, 추적 완화. 놀람 3종(정전 순간 등 뒤, 부를 때 흰빛, 거울 얼굴)과 기척(발소리, 아이의 시선, 떨리는 불빛) | ADR 0016 |
| 2026-12-01 | v5 UI | UI 그림 한 벌(16장)과 화면 전체 재배치, 일시 정지 메뉴, 도움말 창, 날짜 카드 부제. 규칙·문구는 그대로 | ADR 0017 |
| 2026-12-02 | v5 UI·그림 | 금선 UI 그림, 글꼴(Diphylleia·Gowun Batang), 결말 그림 4장, 음악·효과음 교체 적용 | ADR 0018, 0019 |
| 2026-12-03 | v5.1 안내·밝기 | 정전 길 안내(지금 울릴 물건을 빛으로 가리킴, 규칙 `SoundChain`), 정전 때 아이가 자리로 돌아가지 않음, 전체 밝기와 주인공 둘레 빛을 키움, 앞 칸 안내를 "아이 부르기 / 소리 내기 (아이에게 안 들림)"로 나눔, 누른 결과 알림 한 줄 | ADR 0020 |
| 2026-12-04 | v5.2 공포 그림·UI | 놀람·컷인 그림 3장(도트 아님), 타이틀 로고(迎え火 + 마중불), 제목 글꼴은 타이틀에서만, 목표 표시를 한 줄로, 도움말 창 재구성 | ADR 0021 |
| 2026-12-04 | v5.3 분위기 | 조명·후처리·UI 바탕을 "검정 + 붉은 촛불빛"으로(Shadow Corridor 참고), 목표 표시를 글자와 "n / m"으로 | ADR 0022 |
| 2026-12-04 | v6 범위 축소 | 3~5분 한 판(알리기 → 정전 → 결말 2종)으로 줄임. 네 밤짜리는 스위치로 남김. 귀신 얼굴을 노 가면에서 "얼굴을 덮은 흰 천"으로 | ADR 0023 |
| 2026-12-07 | v6.1 UI | 교수님 피드백("UI가 대충 만든 것 같다")에 따라 UI 그림 17장을 다시 그림(색 세 가지, 1픽셀 선·꺾쇠, 픽셀 글꼴은 시스템 글자에만), 버그 세 개 수정 | ADR 0024 |
| 2026-12-13 | v6.2 관문 수정 | 실패 조건 완화(2 → 3회), 줄인 메뉴, R 키 제한, 다시 하기 초기화, 도움말을 실제 규칙에 맞춤, 듣는 소리에는 조사 창 없음, 타이틀·결말 그림 색 맞춤 | ADR 0025 |
| 2026-12-13 | v6.3 UX 다듬기 | 정전 바닥 길 안내 점, 미니맵은 정전부터, 첫 조작 안내, 마중불 1/4 경고, "창 n/3" 표시, 결말 화면 키 안내 통일. 규칙 변화 없음 | ADR 0026 |
| 2026-12-13 | v6.4 초 HUD | 왼쪽 위 목표 글·불 막대를 없애고 초(남은 불)와 잠깐 뜨는 목표 글로 바꿈. 창 횟수는 마름모, "아이 부르기"에 소리 표시. 첫 독백 수정("내 아이다" → 짐작) | ADR 0027 |
| 2026-12-13 | v6.5 정리 | 글꼴 하나로 통일, 창·선택 표시 단순화, 결말 글을 여러 줄로, 편집기에서 "게임 끝내기" 동작 | ADR 0028 |

### v1 → v3 비교 (요약)
| 항목 | v1 (중간 GDD) | v3 (현재) |
|---|---|---|
| 시점·공간 | 2D 측면, 방 하나 | 탑다운 4방향 격자, 집 한 채(방 9개 + 마당·창고) |
| 분량 | 3~5분 | 목표 약 20분(측정 전) |
| 핵심 행동 | 컵·사진·풍경 조작, 관찰 | 소리를 내 아이를 움직이기(날마다 쓰임이 바뀜), 조사, 쫓김 |
| 판별·위협 | 가짜 가족의 시선(컵을 보는가, 나를 보는가) | 둘째 날 노크 방어, 사흘째 그것의 격자 추적 |
| 서사 | 돌아온 부모가 가짜를 거절하고 귀환 | 주인공이 얼굴을 잃은 옛 거주자였고, 쫓아오는 그것이 아이의 진짜 부모(반전) |
| 결말 | 성공 1(귀환), 실패 1(손잡기) | 4종: 배웅·빼앗은 불·남은 자리·꺼진 불 |

## 2. 날짜별 기록

### 2026-10-30 — 중간 GDD 제출
- v1 GDD 제출. 원문은 `docs/gdd-v1.md`에 보존(수정하지 않음).
- 제작자 메모: 작성 필요

### ~2026-11-09 — 측면 프로토타입, ADR 0001~0003
- v1 GDD 기준 측면 프로토타입(`GameFlow`, `ActorReaction`, `InteractableProp`, `UIController`, 씬 `Mukaebi.unity`).
- 서사 보강과 결말 구조 결정을 ADR 0001~0003으로 기록.
- 제작자 메모: 작성 필요

### 2026-11-10 — 측면 프로토타입 직접 플레이 → 탑다운으로 재설계
- 제작자가 측면 프로토타입을 직접 플레이하고 판단: "루즈하다", "가만히 있으면 다음 날로 넘어가는 데 오래 걸린다", "서사가 처음에 나오면 좋겠다", "지루하다".
- 원하는 방향: 쯔꾸르풍 탑다운, 그림자복도 분위기, 약 20분, 글은 적게, 반전이 있고 깔끔히 끝나는 결말.
- 결과: ADR 0004, 0005, 0006, story.md v3, 탑다운 프로토타입(48×32 지도). 측면 프로토타입은 참고용으로 남김.

### 2026-11-10 — 탑다운 프로토타입 직접 플레이(Unity Editor) → 조정
| 제작자 피드백 | 반영 |
|---|---|
| "마지막 3분이 너무 어렵다" | 소리 사슬 대신 상자 부르기(상자를 열면 아이가 상자로 오고 송별불 타이머가 멈춤) |
| "둘째 날 다음으로 넘어가는 법을 모르겠다" | 노크가 막든 열리든 다음으로 진행, 목표 줄에 결과와 "(n/3)" 표시, 노크 대상 깜빡임, 소리 물건 추가(불단 종·선풍기), 앞 칸 E 안내 |
| "미니맵이 있으면 좋겠다" | 미니맵(오른쪽 위, M 토글, 목표 점 깜빡임, 쫓아오는 그것은 표시 안 함) |
- 결정 기록: ADR 0007.
- 제작자 메모: 작성 필요

### 2026-11-11 — 문서 정리
- 문서를 v3 설계와 코드에 맞춤(1절 마지막 행).
- 문서 대조 중 발견한 결함 수정: 반전 후 선택창의 기본값과 Esc가 "비켜선다"(남은 자리 결말 확정)였다. 순서를 "그대로 있는다 / 비켜선다"로 바꿨다. Unity에서는 아직 확인하지 않음.
- 11/10에 요청된 미니맵이 첫 커밋에 빠져 있었던 것을 확인하고 별도 커밋으로 넣었다(AI 쪽 파일 전송 실수).
- Unity 없이 Core 테스트와 House 스크립트 컴파일을 확인하는 도구와 지도 생성 스크립트를 `tools/`에 넣었다.

### 2026-11-23 — 아트·소리 준비 (수업 10~12주차 절차)
- Comfy Cloud MCP 연결 확인: 서버 `https://cloud.comfy.org/mcp`, 로그인됨(OAuth), 도구 42개. 생성은 하지 않았다. 결제 오류로 구독이 시작되지 않아 **그림·소리는 아직 하나도 생성하지 않았다.**
- 씬을 다시 만들었다(제작자, `Majungbul ▸ Build House Prototype`). 카메라 세로 12칸 → 11.25칸(가로 20칸), 한 칸 60px → 64px.
- 블록아웃 캡처 2장(`Assets/Art/Drafts/blockout-01.png`, `-02.png`): 제작자가 Play 화면을 직접 캡처했고, AI가 Game 창 여백을 잘라 1280×720으로 맞췄다. Game 뷰가 한 줄 더 그린 열(01)·행(02)을 하나씩 빼냈다. 두 장 모두 UI가 남아 있고 02에는 미니맵도 있다. Unity MCP는 이 프로젝트에 연결되어 있지 않아 쓰지 않았다.
- 문서: `docs/audio-plan.md`(소리 기획. 초안은 효과음 37개·음악 8곡이었고, 같은 날 제작자가 효과음 10종·음악 2곡으로 줄였다) 새로 작성, `docs/art-plan.md` 1·5절 숫자 갱신, `.scratch/art/art-direction.md`(아트 방향 메모 초안, 스타일은 전부 미정).
- 코드(아래 제작 판단 기록 1~2): 그림·소리 파일 대체 구조, 배경 음악 재생, 연출 두 가지 비교. 도구: `tools/art/art.py`(그림 파일 검사·가공·비교 페이지).
- 제작자 결정(11/23): 플레이 중에도 배경 음악, Comfy Cloud 구독은 한 달만. 처음에는 나의 발소리(아주 약하게)와 물건별 고유 소리 13개도 넣기로 했다가, 양이 많아 효과음 10종(소리 종류별 공용)과 음악 2곡(게임 도중 `bgm_game`, 게임이 끝났을 때 `bgm_end`)으로 줄였다.
- 제작자 메모: 작성 필요

#### 제작 판단 기록 · 2026-11-23 · 마중불 (1) 그림·소리 파일 대체 구조
- 변경 목적: 생성한 그림·소리를 하나씩 넣어도 게임이 계속 돌게 한다.
- 변경: 씬 빌더가 `Assets/Art/Props/<소품 id>.png`, `Assets/Art/Actors/<인물>_<방향>.png`가 있으면 도형 대신 쓴다. `HouseSoundBank`가 `Assets/Audio/` 아래 파일을 id로 찾고, `HouseFlow`는 파일이 있으면 그 소리를, 없으면 코드 생성 소리를 쓴다. 배경 음악 재생기(`HouseFlow.music`)가 게임 도중에는 `bgm_game`, 결말 화면에서는 `bgm_end`를 튼다.
- 유지: 파일이 하나도 없을 때의 화면과 소리(지금 파일이 없으므로 이전과 같아야 한다. 이유: 생성이 늦어져도 플레이테스트를 할 수 있어야 한다). 지도·충돌·소품 위치(이유: 그림은 규칙을 바꾸지 않는다). 소리 재생 시점.
- 확인 – 작동: `tools/verify/verify.sh` 6항목 통과(Unity 밖, 스텁 타입 검사). `tools/art/art.py`는 만든 시험 그림 5장으로 check·fit·page를 실행해 확인.
- 확인 – 경험: 해당 없음(보이는 것이 바뀌지 않아야 한다).
- 확인 전: Unity에서 컴파일되는지, 씬을 다시 만든 뒤 화면·소리가 이전과 같은지, 실제 그림 파일을 넣었을 때 위치(아래 가운데)와 크기가 맞는지, 실제 소리 파일이 연결되는지, 곡이 바뀔 때 음량이 자연스러운지.
- 채택·보류: 채택 여부는 Unity 확인 뒤 제작자가 정한다. 바닥·벽 타일 그림 대체, 발소리, 불 소리 반복, UI 소리, 음악 음량 낮추기는 넣지 않았다(보류).

#### 제작 판단 기록 · 2026-11-23 · 마중불 (2) 소리 물건을 건드린 순간의 연출 두 가지 (수업 12주차)
- 장면: E로 소리 물건을 건드린 순간.
- 읽혀야 할 정보: 내가 낸 소리가 아이에게 닿았는가(아이가 이쪽으로 오는가). 지금은 아이가 화면 밖에 있으면 알 수 없다.
- 비교할 연출 두 가지(`HouseFlow`의 `noiseFeedback`으로 한 번에 하나만 켠다. 기본값 None = 이전과 같음):
  - A안 RingBurst: 물건 자리에서 고리가 0.45초 동안 퍼진다. 아이가 들었으면 지름 4칸까지 진하게, 못 들었으면 1.6칸까지 옅게.
  - B안 FlyToChild: 작은 빛이 0.35초 동안 물건에서 아이 쪽으로 날아간다. 들었으면 아이에게 닿아 작게 튀고, 못 들었으면 1.5칸 가다 사라진다.
- 변경: `HouseFx`(연출만 담당) 추가, `HouseFlow.MakeNoise`가 판정 결과를 연출에 알려 준다.
- 유지: 아이가 듣는 판정(`CanHear`, `hearingRange` 14)과 판정 시점(E를 누른 순간), 아이의 이동, 물건 흔들림과 조사 문장(이유: 연출 때문에 상태 변화를 바꾸지 않는다 — 12주차 주의사항).
- 확인 – 작동(예정): 서로 다른 소리 물건 3개를 연달아 건드렸을 때 연출이 3번만 나오는가. 고리·빛이 끝난 뒤 지워지는가. R로 다시 시작했을 때 남는 그림이 없는가. 가까이 갔을 때의 파동 고리(ADR 0010)와 A안 고리가 헷갈리지 않는가.
- 확인 – 경험(예정): 의도를 말하지 않고 같은 구간을 하게 한 뒤, 아이가 들었는지 어떻게 알았는지 묻는다.
- 확인 전: 위 전부. Unity에서 한 번도 실행하지 않았다.
- 고른 연출과 이유: 작성 필요 (제작자가 두 안을 켜 보고 적는다)

#### AI 제작 로그 · 2026-11-23 · 첫 시안 (Comfy Cloud)
**생성 1 — 첫 시안**
- 목적: 배치는 그대로 두고 임시 도형만 실제 대상으로 바꾼 화면을 본다(수업 11주차 3단계).
- 도구·모델: Comfy Cloud MCP `partner_generate`, Nano Banana 2 Lite(`vertexai/nano-banana-2-lite`), 편집 방식, 16:9. 견적 약 9크레딧(실제 차감은 계정 사용 기록 기준).
- 입력: 원본 `Assets/Art/Drafts/blockout-01.png`(제작자가 찍은 Play 화면, UI 포함). 참조 이미지 없음. 프롬프트 전문:
```
이 이미지를 편집한다. 새로 그리지 않는다.

유지할 것:
- 위에서 내려다보는 탑다운 시점과 16:9 화면 비율
- 모든 물체의 위치, 크기, 개수. 벽과 문틈의 위치. 비어 있는 바닥(걸어 다니는 공간)

바꿀 것(도형 → 실제 대상):
- 옅은 푸른 원 → 얼굴이 없는 옅은 푸른빛의 사람(망자), 위에서 본 모습
- 살색 원 → 바닥에 앉아 있는 아이, 위에서 본 모습
- 아이 왼쪽의 갈색 사각형과 그 위의 작은 회색 원 → 낮은 밥상과 찻잔 하나
- 아이 왼쪽 위의 검은 사각형 → 꺼진 브라운관 텔레비전
- 밝은 회색 사각형 → 달력
- 청회색 사각형 → 낡은 선풍기
- 위쪽의 갈색 사각형 → 벽시계
- 왼쪽 아래의 어두운 회색 사각형 → 낡은 라디오
- 검은 띠 → 일본식 목조 주택의 벽(위에서 본 모습)
- 벽 사이의 짙은 녹색 칸 → 열려 있는 문틈
- 갈색 격자 바닥 → 나무 마루, 오른쪽의 남색 격자 바닥 → 현관 바닥

장면: 1990년대 일본 시골 가정집 거실, 오봉의 여름밤. 불 꺼진 방에 아이가 혼자 앉아 있고, 보이지 않는 망자가 곁에 서 있다.
분위기: 어둡고 조용하다. 채도가 낮은 회갈색과 남색. 따뜻한 색은 쓰지 않는다.
방식: 2D 탑다운 도트 그래픽 게임 화면.

넣지 않을 것: 글자, 로고, 화면 UI, 말풍선, 새 물체, 새 문이나 통로. 원본 위쪽에 있는 글자는 지우고 그 자리를 바닥과 벽으로 채운다.
```
- 결과: 1376×768, Comfy Cloud 작업 ID `70ddd801-142f-4fc4-bbf3-81b9afc242e7`(계정 에셋 보관함). 저장할 경로 `Assets/Art/Drafts/first-draft-01.png` — 저장 여부: 작성 필요.
- 판단(제작자, 화면으로 보고): 유지할 점 = 주인공을 뺀 나머지 전부 마음에 듦. 바꿀 점 = 주인공이 너무 귀신 같다. 위치나 크기가 달라진 물체: 확인 전(AI는 결과 파일을 내려받지 못해 원본과 비교하지 못했다).

**생성 2 — 주인공만 고치기**
- 목적: 한 가지만 고친다. 주인공을 유령이 아니라 평범한 사람으로.
- 도구·모델: 위와 같음. 견적 약 9크레딧.
- 입력: 원본 = 생성 1의 결과(작업 ID로 지정). 프롬프트 전문:
```
이 이미지를 편집한다. 새로 생성하지 않는다.

유지할 것: 탑다운 시점, 16:9 비율, 그림 방식(도트), 선의 굵기, 전체 색감과 어두운 분위기,
아이, 밥상과 찻잔, 텔레비전, 달력, 선풍기, 벽시계, 라디오, 벽, 문틈, 바닥.
모든 물체의 위치·크기·개수를 그대로 둔다.

바꿀 것은 하나뿐이다: 화면 가운데 오른쪽에 서 있는 푸른빛 인물.
- 유령이나 귀신처럼 보이지 않게 한다. 빛나지 않고, 반투명하지 않고, 형체가 흐릿하지 않다.
- 수수한 남색 유카타를 입은 평범한 성인 남자로 그린다. 중년이지만 나이가 두드러지지 않는다(흰머리나 주름을 그리지 않는다). 짧은 검은 머리.
- 위에서 본 모습이라 머리카락과 어깨가 보이고 얼굴은 보이지 않는다.
- 색은 아이보다 조금 창백하고 채도가 낮다. 푸른 기운은 유카타 색에만 약하게 남긴다.
- 서 있는 위치와 크기, 바라보는 방향은 그대로 둔다.

넣지 않을 것: 글자, 로고, UI, 새 물체, 새 인물, 빛 번짐, 연기, 떠 있는 발.
```
- 결과: 1376×768, 작업 ID `f78932a3-982f-4ba9-ade0-c982b1fe459b`. 저장할 경로 `Assets/Art/Drafts/first-draft-02.png` — 저장하지 않음(버림).
- 판단(제작자): 버림. 주인공이 너무 크다. 쯔꾸르식 공포 게임의 인물 크기가 아니다.

**생성 3 — 인물을 쯔꾸르식 스프라이트로**
- 목적: 생성 2의 주인공이 너무 컸다(제작자: "너무 큰데? 이거 공포 쯔꾸르야"). 원인은 프롬프트가 "머리 위에서 본 모습"을 요구하고 인물 크기를 정하지 않은 것. 인물 두 명을 2.5등신, 너비 1칸·높이 1.5칸 이하, 앞면이 보이는 쯔꾸르식으로 다시 그린다.
- 도구·모델: Comfy Cloud MCP `partner_generate`, Nano Banana 2 Lite, 편집 방식, 16:9. 견적 약 9크레딧.
- 입력: 원본 = 생성 1의 결과(작업 ID `70ddd801…`). 생성 2는 버리고 생성 1로 돌아갔다. 프롬프트 전문:
```
이 이미지를 편집한다. 새로 생성하지 않는다.

유지할 것: 16:9 비율, 방의 구조, 벽과 문틈의 위치, 가구와 물건의 위치·개수, 전체 색감과 어두운 분위기.

바꿀 것은 인물 두 명의 그리는 방식뿐이다. 쯔꾸르(RPG Maker)식 공포 게임의 캐릭터 스프라이트로 그린다.
- 2.5등신의 작은 도트 캐릭터. 너비는 바닥 타일 한 칸, 높이는 한 칸 반을 넘지 않는다.
- 머리 꼭대기에서 내려다본 모습이 아니라, 비스듬히 내려다봐서 몸의 앞면이 보이는 모습.
- 서 있는 어른: 수수한 남색 유카타를 입은 평범한 성인 남자, 짧은 검은 머리. 빛나지 않고 반투명하지 않다.
  앞머리 그림자에 가려 눈이 보이지 않는다. 유령이나 귀신처럼 그리지 않는다. 흰머리와 주름은 그리지 않는다.
- 앉아 있는 아이: 같은 비율의 작은 캐릭터. 어른보다 머리 하나 작다.
- 두 사람이 서 있는 칸의 위치는 그대로 둔다.

넣지 않을 것: 글자, 로고, UI, 새 물체, 새 인물, 빛 번짐, 연기.
```
- 결과: 1376×768, 작업 ID `80bea476-0c02-4906-96a5-1a2a6bbf3fc5`. 저장할 경로 `Assets/Art/Drafts/first-draft-03.png` — 저장 여부: 작성 필요.
- 판단: 작성 필요.

#### AI 제작 로그 · 2026-11-24 · 기준 애셋 후보 3장 (Comfy Cloud)
- 배경: 생성 3도 인물이 컸다(제작자: "너무 크잖아 쯔꾸르는 보통 캐릭터가 엄청 작은데?"). 제작자가 기준 화면(다른 쯔꾸르풍 게임 캡처, 비율·시점 참고용으로만 사용)을 보여 줌. 재 보니 인물은 화면 너비의 약 1/10~1/13이고, 책장은 인물 너비의 2배·인물보다 큼. 문제는 인물의 화면 대비 크기가 아니라 **마중불의 모든 물건이 인물과 같은 1칸**이라는 점. 방향 변경: 화면 전체 시안에서 크기를 맞추지 않고, 인물·가구를 하나씩 단독으로 만들어 실제 배율로 올려 본다. 벽에 높이를 주고 가구는 종류별 크기(키 큰 가구 1×2칸, 낮은 가구 1칸, 작은 물건은 칸 안에 작게)로 그린다.
- `Assets/Art/Drafts/scale-preview-01.png`: blockout-01 위에 32×48 자리표시 인물을 2배율로 올린 크기 확인용 그림. AI가 코드로 그린 임시 도형이며 생성물이 아니다(크레딧 없음).
- 도구·모델: Comfy Cloud MCP `submit_batch`(partner_generate 3건), Nano Banana 2 Lite, 텍스트만 입력(원본·참조 이미지 없음). 견적 약 9크레딧 × 3. 배치 `d73207d6a625938a619e787c`.

**생성 4 — 주인공 정면 서 있기** (2:3, 결과 848×1264, 작업 ID `54933989-7ccf-4616-920c-b34906a517df`)
```
A single game character sprite for a classic 2D RPG Maker style horror adventure game. Pixel art with large, clearly visible square pixels, as if drawn on a 32x48 pixel canvas and enlarged. Limited palette of about 12 muted colors, no outline glow, no anti-aliasing, no gradients.

Character: an ordinary adult Japanese man in a plain dark navy yukata with a gray-beige obi sash, short black hair, bare feet in simple sandals. He is middle-aged but shows no signs of age (no gray hair, no wrinkles). His bangs cast a shadow over his eyes so the eyes are not visible. He is NOT a ghost: solid, opaque, not glowing, not transparent, not blurry.

Pose and view: standing still, facing the viewer (front view), seen from the slightly elevated 3/4 top-down angle used by RPG Maker character sprites. Chibi proportions, about 2.5 heads tall. Arms relaxed at his sides. Full body visible from the top of the hair to the feet, centered, feet touching the bottom area of the image.

Background: flat solid pure magenta (#FF00FF) filling the whole image. No floor, no shadow under the feet, no scenery, no text, no logo, no UI, no frame, no second character.
```
**생성 5 — 책장(키 큰 가구)** (9:16, 결과 768×1376, 작업 ID `7e981ed3-5c8b-4737-a074-add995467c4b`)
```
A single furniture sprite for a classic 2D RPG Maker style horror adventure game. Pixel art with large, clearly visible square pixels, as if drawn on a 32x64 pixel canvas and enlarged. Limited palette of about 12 muted colors, no anti-aliasing, no gradients.

Object: a tall old wooden bookshelf from a 1990s Japanese countryside house, dark brown wood, four shelves filled with worn books in dull desaturated colors, one picture book slightly sticking out. It is about twice as tall as it is wide.

View: seen from the slightly elevated 3/4 top-down angle used by RPG Maker furniture tiles, so the front face with the shelves is fully visible and a thin strip of the top surface is visible. Drawn at medium brightness with no cast shadow and no light source painted in. Centered, the base touching the bottom area of the image.

Background: flat solid pure magenta (#FF00FF) filling the whole image. No floor, no wall, no shadow, no text, no logo, no UI, no frame, no other objects, no people.
```
**생성 6 — 텔레비전(낮은 가구)** (1:1, 결과 1024×1024, 작업 ID `f203b6c7-db4a-45e0-a293-428fe0131bc1`)
```
A single furniture sprite for a classic 2D RPG Maker style horror adventure game. Pixel art with large, clearly visible square pixels, as if drawn on a 32x32 pixel canvas and enlarged. Limited palette of about 10 muted colors, no anti-aliasing, no gradients.

Object: a small old CRT television from a 1990s Japanese countryside house, dark gray plastic body, the screen is switched off and dark with no image and no reflection, two small knobs, sitting on a low dark wooden stand.

View: seen from the slightly elevated 3/4 top-down angle used by RPG Maker furniture tiles, so the front face with the screen is fully visible and a thin strip of the top surface is visible. Drawn at medium brightness with no cast shadow and no light source painted in. Centered, the base touching the bottom area of the image.

Background: flat solid pure magenta (#FF00FF) filling the whole image. No floor, no wall, no shadow, no text, no logo, no UI, no frame, no other objects, no people.
```
- 생성 3의 판단(제작자): 버림, 인물이 가구에 비해 너무 크다.
- 생성 4~6의 판단(제작자, 결과 보기 창에서 보고): "다 좋아". 유지할 점·바꿀 점의 구체 내용: 작성 필요.
- 원본: Comfy Cloud 계정 에셋 보관함에 있다(위 작업 ID). AI 쪽 작업 환경에서 Comfy Cloud 다운로드가 막혀 `ArtSource/`에는 저장하지 못했다. 저장하려면 제작자가 내려받아 `ArtSource/`에 넣는다.
- 가공(AI): 원본을 앱 내장 브라우저에서 열어 그 자리에서 처리했다 — 모서리 색(마젠타)과의 차가 110 이하인 픽셀을 투명 처리 → 가장자리 2px 깎기(마젠타 번짐 제거) → 내용만 잘라내기 → 칸 평균으로 축소(주인공 32×48, 책장 32×64, 텔레비전 32×32, 아래 가운데 정렬) → 색 수 줄이기(주인공 12색 이하, 책장 14색, 텔레비전 10색). 결과: `Assets/Art/Actors/player_down.png`(내용 17×48), `Assets/Art/Props/bookshelf.png`(31×64), `Assets/Art/Props/tv.png`(32×31).
- 파일 검사(`tools/art/art.py check`): 세 장 모두 캔버스 규격 일치, 실제 투명 픽셀 있음, 맨 아래 픽셀이 바닥선에 닿음, 색 11·14·10개. 책장은 캔버스 너비를 다 써서 "가장자리 64% 불투명"이 참고로 표시된다(배경이 남은 것은 아님 — 확대해서 눈으로 확인). 검사하지 않은 것: Unity 가져오기 설정, 게임 화면에서의 가독성.
- `Assets/Art/Drafts/scale-preview-02.png`: blockout-01 위에 세 그림을 2배율로 올린 크기 확인용 합성(AI가 만듦). 책장은 시연용으로 벽시계 자리에 세웠고, 밝기는 그 칸의 바닥 밝기로 어림한 것이라 실제 게임 조명과 다르다.
- Unity 확인(2026-11-24, AI가 제작자 승인 아래 화면 조작으로 수행): `Majungbul ▸ Build House Prototype`으로 씬을 다시 만들고 Play. 주인공 그림(`player_down`)과 텔레비전 그림(`tv`)이 게임 화면에 나온다. Play 중 Console 오류·경고 0개. 책장은 아이 방에 있어 이 화면에는 없다(미확인).
  - `Assets/Art/Drafts/in-game-01.png`: 그때의 Game 뷰 화면(13일 거실, 주인공·아이·텔레비전). 화면 조작 도구의 확대 캡처라 1280×720 정확 캡처가 아니고 JPEG를 거쳤다. UI·미니맵 포함.
  - 본 것: 주인공은 한 칸 너비 안의 작은 인물로 나오고, 다른 물건(도형)과 크기 관계가 scale-preview-02와 같다. 텔레비전은 조명이 어두운 자리에서 거의 검게 보인다.
  - 씬을 다시 만들기 전에는 Play 모드가 켜진 채였고 Console에 `HouseUI.SetMinimapDot` NullReferenceException이 계속 쌓여 있었다. Play 중에 스크립트가 다시 컴파일되어 실행 중 상태가 초기화된 것으로 보인다(Play를 멈추고 다시 시작하니 사라짐). 재현 확인은 하지 않았다.
- 확인 전: 책장 그림이 게임에서 어떻게 보이는지, 주인공이 다른 방향을 볼 때(지금은 아래 방향 그림 하나만 있어 모든 방향에 같은 그림), 연출 A·B.

#### AI 제작 로그 · 2026-11-24 (2) · 인물 4방향, 대사 상반신, 소품·바닥·벽 일괄 (Comfy Cloud)
- 제작자 요청(11/24): 걷는 모습이 그림 한 장뿐이라 부자연스럽다 / 대사가 뜰 때는 더 세밀한 상반신 / Unity의 물건을 확인해 도트 작업을 한꺼번에 / 몰입감 있는 글씨체 / 아이와 나머지 에셋 / 진짜 부모(불단 사진에 얼굴). 크레딧은 "팍팍 쓰라"고 승인(AI가 제안한 한도 800).
- 도구·모델: 전부 Nano Banana 2 Lite. 한 장에 여러 개를 격자로 그리게 한 뒤(마젠타 바탕) 덩어리별로 잘라 썼다. 견적 약 9크레딧 × 12장 = 약 108.
- 생성 목록(작업 ID. 프롬프트는 각 결과물에 워크플로로 들어 있고, **전문을 이 문서로 옮기는 일은 아직 하지 않았다 — 작성 필요**):
  | 내용 | 참조 이미지 | 작업 ID |
  |---|---|---|
  | 주인공 3면(앞·왼쪽·뒤) | 생성 4 | `2cebebdc-db03-4c28-9445-16d871a96036` |
  | 아이 3면 + 앉은 모습 | 생성 4(화풍만) | `efd1ab2d-43e1-470b-a4ba-20d48174cdd3` |
  | 진짜 부모 3면(검은 유카타, 붉은 띠) | 생성 4(화풍만) | `38d3431d-e096-471c-9c02-aacd7f2a453c` |
  | 상반신: 주인공 / 아이 / 부모 | 각 3면 그림 | `372be2e6-…04a` / `985b4440-…161` / `8c24c7f4-…e6d` |
  | 소품 1: 밥상·찻잔·벽시계·라디오·선풍기·달력 | 없음 | `19ceffc0-cc00-41d0-b25b-cd7eed4503fa` |
  | 소품 2: 불단·향·종·방석·신발·전화기 | 없음 | `0421b480-c043-452b-b01e-62d8e69e3754` |
  | 소품 3: 세탁기·차단기·메모·옷장·가족사진·이불 | 없음 | `70e3397f-a1e5-4c97-8639-03bf4e0ac841` |
  | 소품 4: 거울·욕조·개수대·주전자·찬장·책상 | 없음 | `2b3210de-4b94-48b4-9ffe-654d434aa21a` |
  | 소품 5: 아이 이불·양동이·상자·불 피울 접시·등롱·문 | 없음 | `60492356-1c8d-4354-8cfa-bd46000456f8` |
  | 바닥 5종·벽 윗면·벽 앞면·창문 | 없음 | `8cf4926a-db8e-410b-bec4-9ca89a9d749e` |
- AI가 정한 것(제작자 확인 필요): 진짜 부모는 주인공과 체격이 비슷한 남자, 검은 유카타에 붉은 띠, 얼굴이 보임. 아이는 여덟 살쯤, 흰 티셔츠와 남색 반바지, 맨발.
- 가공: 앱 내장 브라우저에서 원본을 읽어 마젠타 제거 → 덩어리 나누기 → 축소(인물 32×48 공통 배율, 아이는 키 38px / 소품은 종류별 크기 / 바닥·벽은 가운데 80%를 32×32로 / 상반신 96×96) → 화면 캡처로 옮겨 색 수 줄이기(인물·소품 16색, 바닥 12색, 상반신 32색). 캡처(JPEG)를 거쳐 색이 원본과 조금 다를 수 있다.
  - 오른쪽 방향 = 왼쪽 그림 좌우 뒤집기. 걷기 2프레임 = 서 있는 그림에서 코드로 만든 것(발을 번갈아 1px 들고 몸을 1px 내림). 생성한 걷기 그림이 아니다.
  - 소품은 어두운 조명에서 묻히지 않게 평균 밝기 112로, 바닥·벽은 기존 도형 색 밝기에 맞춰 보정.
- 결과: `Assets/Art/Actors/` 37장, `Assets/Art/Props/` 33장, `Assets/Art/Tiles/` 7장, `Assets/Art/Portraits/` 3장. 파일 검사(`tools/art/art.py check`, 인물·소품 70장) 실패 0.
- 글꼴: Galmuri11(SIL OFL 1.1) → `Assets/Fonts/`. 기록은 `docs/research/assets.md`.
- 코드: `HouseActor`(걷기 그림 번갈아 쓰기, 쉬는 자세), `HouseChild`(자리에 있으면 앉음), `HouseUI`(대사 창 상반신, 글꼴 파일, 사진 그림), `HouseFlow`(반전 사진·선택창에 부모 그림), 씬 빌더(바닥·벽 그림, 걷기·앉기·상반신·글꼴 연결, 찻잔을 밥상 위에). `verify.sh` 6항목 통과.
- Unity 확인(AI가 화면 조작): 컴파일 오류 0(기존 경고 2), 씬 재생성 로그 "그림 80개, 소리 0개", Play 중 Console 오류·경고 0. 캡처 `Assets/Art/Drafts/in-game-02.png`(대사 창과 상반신), `in-game-03.png`(거실).
- 본 것: 대사 창에 주인공 상반신과 새 글꼴이 나온다. 주인공이 왼쪽으로 걸을 때 옆모습으로 바뀐다. 바닥·가구·창문·문이 그림으로 나온다.
- 남은 문제: 아이가 자리에서 앉지 않고 서 있다. 달력이 벽이 아니라 바닥 칸에 있다. 벽은 대부분 검게 보인다(벽 앞면이 보이는 칸이 적다). 불·등롱·불단 사진의 불꽃과 액자는 아직 도형. 마당·다른 방은 화면으로 확인하지 않았다. 걷기 프레임이 실제로 번갈아 나오는지는 정지 캡처라 확인하지 못했다.
- 판단: 작성 필요.

### 2026-11-24 (3) — 직접 본 뒤의 지적 7가지 → 지도·그리는 방식 수정 (Unity에서 아직 확인하지 않음)
제작자가 Unity Play 화면을 보고 지적한 것: 걷는 모습이 부자연스럽다 / 좌우 벽의 창문이 위아래 벽의 창문과 같은 그림이다 / 책장이 방 가운데에 있다 / 전화기가 바닥에 있다 / 방이 비어 현실감이 없다(조사하지 않는 소품으로 채울 것) / 욕조·이불이 너무 작다 / 물건 위치가 이상하다.

| 지적 | 바꾼 것 | 파일 |
|---|---|---|
| 걷기 | 한 걸음의 앞 절반만 걷기 그림, 뒤 절반은 서 있는 그림(걷기1 → 서기 → 걷기2 → 서기). 비율은 Inspector `walkFramePortion`. 걷기 그림 자체는 인물마다 6자세 시트를 새로 생성(아래 생성 13~15) — 아직 프로젝트에 넣지 못함 | `HouseActor.cs` |
| 좌우 벽 창문 | 위아래 칸이 벽인 창문은 `window_side.png`(벽 윗면에 세로 창틀)를 쓴다. 이 그림은 생성이 아니라 기존 `wall_top`·`window` 그림의 색으로 코드(Pillow)가 그린 것 | `HouseSceneBuilder.cs`, `Assets/Art/Props/window_side.png` |
| 가구 위치 | 키 큰 가구(옷장·책장·책상·텔레비전·라디오·달력·찬장·개수대·세탁기·불단)를 전부 방의 북쪽 벽 줄로 옮김. 방석은 불단 앞 | `tools/mapgen/gen.py` → 빌더 `Map` |
| 큰 가구 | 이불 가로 두 칸 × 세로 두 칸(처음엔 세로 두 칸으로 했다가 Play 화면에서 인물보다 작아 보여 키움), 아이 이불 세로 두 칸, 욕조 가로 두 칸. 지도에 막힌 칸 문자 `=` 를 새로 두고 빌더 `PropExtends` 표에 적음. 한 칸보다 넓은 그림은 오른쪽으로 뻗게 놓는다 | `gen.py`, `HouseSceneBuilder.cs` |
| 방 채우기 | 조사할 수 없는 꾸밈 가구 표 `Decor`(화분·장식장·행등·우산꽂이·신발장·빨래 바구니·서랍장·조리대·냉장고·책가방·장난감 상자·나무·덤불·석등·물통·빨랫대는 막힌 칸, 깔개·족자·디딤돌은 밟는 장식). 그림 파일이 없으면 막힌 것은 어두운 네모로 나온다 | `HouseSceneBuilder.cs` |
| (함께 고침) 가려짐 | 가구와 인물의 그리는 순서를 칸의 세로 위치로 정함(`HouseActor.DepthOrder`). 키 큰 가구·나무 뒤로 가면 인물이 가려진다 | `HouseActor.cs`, `HouseSceneBuilder.cs`, `HouseFx.cs` |
| (함께 고침) 아이 앉기 | 아이가 자리 칸에 세워질 때 앉은 그림으로 시작하지 않던 것(자리 지정이 배치보다 먼저 불림) | `HouseChild.cs` |

- 유지한 것: 밥상·찻잔·아이 자리(T C F), 전화기·메모 위치, 문·창문 위치, 표식 칸, 소품 id와 조사 문장, 노크 순서, 듣는 거리.
- 지도 검사에 추가한 것: `=` 칸이 `PropExtends`·`Decor` 표와 정확히 맞는지, 밟는 장식이 가구 칸과 겹치지 않는지(`tools/verify/MapChecks.cs`).
- 확인(Unity 밖, `bash tools/verify/verify.sh`): 6항목 통과. 지도 검사에서 첫날 들리는 소리 6개(tv·clock·radio·fan·phone·door_front) + 찻잔, 둘째 날 노크 3곳 도달, 15일 사슬 phone → washer → breaker 3고리.
- 확인하지 못한 것: Unity 컴파일, 씬 재생성, Play 화면. 이 작업 중 제작자 PC와의 연결이 끊겨 프로젝트 폴더에 파일을 쓰지 못했고, 새 그림(생성 13~19)도 내려받지 못했다. 깊이 순서와 넓은 그림 배치는 화면에서 본 적이 없다.

#### AI 제작 로그 — 생성 13~19 (2026-11-24 11:27, Comfy Cloud, Nano Banana 2 Lite, 16:9)
결과물은 아직 Comfy Cloud 보관함에만 있다. 채택 여부: 작성 필요(프로젝트에 넣어 화면에서 본 뒤 적는다).

| 번호 | 내용 | 참조 그림 | prompt_id |
|---|---|---|---|
| 13 | 주인공 걷기 6자세(앞 2, 왼쪽 2, 뒤 2) | 주인공 3방향 시트 `2cebebdc-…` | `056dc805-76bc-4ba7-a1dd-ae3cc88f74f4` |
| 14 | 아이 걷기 6자세 | 아이 시트 `efd1ab2d-…` | `6a821b88-a0ea-44af-9526-063433ae0622` |
| 15 | 진짜 부모(그것) 걷기 6자세 | 부모 시트 `38d3431d-…` | `090bbaad-5872-408c-9214-235285cd9780` |
| 16 | 큰 가구 6개: 어른 이불(세로), 아이 이불(세로), 넓은 욕조, 작은 탁자 위 전화기, 세면대와 거울, 냉장고 | 없음 | `8b1e6763-dd5f-4fe0-a7d9-c2bc7c90c25a` |
| 17 | 꾸밈 가구 A: 서랍장, 화분, 행등, 낮은 장식장, 족자, 깔개 | 없음 | `4a48c2b8-dde0-4392-8012-b723ef8becb1` |
| 18 | 꾸밈 가구 B: 조리대(밥솥), 신발장, 우산꽂이, 장난감 상자, 책가방, 빨래 바구니 | 없음 | `5ead0dae-7c4f-4ed6-bd44-0dc752275c43` |
| 19 | 마당: 덤불, 석등, 나무, 물통, 디딤돌, 빨랫대 | 없음 | `72d66e94-99d6-42e3-9780-2bd6633ee2cc` |

프롬프트 원문(13. 14·15는 인물 묘사 괄호 부분과 마지막 주의 문장만 다르다):
```
Make a WALK CYCLE sprite sheet of this exact character, in exactly the same pixel art style, colors, proportions, size and level of detail as the input image (same navy yukata, gray-beige obi, short black hair with bangs hiding the eyes, sandals).
Draw SIX separate full-body walking poses of the same man in one horizontal row, evenly spaced with clear empty gaps, not touching:
1. front view, walking toward the viewer, LEFT leg stepping forward, arms swinging slightly.
2. front view, walking toward the viewer, RIGHT leg stepping forward, arms swinging the other way.
3. side view facing the LEFT edge of the image, mid-stride, legs clearly apart with the front leg forward and the back leg behind, arms swinging.
4. side view facing the LEFT edge of the image, the opposite stride: legs apart the other way, arms swinging the other way.
5. back view, walking away from the viewer, LEFT leg stepping.
6. back view, walking away from the viewer, RIGHT leg stepping.
The walking motion must be clearly visible in the legs and the hem of the yukata. All six have the same height and stand on the same baseline. Solid ordinary man, no glow.
Background: flat solid pure magenta (#FF00FF) everywhere. No floor, no shadows, no text, no labels, no numbers, no frame.
```
프롬프트 원문(16. 17~19는 물건 목록만 다르고 앞뒤 문장이 같다. 19는 "outdoor objects … yard"):
```
A sprite sheet of furniture for a classic 2D RPG Maker style horror adventure game set in a 1990s Japanese countryside house on a summer night. Pixel art with large, clearly visible square pixels, muted desaturated palette, no anti-aliasing, no gradients, medium brightness, no cast shadows. Every object is seen from the slightly elevated 3/4 top-down angle used by RPG Maker furniture tiles, drawn straight (not rotated, not isometric-diagonal): horizontal edges are horizontal and vertical edges are vertical.
Exactly SIX separate objects arranged in a clean grid of 3 columns and 2 rows, each centered in its own cell with wide empty gaps, nothing touching:
Top row, left to right: (1) an adult Japanese futon bed laid on the floor, seen from above, placed VERTICALLY with the pillow at the top and a gray-blue blanket, clearly twice as long as wide, big enough for an adult; (2) a smaller child's futon bed laid on the floor, seen from above, placed VERTICALLY with the pillow at the top and a faded patterned blanket, twice as long as wide; (3) a large old rectangular Japanese bathtub made of pale tiles, clearly twice as wide as tall, filled with still water, with a wooden lid board leaning beside it, front view from slightly above.
Bottom row, left to right: (4) a small narrow wooden side table with an old black rotary dial telephone standing on top of it; (5) a small white bathroom washbasin sink with a mirror cabinet above it; (6) an old pale green two-door refrigerator, about twice as tall as wide.
Background: flat solid pure magenta (#FF00FF) everywhere. No floor, no walls, no grid lines, no text, no labels, no numbers, no frame, no people.
```

### 2026-11-24 (4) — 걷기 그림과 정면 가구 다시 만들기 (제작자가 Unity에서 보고 지적)
| 지적(제작자) | 원인 | 바꾼 것 |
|---|---|---|
| 옆으로 걸을 때 좌우를 번갈아 본다 | 생성 13~15의 옆걸음 6장 가운데 5장이 오른쪽을 보고 있었는데, 방향을 확인하지 않고 "왼쪽 걷기"로 넣음(Claude의 실수) | 반대로 본 그림을 좌우 반전. 이후 생성분은 넣기 전에 머리 부분을 확대해 방향을 확인 |
| 걷는 게 말도 안 되게 부자연스럽다. 방향당 3장은 필요 | 서 있는 그림과 걷는 그림을 따로 생성해 머리 크기·몸 비율이 달랐음. 반 걸음마다 몸 크기가 바뀜 | 인물마다 9장(앞·옆·뒤 × 걷기1·서기·걷기2)을 한 시트로 생성(생성 21~23). 서 있는 그림도 같은 시트의 것으로 교체. 세 장을 머리 위치에 맞춰 정렬 |
| 너무 힘차게 걷는다. 조신하게 | 프롬프트가 "long stride, arms swinging" | 작은 걸음·곧은 몸·팔을 내린 자세로 다시 생성(생성 24~26). 주인공·진짜 부모·아이 모두 교체 |
| 찬장·개수대·가스레인지가 비스듬하다. 다 앞을 보면 된다 | 초기 생성분이 비스듬한 각도 | 정면 그림으로 다시 생성(생성 20). 같은 문제가 있던 책상·세탁기·텔레비전도 교체 |

- 그림을 내려받는 방법도 바꿈: 화면 캡처로 되읽던 것을, 브라우저에서 픽셀 값을 글자로 돌려받아 그대로 PNG로 만드는 방식으로(색 손실 없음).
- 유지: 그림 규격(인물 32×48, 한 칸 32px), 파일 이름, 걷기 순서(걷기1 → 서기 → 걷기2 → 서기).
- 확인: 방향은 확대 그림으로 확인. 움직이는 모습은 제작자가 Unity에서 봄. 채택 여부: 작성 필요(제작자).
- 남은 것: 아이의 앉은 그림(`child_sit`)은 예전 생성분이라 머리 비율이 조금 다르다. 아이 뒷모습 3장은 서로 차이가 작다.

| 번호 | 내용 | prompt_id |
|---|---|---|
| 20 | 정면 가구 6개(찬장, 개수대, 가스레인지와 주전자, 책상, 세탁기, 텔레비전) | `b22625c7-90c0-4e37-b29b-32b223547bd0` |
| 21·22·23 | 걷기 9장 시트: 주인공 / 아이 / 진짜 부모(힘찬 걸음, 교체됨) | `b60baab2-…` / `1a98352f-…` / `d8d54825-…` |
| 24·25 | 조신한 걸음 9장 시트: 주인공 / 진짜 부모 | `18097b77-9dd8-4200-b79a-d5dd30fdacc2` / `766a1854-461b-44dd-9ad0-f983c017b923` |
| 26 | 조신한 걸음 9장 시트: 아이 | `92e433bc-20cc-43de-b6da-9b5907817b2f` |

프롬프트 원문(24. 25·26은 인물 묘사만 다르다):
```
Make a complete RPG Maker style WALK ANIMATION sprite sheet of this exact character, in exactly the same pixel art style, colors, proportions and level of detail as the input image (same man: navy yukata, gray-beige obi, short black hair with bangs hiding the eyes, sandals).
He walks QUIETLY and MODESTLY, like a calm person in a narrow yukata walking slowly indoors: very SMALL short steps, body perfectly upright, both arms hanging straight down close to the body and NOT swinging, hands relaxed and open, no fists, no lunging, no running, no leaning forward. The feet are only a little apart, limited by the narrow hem of the yukata.
A clean grid of exactly 3 rows and 3 columns = NINE full-body sprites of the same man, all exactly the same size and height, each centered in its own cell with clear empty gaps, not touching.
Row 1 (FRONT view, facing the viewer): column 1 = small step with his left foot slightly forward; column 2 = standing still, feet together; column 3 = small step with his right foot slightly forward.
Row 2 (SIDE view, the whole body and the face turned toward the LEFT edge of the image in all three): column 1 = small step, front foot just a little ahead of the back foot, upright torso, arms down; column 2 = standing still, feet together, arms down; column 3 = the opposite small step, the other foot a little ahead, upright torso, arms down.
Row 3 (BACK view, seen from behind): column 1 = small step with the left foot; column 2 = standing still, feet together; column 3 = small step with the right foot.
In every row the head, torso, arms and clothes are identical between the three columns; only the feet and the bottom hem of the yukata change slightly, like consecutive animation frames. Solid ordinary man, no glow.
Background: flat solid pure magenta (#FF00FF) everywhere. No floor, no shadows, no text, no labels, no numbers, no grid lines, no frame.
```

### 2026-11-30 — "게임이 너무 재미없다" → 규칙 고도화 (ADR 0011, 수업 13주차)
제작자의 평가: "게임 너무 노잼." 수업 13주차 1교시(플레이어 눈으로 내 게임 보기)의 절차대로, 감상을 고치기 전에 구간별로 원인을 찾았다. 원인 표와 버린 대안은 `docs/adr/0011-scarce-noise-pressure-retry.md`.

| 원인(코드에서 확인) | 바꾼 것 | 유지한 것 |
|---|---|---|
| 소리 물건에 비용이 없어 고를 이유가 없다 | 한 밤에 한 번만 아이를 부른다(`NoiseBudget`). 쓴 물건은 고리가 꺼지고 안내 글이 바뀐다 | 듣는 거리 14걸음, 판정 시점, 못 들은 시도는 무료 |
| 둘째 날이 결과와 무관하게 3번으로 끝난다 | 노크 7번, 간격 5초 → 2초. 자리 근처 물건(6개)만으로는 다 막을 수 없다. 막음·열림을 따로 센다 | 막든 열리든 다음으로 넘어감, 창밖의 형체가 아이를 본다는 복선 |
| 15일은 다섯 방을 다 돌아야 한다 | 5개 중 3개 | 조사 문장, 정전과 소리 사슬 |
| 사흘째에 쫓기지 않는다(그것 2.4칸/초, 주인공 4~6.8) | 그것 3 + 0.35 × 열린 횟수(상한 4.6). 사진은 E 2초 누르고 있기. 송별불 240초가 밤 내내 줄어든다 | 붙잡히면 문밖으로, 창을 두드려 다시 들어옴, 결말 4종의 조건 |
| 그것이 가까운지 알 단서가 없다 | 심장 소리(간격 1.1 → 0.36초)와 화면 가장자리 어둡기 | 미니맵에 그것을 표시하지 않음 |
| 실패하면 서사 카드부터 | R = 그 밤부터, Shift+R = 처음부터. 반전 전에 불이 꺼지면 그 밤을 다시 시작 | 파일 저장 없음 |
| 정전 구간에 압박이 없다(소리 3번이면 끝) | 창밖의 그것이 간격을 두고 아이를 부른다. 닿기 전에 소리로 돌려세워야 한다 | 소리 사슬(전화기 → 세탁기 → 차단기), 그것이 창을 옮겨 다니는 연출 |
| 게임을 끝내는 방법이 없다(빌드에 필요) | 타이틀 화면, Esc 일시 정지, Q 끝내기 | — |
| 결말이 플레이 결과와 이어지지 않는다 | 결말 화면에 둘째 날 기록 한 문장과 본 결말 수 | 결말 문구 4개 |

- 규칙은 `Assets/Scripts/Core/Night.cs`(Unity 미참조)에 두고 EditMode 테스트 12개를 더했다(합계 28개).
- 지도 검사에 둘째 날 항목 2개 추가: 자리에서 들리는 물건 수 < 노크 수, 노크 7번을 서로 다른 물건으로 모두 막을 수 있는가.
- 연출 A안(`RingBurst`)을 임시 기본값으로 켰다. 한 밤에 한 번 규칙에서는 "아이가 들었는가"가 바로 보여야 해서다. 12주차 비교(제작자가 A·B를 고르고 이유 적기)는 아직 남아 있다.
- 조정값은 모두 Inspector에 있다(`HouseFlow`의 "조정값", "고도화 v4"). 숫자는 사람이 해 보기 전의 첫 값이다.

### 2026-11-30 (2) — 시작 서사를 컷신으로 (ADR 0012)
- 제작자 피드백: 시작할 때 글로 설정을 읽게 하는 것이 허접해 보인다. 다른 공포 쯔꾸르 게임처럼 인물이 움직이는 컷신으로 이야기를 짐작하게 하고, 글은 오봉 설명 한 장만 남긴다.
- 변경: 서사 카드 4장 → 1장. 나머지 3장의 내용(마중불, 떠돌던 나, 보이지 않음·문을 못 엶·불 하나에 한 사람)을 장면 5개로 바꿈. 위아래 검은 띠, 컷신 중 목표 줄·안내·미니맵 숨김, 머리 위 표시 3종("!", "?", "…"), 카메라 고정 화면.
- 유지: 오봉 카드 문장, 날짜 자막, 컷신 뒤 독백 두 줄, 건너뛰기(E), 컷신이 끝난 뒤의 상태(불 켜짐, 아이 자리, 주인공 현관 안).
- 그림: 머리 위 표시 3장(16×16)은 생성 AI가 아니라 코드(Pillow)로 그렸다.
- 확인: Unity 밖 타입 검사만 통과. Unity에서 실행한 적 없음(4절).

### 2026-11-30 (3) — 타이틀 메뉴와 배경 그림 (ADR 0013)
- 제작자 요청: 처음 화면에 "처음부터 / 이어서 / 도움말"을 넣고, 어울리는 메인 화면 그림을 Comfy Cloud로 만든다.
- 변경: 타이틀 메뉴, 도움말 창, 밤 단위 이어 하기(밤 번호와 노크 결과만 PlayerPrefs에 남김), 타이틀 배경 그림.
- 유지: R(이 밤부터 다시)·Shift+R(처음부터), 밤 안의 진행은 저장하지 않음.
- 제목 글꼴(제작자 요청 "마중불에 어울리는 글꼴을 찾아 바꿔라"): 후보 4개(Nanum Brush Script, East Sea Dokdo, Song Myung, Yeon Sung)를 타이틀 그림 위에 얹어 비교하고 East Sea Dokdo를 골랐다(Claude 판단. 제작자 판단: 작성 필요). 외부 글꼴이라 `docs/research/assets.md`에 제작자·원문·이용 조건을 적었다.

#### AI 제작 로그 — 생성 27 (타이틀 배경)
- 도구·모델: Comfy Cloud MCP, Nano Banana 2 Lite, 16:9(1376×768). prompt_id `731ccac9-1d76-4a54-b4a9-0ef963653e80`. 참조 그림 없음.
- 가공: 16:9로 가운데를 잘라 640×360으로 줄임(영역 평균), 색 단계를 채널당 32단계로 맞춤. 손으로 고친 곳 없음.
- 결과: 채택(첫 생성분). 오른쪽에 현관·마중불·아이의 뒷모습, 왼쪽 아래 어둠에 얼굴 없는 형체. 채택 이유(Claude 판단): 왼쪽이 비어 제목과 메뉴를 놓을 수 있고, 오프닝 컷신 첫 장면과 같은 순간이다. 제작자 판단: 작성 필요.
- 프롬프트 원문:
```
Title screen key art for a 2D pixel art folk horror adventure game set in the Japanese countryside during the Obon festival, 1990s, a summer night.
Pixel art with large, clearly visible square pixels (looks like a 320x180 image scaled up), limited muted palette of deep blue-black, dark teal, dull brown and one warm orange, no anti-aliasing, no gradients, no blur.
Composition, wide 16:9:
- RIGHT third: the entrance of an old wooden Japanese house seen from the front yard at night. A sliding wooden lattice door is half open and the inside is pitch dark. On the ground in front of the door, a small ritual welcoming fire (a little bundle of hemp stalks burning on a flat clay dish) glows warm orange and is the only light source. A small child with black bowl-cut hair, white T-shirt and dark shorts crouches beside the fire with their back to the viewer, looking at the flame.
- LEFT two thirds: almost empty darkness for the game title and menu. Deep night sky, the black silhouettes of a tiled roof edge and distant trees, a few faint fireflies. Far away in that darkness, near the lower left, a barely visible tall human silhouette in a kimono stands motionless on the garden path, facing the fire. It has no visible face. It is very dark and easy to miss.
- A thin trail of pale smoke rises from the fire.
Mood: quiet, lonely, uneasy, beautiful. Strong contrast between the small warm fire and the cold dark night.
No text, no letters, no logo, no numbers, no UI, no frame, no border, no watermark.
```

### 2026-11-30 (4) — 저장 키, 소리 파일 11개, 화면 연출 (ADR 0014)
- 제작자 요청: 타이틀 안내는 "정하기"만. 이어서 할 수 있게 저장하는 키 하나. 소리(메뉴에서 고를 때, 물건을 툭 칠 때, 메인 화면·집 안·송별불로 헤어질 때·아이가 따라올 때의 음악). 연출을 제대로.
- 변경
  - 타이틀 안내를 `E  정하기`만 남김. 타이틀의 Esc 끝내기 동작 제거.
  - 일시 정지 화면에 S 저장하기. 첫날 밤도 남김(오프닝이 끝날 때 자동, "이어서 (8월 13일 밤)"은 컷신 없이 첫날 밤부터). 첫날 밤의 R도 타이틀이 아니라 첫날 밤부터.
  - 소리 파일 11개를 `Assets/Audio/`에 넣음(음악 4, 효과음 7). 음악이 구간에 따라 바뀜: 타이틀 → 집 안 → (쫓기는 동안 없음) → 아이가 따라올 때 → 헤어질 때.
  - 화면 연출: 후처리(`HousePost`), 화면 흔들림·확대(`HouseCamera`), 불빛 흔들림(`HouseFlicker`), 대사 글자 찍힘, 타이틀 그림 움직임. 반전부터 집 안의 색이 빠지고, 아이가 등롱을 켜면 돌아온다.
- 유지: 규칙 전부(Core 코드와 테스트는 손대지 않음). 남기는 정보의 범위(밤 번호와 앞선 결과). 파일이 없으면 코드로 만든 소리를 쓰는 구조. 12주차 연출 A·B 비교(`noiseFeedback`)는 그대로이고 제작자 선택 대기.
- 소리 가공(Claude가 코드로 함. 귀로 들어 본 사람은 아직 없음): 효과음은 앞뒤 무음을 자르고 최대 진폭을 0.9로 맞춰 WAV(모노, 44.1kHz)로 저장. ignite만 스테레오, 최대 0.8. 음악은 끝 3초를 처음 3초에 겹쳐 섞어 되풀이 이음매를 없애고(30초 → 27초) 최대 진폭 0.7, OGG로 저장. 옮기는 과정에서 Opus(음악 96kbps, 효과음 64kbps)를 한 번 거쳤다.
- 쓰지 않은 생성본: bgm_game. 최대 진폭 0.015로 거의 무음이었고 에너지의 90%가 60Hz 아래(가장 센 곳 43Hz)였다. 대신 `tools/audio/synth_bgm_game.py`로 합성한 48초 곡을 넣었다(뜯는 현 소리 합성 + 낮은 5도 화음. 음계는 레·미♭·솔·라·시♭). 다시 생성하려면 약 18크레딧이 든다(제작자 결정 대기).
- 생성 결과가 프롬프트와 다른 점(수치로 본 것): knock은 세 번을 요청했지만 타격이 두 번이다. clatter는 한 번을 요청했지만 0초와 0.35초에 두 번이다(첫 타격만 잘라 tap으로도 씀). bgm_end는 20초쯤부터 소리가 사라지고 7초가량 무음이다(되풀이되면 쉬었다가 다시 시작한다).
- 사용 크레딧(Comfy Cloud 사용 기록 기준): 음악 4개 × 18.1 + 효과음 6개 3.86 = 76.26.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서 실행한 적 없음, 소리를 들어 본 적 없음(4절).
- 제작자 판단(작성 필요): 소리 11개 각각의 채택·보류, 음량, 연출 수치.

#### AI 제작 로그 — 생성 28~37 (소리 10개, ElevenLabs 효과음 모델)
- 도구·모델: Comfy Cloud MCP, `elevenlabs/sound-generation`(eleven_sfx_v2). 한 묶음으로 제출. 음악 4개는 30초·prompt_influence 0.45, 효과음은 0.6.
- 목적: 제작자가 요청한 소리 6종과, 이미 코드 소리로 쓰던 knock·ignite·heartbeat의 교체.

| # | id | 길이 | prompt_id | 결과 |
|---|---|---|---|---|
| 28 | bgm_title | 30초 | `4e1901b0-4f40-4ee9-b138-5f380e0a4878` | 사용 |
| 29 | bgm_game | 30초 | `7cb77dac-5b6d-457b-8411-dc75b94c15b2` | 쓰지 않음(거의 무음) |
| 30 | bgm_child | 30초 | `9c4641ad-85a1-40b2-9e81-8c96700fc5ee` | 사용 |
| 31 | bgm_end | 30초 | `f359e825-919c-44e8-8c8b-9c82aca19506` | 사용 |
| 32 | ui_move | 0.5초 | `01ebe004-e0a1-47a1-9392-27319e96b9fe` | 사용 |
| 33 | ui_confirm | 1초 | `adaea26d-384a-4c45-9ecb-5c9f49b8b11a` | 사용(주된 음 6.6kHz, 날카로운지 확인 필요) |
| 34 | clatter | 0.7초 | `957c9eea-d8a1-47a3-a321-3339b65915b3` | 사용(+ 첫 타격을 잘라 tap) |
| 35 | knock | 1.6초 | `59bd4b45-4ffa-4a80-8dc0-243fb0a53f47` | 사용 |
| 36 | ignite | 2초 | `0020a0c3-fa49-4ddf-9203-bc7cce8ec3eb` | 사용 |
| 37 | heartbeat | 0.6초 | `1c8ff7b5-b105-47b4-bd23-991a055eca8d` | 사용 |

- 프롬프트 원문:
```
[bgm_title] Title screen music for a quiet Japanese folk horror game on a summer night. A slow, lonely melody played on a single soft music box with long reverb, a few low sustained string notes underneath, faint night crickets far away. Sad, nostalgic and a little unsettling. Very sparse, slow tempo, no drums, no vocals. Steady quiet volume from start to end so it can loop.
[bgm_game] Quiet dark ambient background music for the inside of an old Japanese countryside house at night in a folk horror game. A very low warm drone with a slow, sparse, detuned piano note every few seconds and soft wooden creaks. Lots of space and silence. Uneasy but calm, no melody hook, no drums, no vocals, no sudden loud sounds. Steady quiet volume from start to end so it can loop.
[bgm_child] Gentle, warm, hopeful music for a scene where a small child walks through a dark house toward someone they cannot see. A simple tender melody on a soft felt piano with a quiet glockenspiel, slow tempo, a warm pad underneath. Bittersweet and kind, like a lullaby. No drums, no vocals. Steady volume from start to end so it can loop.
[bgm_end] Farewell music for the ending of a Japanese folk horror story, a send-off fire burning down on the last night of Obon. A slow, sorrowful, beautiful melody on solo piano with a distant shakuhachi flute and soft strings, slow tempo, lots of reverb. Parting, grief and acceptance. No drums, no vocals. Ends by fading out gently.
[ui_move] A single very short soft menu cursor tick: one small wooden click with a tiny high bell overtone. Dry, quiet, clean, no reverb tail.
[ui_confirm] A single small Japanese prayer bell 'ting' for confirming a menu choice: one clear bright high metal bell strike with a short gentle ring. Clean, quiet, no other sounds.
[clatter] A single light knock on a piece of old wooden furniture with knuckles, a dull short 'tok' thud with a small rattle of something on top. Close, dry, indoors, quiet room. Only one hit.
[knock] Three slow, heavy knocks on an old wooden sliding door from outside at night, evenly spaced, muffled and ominous, heard from inside a quiet house. No voice, no other sounds.
[ignite] A match is struck and a small bundle of dry straw catches fire: a quick scratch, a soft whoosh of flame, then gentle crackling. Close, quiet, outdoors at night.
[heartbeat] One single deep human heartbeat, a low muffled 'lub-dub' double thump, heard from inside the body. Dry, no reverb, nothing else.
```

### 2026-11-30 (5) — 방 조명, 인물 가독성, 목표 창 (ADR 0015)
- 제작자 지적: 불 같은 요소가 도형이다 / 인물과 배경이 구분되지 않는다 / 시작하면 어디로 가야 하는지 모른다(아이가 있는 방만 밝히자) / 왼쪽 위 목표 글이 성의 없다.
- 변경: 방 조명(아이가 있는 방만 밝음, 가 본 방은 어둑함, 정전 때 모두 꺼짐), 인물의 윤곽·자체 밝기·그림자, 화면 밖 목표를 가리키는 화살표, 목표 창·안내 칸·이름표와 창틀 그림, 목표 문장을 "할 일 + 도움말"로 다시 씀, 불꽃과 불 켜진 등롱 그림.
- 유지: 아이가 듣는 거리, 노크·추적·결말 규칙, 미니맵, 대사 내용.
- 그림: 불꽃 4장·등롱 2장·창틀·키 모양은 생성 AI가 아니라 코드(`tools/art/draw_fx.py`, Pillow)로 그렸다. 등롱은 기존 그림의 밝은 부분에 색을 입힌 것이다.
- 예상 화면: UI 배치는 집 미리보기 그림에 조명과 창을 합성한 그림으로만 확인했다(Unity 화면이 아님).
- 확인: Unity 밖 `verify.sh` 통과(Core 테스트 30개). Unity에서 실행한 적 없음(4절).
- 제작자 판단(작성 필요): 밝기 값, 인물 밝기, 목표 문장.

### 2026-12-01 — 제작자가 Unity에서 본 UI 문제 3건 수정
- 제작자 확인(Unity 실행 화면 3장): ① 앞 칸 안내가 "소리 내기 (아이는 이제 돌아보지 않는다)"처럼 설명이 길고 두 줄로 넘친다 ② 목표 창이 화면 왼쪽 위로 잘려 나간다 ③ 오른쪽 위의 조작 안내 줄은 도움말에 있으니 필요 없다.
- 원인과 수정
  - ②는 오류였다: 창을 밀어 넣는 연출에서 창의 제자리를 더하지 않고 위치를 (0,0) 기준으로 덮어썼다. 제자리를 기준으로 밀도록 고쳤다(`HouseUI.UpdateHud`).
  - ① 안내 문구를 짧게("이미 쓴 물건", "꾹 눌러 사진 세우기"), 한 줄로만 쓰고 칸 너비를 글 길이에 맞췄다.
  - ③ 오른쪽 위 조작 안내 줄을 없앴다. 조작은 타이틀의 도움말과 일시 정지 화면에 있다.
- 이 화면으로 확인된 것: 11/30 (4)·(5)의 코드가 Unity에서 컴파일되고, 창틀 그림·키 모양·목표 창·안내 칸이 화면에 나온다. 그 밖의 항목(방 조명, 소리, 저장 등)은 제작자 확인 대기.
- 수정 뒤 확인: Unity 밖 `verify.sh` 통과. Unity에서는 아직 다시 보지 않았다.

### 2026-12-01 (2) — 덜 어렵게, 더 무섭게 (ADR 0016)
- 제작자 평가: "공포게임인데 무섭지는 않고 그냥 어렵기만 하다." 정전 구간에서 깨는 방법을 몰라 막혔다.
- 변경(난이도): 소리 고리는 아이에게 들리는 물건에만, 노크 7번 → 5번, 정전 중 같은 물건 다시 쓰기 허용, 정전 부름 간격과 사흘째 추적 속도 완화, 정전 목표 창 고정, 사진 세우기 1.5초.
- 변경(공포): 정전 순간 등 뒤의 그것, 부를 때 흰빛, 거울 속 얼굴(한 번), 내 것이 아닌 발소리, 아이가 나를 쳐다봄, 사흘째 그것의 발소리와 떨리는 방 불빛.
- 유지: 결말 조건, 아이가 듣는 거리(14걸음), 15일 3/5, 송별불 240초.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서 실행한 적 없음.
- 제작자 판단(작성 필요): 바뀐 난이도로 한 판을 끝까지 해 본 결과, 놀람이 무서운지.

### 2026-12-01 (3) — UI 한 벌 다시 만들기 (ADR 0017)
- 제작자 평가: "게임 자체 UI의 퀄리티가 너무 떨어진다. 캐릭터는 괜찮다."
- 변경: UI 그림 16장을 새로 그리고(`tools/art/draw_ui.py`), 타이틀·목표 창·방 이름·미니맵·대사 창·선택창·날짜 카드·일시 정지·도움말·결말 화면을 같은 그림과 규칙으로 다시 배치했다. 일시 정지는 키 목록에서 메뉴로 바꿨다(되돌릴 수 없는 항목은 두 번 눌러야 실행).
- 유지: 문구(목표·대사), 규칙, 조작 키(E·M·Esc·R).
- 그림: 생성 AI가 아니라 코드(Pillow)로 그렸다.
- 예상 화면: 같은 좌표로 합성한 그림 4장으로만 확인했다(Unity 화면이 아님).
- 확인: Unity 밖 `verify.sh` 통과. Unity에서 실행한 적 없음.
- 제작자 판단(작성 필요): 새 UI의 채택·수정할 곳.

### 2026-12-01 (4) — UI 생김새 교체, 음악·효과음 재생성, 결말 그림 (ADR 0018)
- 제작자 평가와 승인: 새 UI(금테 창틀)가 "너무 올드하다, 공포 쯔꾸르다우면서 예쁘고 깔끔하게". 음악·효과음·그림 생성은 "진행시켜"(200 크레딧 한도).
- 변경: UI 그림을 평평한 면 + 얇은 선 + 붉은 낙관으로 다시 그림(코드, 생성 AI 아님). 이름표 상자를 창 안의 이름 줄로. 음악 4곡과 효과음 9개를 새 파일로 교체·추가. 문·발소리가 소리 파일을 먼저 찾게 함. 결말 화면이 결말별 그림을 받게 함.
- 유지: 화면 배치와 메뉴 동작(ADR 0017), 규칙, 문구.
- 소리 가공(Claude가 코드로 함): 음악은 앞뒤 무음을 자르고 끝 4초를 처음에 겹쳐 되풀이 이음매를 없앰(64초 → 42~56초), 최대 진폭 0.7, OGG. 풀벌레는 1.5초 겹침, 최대 0.5. 효과음은 무음 자르기, 모노, 최대 0.9, WAV. 옮기는 과정에서 Opus(음악 72kbps)를 한 번 거쳤다.
- 쓰지 않은 생성본: static(저음뿐이라 잡음으로 들리지 않음).
- 못 한 것: 결말 그림 4장은 생성까지만 했다. 내려받는 도중 제작자 컴퓨터와의 연결이 끊겨 프로젝트에 넣지 못했다. 오봉 소품 그림은 생성하지 않았다.
- 사용 크레딧(Comfy Cloud 사용 기록): 음악 4곡 5.8(GPU 21초) + 효과음 10개 15.15 + 그림 4장 34.4 = 55.35.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서 실행한 적 없음, 소리를 들어 본 적 없음.
- 제작자 판단(작성 필요): 새 UI, 음악 4곡, 효과음 각각의 채택·보류.

#### AI 제작 로그 — 생성 38~55 (음악 4, 효과음 10, 그림 4)
- 도구·모델: Comfy Cloud MCP. 음악은 템플릿 `audio_ace_step_1_5_split`(ACE-Step 1.5 turbo, 64초, 가사 칸 `[Instrumental]`). 효과음은 `elevenlabs/sound-generation`(prompt_influence 0.6, 풀벌레만 0.5). 그림은 Nano Banana 2 Lite 16:9, 타이틀 그림(생성 27)을 참조 그림으로 줌.

| # | id | prompt_id | 결과 |
|---|---|---|---|
| 38 | bgm_title (60bpm, D minor) | `a3795881-8c2c-4e9c-920b-7e0d4326c39e` | 사용 |
| 39 | bgm_game (54bpm, A minor) | `acdf853b-1faf-47fa-b198-d77bcac1444e` | 사용(저음 비중 65%, 확인 필요) |
| 40 | bgm_child (66bpm, F major) | `35e7b730-d3db-47c6-a135-e1324757d489` | 사용 |
| 41 | bgm_end (58bpm, E minor) | `533efd77-8eec-44ab-9d06-47a192fd2394` | 사용 |
| 42 | ring 2초 | `e793d996-4b60-481e-bd27-abf86a4091ca` | 사용 |
| 43 | static 1.5초 | `cff2fe84-94eb-4236-8907-0d5ffdd79227` | 쓰지 않음 |
| 44 | chime 2.5초 | `0cb4a833-e0fa-4c05-bd29-f66cb9e0c501` | 사용 |
| 45 | water 1.2초 | `e3659fac-2d02-4703-b0cb-b1c01ff3c45f` | 사용 |
| 46 | breaker 1.5초 | `c3fd3021-dee0-40f9-a7b4-306f953e6348` | 사용 |
| 47 | photo_stand 0.8초 | `80e61f1d-8a87-44bd-817a-98dba2b0974c` | 사용 |
| 48 | sting 1.6초 | `892fd1c2-b2ab-4626-8ccb-680c23c418d4` | 사용 |
| 49 | door 1.4초 | `b51c2fe5-0413-44f2-a30c-8f942c14447c` | 사용 |
| 50 | step 0.6초 | `362c6ed6-1093-48a9-a196-aa8638c8bffe` | 사용(저음 89%, 작은 스피커에서 들리는지 확인 필요) |
| 51 | amb_night 12초 | `544faf3f-875f-4d0b-a3f3-0575c3aaac59` | 사용 |
| 52 | ending_farewell | `da64179b-eb40-45bd-97f0-cdd7bf72560a` | 사용(12/2 적용) |
| 53 | ending_stolen | `1e1f8cae-1a2a-4663-b117-d2ee1f964219` | 사용(12/2 적용) |
| 54 | ending_gaveway | `5e4a9d1a-ba78-41de-af99-4eb207b355af` | 사용(12/2 적용) |
| 55 | ending_fireout | `2bb20a0e-e9dd-4973-b853-3e8991780eb4` | 사용(12/2 적용) |
| 56 | scare_face (놀람 얼굴, 도트 아님) | `5a967b56-e227-4c0c-8bf4-e7751d83aeb3` | 미사용(59로 교체) |
| 57 | cg_window (창밖의 형체) | `d36867e2-dea2-4053-9fa7-f7ba79968c9f` | 미사용(60으로 교체) |
| 58 | scare_reach (뻗는 손) | `a8380d11-a7cb-43af-a4a4-e446a89eeb9b` | 미사용(61로 교체) |
| 59 | scare_face 2차 (노 가면 얼굴, 붉은 촛불빛) | `bd04c3ba-77c1-4f67-a3a4-18a9409966fa` | 미사용(62로 교체: 다른 게임과 겹침) |
| 60 | cg_window 2차 (붉은 창 너머의 형체) | `fa1796da-30b8-4b2a-8408-0c59c39fb1fb` | 미사용(63으로 교체) |
| 61 | scare_reach 2차 (붉은 복도에서 달려드는 형체) | `1cea4d5e-4df4-4246-b84d-31fdf56911c3` | 미사용(64로 교체) |
| 62 | scare_face 3차 (얼굴을 덮은 흰 천) | `ca07d900-56af-4066-a774-887104b96740` | 사용(12/4) |
| 63 | cg_window 3차 (마중불에 비친 창밖의 형체) | `4143424d-01a1-4fe1-9b2a-d3a3d2e01381` | 사용(12/4) |
| 64 | scare_reach 3차 (복도에서 손을 뻗는 형체) | `923ef3fe-3eb0-49b3-aa3f-f4111ab93453` | 사용(12/4) |

- 프롬프트 원문(음악은 tags 칸):
```
[bgm_title] Japanese folk horror game title theme. Slow, sparse, melancholic melody on solo koto and a soft music box, distant breathy shakuhachi, dark warm ambient pad underneath. Summer night, nostalgic and uneasy. Minimal arrangement, lots of space. Instrumental, no drums, no percussion, no vocals.
[bgm_game] Quiet eerie exploration music for an old Japanese wooden house at night, horror adventure game. Sparse slow koto plucks, a low sustained string drone, occasional soft detuned piano note, subtle tension, calm and uneasy. Clearly audible mid-range melody fragments, minimal, lots of silence. Instrumental, no drums, no percussion, no vocals.
[bgm_child] Gentle warm bittersweet lullaby. A simple tender melody on soft felt piano with a quiet glockenspiel and music box, slow, hopeful and kind, a warm soft string pad underneath. Emotional game soundtrack. Instrumental, no drums, no percussion, no vocals.
[bgm_end] Sorrowful, beautiful farewell theme for the ending of a Japanese ghost story. Slow solo piano melody with soft strings and a distant shakuhachi flute, grief and quiet acceptance, cinematic, lots of reverb. Emotional game soundtrack. Instrumental, no drums, no percussion, no vocals.
[ring] An old black rotary telephone ringing once with a mechanical bell, in a quiet Japanese house at night. Close, dry, no voices.
[static] A short burst of old CRT television static switching on: a click, then harsh white noise hiss and crackle. Indoors, close.
[chime] A Japanese glass furin wind chime tinkling gently a few times in a light breeze. Delicate, clear, quiet summer night, no other sounds.
[water] A short splash of tap water running into a metal kitchen sink, then the tap is shut off. Close, dry, indoors.
[breaker] A heavy electrical breaker switch thrown with a loud hard clack, followed by a short low electrical hum that dies away. Indoors, close.
[photo_stand] A small wooden picture frame being stood upright on a wooden shelf: one soft wooden clack with a tiny rattle. Close, dry, quiet room.
[sting] Horror jump scare sting: a sudden sharp dissonant high violin screech together with a deep low boom, very fast attack, short dark reverb tail. No voices.
[door] An old Japanese wooden sliding door rattling open quickly, wood sliding on a wooden track with a clatter at the end, and a small gust of night air. Close, indoors.
[step] One single heavy slow footstep on an old creaking wooden floor: a low dull thud with a short wood creak. Close, dry, indoors, nothing else.
[amb_night] Night ambience of the Japanese countryside in summer: steady chirping crickets and a few distant frogs, calm and continuous at an even volume. No wind, no voices, no cars, no music.
[ending 공통 앞머리] Ending illustration for the same 2D pixel art folk horror game as the reference image. Same art style, same old Japanese countryside house (and the same child) as the reference.
[ending 공통 끝] Pixel art with large, clearly visible square pixels (looks like a 320x180 image scaled up), limited muted palette of deep blue-black, dark teal, dull brown and (one) warm orange, no anti-aliasing, no gradients, no blur. Leave the upper middle of the image dark and uncluttered. No text, no letters, no UI, no border.
[ending_farewell] Scene: the next year's Obon night. The entrance of the old wooden house seen from the yard. TWO small welcome fires burn side by side in clay dishes on the ground in front of the entrance, and one lit paper lantern hangs beside the sliding door. The child crouches by the two fires, calm, looking at them. A few fireflies. Quiet, warm, bittersweet mood.
[ending_stolen] Scene: a dark country road at night leading away from the house gate. In the foreground a lone adult figure in a dark yukata, seen from behind, walks away down the road carrying one small glowing fire in a clay dish; the fire is the only light. Far behind at the gate of the house, a second faint dark figure stands still in the darkness with no light, left behind. Lonely, cold, uneasy mood.
[ending_gaveway] Scene: Obon night at the entrance of the old wooden house. ONE welcome fire burns in a clay dish in front of the entrance. The child sits by the fire, and beside the child sits a faint, gentle, translucent adult figure, together and at peace. Far away at the left edge of the image, outside the wooden fence in the dark, a single dark lonely figure stands and watches them, with no light of its own. Quiet, sad, accepting mood.
[ending_fireout] Scene: the entrance of the old wooden house at night. The fire in the clay dish on the ground has gone out: no flame, only cold ash and a thin line of smoke. Two dark faceless adult figures stand motionless side by side in front of the dark entrance, waiting. All windows are dark, nobody else is there. Ominous, cold, silent mood, almost no warm color.
```

### 2026-12-02 — UI를 금선 디자인으로, 글꼴 교체, 결말 그림 적용 (ADR 0019)
- 제작자 요청: "마중불 글꼴을 더 잘 어울리게, UI를 더 고급지고 예쁘게."
- 변경: UI 그림 17장을 매끈한 그림(화면 1:1)으로 다시 그림. 제목류 글꼴 East Sea Dokdo → Diphylleia, 본문 글꼴 Galmuri11 → Gowun Batang. 결말 그림 4장을 내려받아 넣고 결말 화면의 글을 왼쪽으로 모음. 12/1 (4)의 묶음(소리 교체 등)도 이번에 함께 프로젝트에 넣었다.
- 유지: 화면 배치와 메뉴 동작, 규칙, 문구.
- 그림 가공(Claude): 결말 그림은 1376×768 → 640×360으로 줄이고 색을 채널당 32단계로 맞췄다. 네 장 모두 눈으로 보고 결말 내용과 맞는지 확인했다.
- 외부 글꼴 2개(OFL)를 추가해 `docs/research/assets.md`에 적었다.
- 예상 화면: HUD·대사·일시 정지·타이틀·결말을 합성한 그림으로 확인했다(Unity 화면 아님).
- 확인: Unity 밖 `verify.sh` 통과. Unity에서 실행한 적 없음.
- 제작자 판단(작성 필요): 새 UI와 글꼴의 채택, 결말 그림 4장의 채택.

### 2026-12-03 — 정전 길 안내, 밝기, 들림 표시 (ADR 0020)
- 제작자가 12/2 묶음을 Unity에서 실행하고 캡처 2장(첫날 거실, 일시 정지 메뉴)과 함께 지적: (1) 정전에서 아이를 다용도실까지 데려가는 방법을 모르겠다, (2) 너무 어둡다. 주인공 둘레라도 밝아야 한다, (3) 아이 머리 위 "!"가 언제 뜨는지 모르겠다.
- 캡처에서 확인된 것(Claude가 캡처를 봄): 12/2의 금선 UI·글꼴이 Unity에서 컴파일되어 표시된다. 목표 창(날짜 줄·제목·도움말·진행 점 3개), 방 이름 띠, 미니맵 틀, 앞 칸 안내(E 키 모양 + "소리 내기"), 일시 정지 메뉴 여섯 항목과 고른 항목 막대가 창 안에 들어가 있다. 전등이 꺼진 현관과 마당은 가구가 거의 보이지 않을 만큼 어둡다.
- 변경(Claude 작성, Unity 미확인): ADR 0020의 세 묶음. 규칙 추가는 `Core/SoundChain.cs`(지금 울릴 물건)와 `GridMap.DistancesFrom`, 테스트 6개. 새 컴포넌트 `HouseBeacon`(씬 빌더가 `GuideBeacon` 오브젝트를 만들어 `HouseFlow.beacon`에 연결).
- 바뀐 조정값: `GlobalLight` 0.12 → 0.3, 주인공 빛 3.6칸 → 6.5칸, `dimIntensity` 0.2 → 0.38, `blackoutDim` 0.6 → 0.3, `baseVignette` 0.3 → 0.22, `blackoutChildWait` 20 → 0(돌아가지 않음), "!" 0.9초 → 1.4초.
- 밝기 값은 캡처의 화면 색에서 역산해 정했다(현관 바닥이 약 (30,40,60)으로 보였다). Unity에서 눈으로 맞춘 값이 아니다.
- 확인: Unity 밖 `verify.sh` 통과(Core 테스트 36개, 지도 검사에 길 안내 따라가기 추가: 전화기 → 세탁기 → 차단기). Unity에서 실행한 적 없음.
- 제작자 판단(작성 필요): 밝기가 알맞은지, 정전 길 안내가 너무 쉬운지(끄는 스위치 `Blackout Guide`), 안내 문구 "아이 부르기"의 채택.

### 2026-12-04 — 놀람 그림, 타이틀 로고, 조용한 HUD, 도움말 (ADR 0021)
- 제작자 요청: 놀람은 도트보다 무서운 그림으로, 쯔꾸르 공포의 서늘함을 살리고 싶다. "마중불" 글씨가 별로다(일본어·한자 검토), 제목 글꼴은 메인 화면에서만, 왼쪽 위 할 일 표시가 과하다, 도움말 개선. 과제 4에 넣을 화면은 Claude가 직접 플레이해 캡처할 것.
- 생성(Claude, Comfy Cloud Nano Banana 2 Lite, 3장, 프롬프트는 영어): 생성 56~58. 공통 조건 "Japanese folk horror adventure game의 이벤트 CG, 도트가 아닌 그림, 상복 차림의 여자, 검정·청회색·검붉은색, 필름 입자, 피·상처·글자 없음". 56 = 어둠 속에서 떠오르는 얼굴 클로즈업, 57 = 집 안에서 본 젖빛 유리창과 바깥에 붙어 선 형체, 58 = 복도 바닥에서 올려다본, 두 손을 뻗어 오는 인물. 한 번에 채택(다시 생성하지 않음).
- 가공(Claude): 1376×768 → 960×540, JPEG(품질 0.82). 세 장을 눈으로 보고 내용이 맞는지 확인.
- 로고(Claude): `tools/art/draw_logo.py`로 그림. 일본어 글꼴 후보 일곱 개를 같은 글자로 비교해 Shippori Mincho B1 Regular를 골랐다(Claude 판단. 제작자 판단: 작성 필요).
- 변경: ADR 0021. 규칙 변경 없음. 에디터 전용 키 F7(바로 정전)·F9(화면 저장) 추가.
- 확인: Unity 밖 `verify.sh` 통과.
- 제작자 판단(작성 필요): 로고(일본어 + 작은 한글)의 채택, 그림 세 장의 채택과 놀람 횟수, 한 줄 HUD.
- Unity 확인(2026-12-04 02:57~03:01, 제작자 요청으로 Claude가 제작자 PC의 Unity를 화면 조작으로 실행. 중간에 제작자가 멈추라고 해서 여기까지만 봄):
  - 12/3·12/4 묶음이 컴파일됨(Console 오류 0, 경고 2: `FindObjectsByType`의 정렬 인자가 구식이라는 경고). 씬 다시 만들기 성공("그림 114개, 소리 20개를 연결").
  - Play에서 본 화면: 타이틀(로고 그림·메뉴·E 정하기), 도움말 창(조작 5줄·규칙 5줄이 창 안에 들어감), 오봉 카드, 오프닝 건너뛰기, 8월 13일 첫 독백, 한 줄 목표 띠와 그 아래 도움말, 미니맵, 거실로 걸어 들어가기, 선풍기 앞의 고리와 "E 아이 부르기".
  - 밝기: 전등이 꺼진 현관·마당의 가구가 보인다(12/3에 올린 값).
  - 찾은 문제: 타이틀에서 연 도움말 창에 로고와 메뉴가 비쳐 보임 → 창 뒤를 어둡게 덮도록 수정(수정 뒤 Unity 미확인).
  - 아직 보지 못한 것: E를 누른 뒤의 알림과 "!", 정전 길 안내, 놀람·컷인 그림, 일시 정지 창, 결말.
  - 에디터 전용 F9로 저장한 화면 4장: `.scratch/captures/`(타이틀, 도움말, 첫날 시작, 선풍기 앞).

### 2026-12-04 (2) — 화면 분위기를 검정 + 붉은 촛불빛으로 (ADR 0022)
- 제작자가 Shadow Corridor(그림자 복도) 화면 4장을 보내며 "이런 느낌대로 진행". 참고 화면은 Claude가 보고 공통점(검정 바탕, 붉은·주황 빛, 촛불, 테두리 없는 가는 글씨 HUD)을 뽑았다. 그림 자체를 가져다 쓰지 않았다.
- 변경(Claude, Unity 미확인): 조명 색과 세기, 후처리 값, UI 바탕색(`tools/art/recolor_ui.py`로 그림 7장의 남색 픽셀만 바꿈), 목표 표시를 글자와 "n / m"으로, 미니맵 색. 규칙 변경 없음. 시점(탑다운 2D)은 그대로.
- 같은 날 03:01 이후 제작자 지시로 화면 조작을 멈췄다. 이 묶음은 Unity에서 실행해 보지 않았다. 씬을 다시 만들어야 반영된다.
- 판단 자료: 실제 캡처 한 장을 보정해 만든 예상 그림(벽 그림자 + 따뜻한 빛 + 낮은 채도)을 제작자에게 보였다(Unity 화면 아님).
- 제작자 판단(작성 필요): 붉은 분위기의 채택, 밝기.

### 2026-12-04 (3) — 놀람 그림 3장을 노 가면 얼굴·붉은빛으로 다시 생성
- 제작자 판단: 1차 그림(생성 56~58, 청회색 얼굴의 그림체)은 원하는 느낌이 아니다. "최대한 그림자 복도처럼 서늘하게, 붉은 분위기, 귀신 얼굴도 그림자 복도풍."
- 도구·모델: Comfy Cloud, Nano Banana 2 Lite(`vertexai/nano-banana-2-lite`), 16:9, 장당 한 번 생성. 참조 이미지 없음(글 프롬프트만). 제작자가 보낸 Shadow Corridor 화면은 생성 도구에 올리지 않았다(수업 규칙: 권한을 확인하지 않은 자료를 참조 이미지로 올리지 않는다). 그 게임에서 가져온 것은 "검정 + 붉은 촛불빛", "노(能) 가면 같은 얼굴"이라는 방향이고, 노 가면은 일본 전통 가면이다. 인물은 이 게임의 설정대로 검은 상복 차림으로 적었다.
- 프롬프트(영어 원문 요지, 전문은 Comfy Cloud 작업 기록의 prompt_id로 확인):
  - 59: "Jump-scare image for a Japanese horror game, dark realistic 3D render look, not pixel art … a woman whose face is a traditional Japanese Noh mask of a young woman, chalk-white lacquer, hollow black slit eyes, hairline cracks, one thin streak of old dark red paint … lit only from below by one red-orange candle … crushed blacks, saturated red, heavy film grain. No blood, no wounds, no text."
  - 60: "… from inside a small dark tatami room … a wide window of frosted glass panes glowing dull deep red from a fire outside. Pressed against the glass from outside is the blurred black silhouette of a tall thin woman in a kimono; a pale white oval where her face should be, one pale hand flat on the pane … palette strictly black and saturated crimson."
  - 61: "… first-person view in a pitch-dark narrow wooden hallway: a tall woman in a black mourning kimono, her face a white Noh mask, lunges straight at the camera, both pale hands reaching … a single candle far behind her throws saturated red-orange light."
- 생성 결과와 선택 이유(Claude가 세 장을 눈으로 확인): 59 = 아래에서 붉게 비친 가면 얼굴, 눈에서 내려오는 검붉은 줄 / 60 = 붉게 빛나는 창 너머에 손을 댄 형체, 앞에 밥상과 찻잔(이 게임의 거실과 맞음) / 61 = 붉은 복도에서 두 손을 뻗고 달려드는 가면의 형체. 세 장 모두 요청한 색과 얼굴이라 채택. 다시 생성하지 않음.
- 직접 수정한 부분(Claude): 1376×768 → 960×540, JPEG 품질 0.82. 그림 내용은 손대지 않았다.
- 테스트 결과: Unity에서 뜨는 장면은 아직 보지 못했다(파일 이름이 같아 코드는 그대로다).
- 최종 사용 여부: 사용(1차 3장은 프로젝트에서 뺐다).
- 제작자 판단(작성 필요): 2차 3장의 채택. 59의 눈 아래 붉은 줄이 과한지.

### 2026-12-04 (4) — 3~5분 한 판으로 축소, 귀신 얼굴을 흰 천으로 (ADR 0023)
- 제작자 결정: (1) 수업 운영 원칙(3~5분 안에 완결되는 버티컬 슬라이스)에 맞춰 분량을 줄인다. (2) Shadow Corridor를 베낀 느낌이 들지 않게 한다.
- 분량(Claude 작성, Unity 미확인): 알리기 → 정전 → 결말 2종(성공 "빼앗은 불", 실패 "남은 자리")으로 한 밤에 끝난다. 규칙 `Core/SliceRule.cs`와 테스트 2개. 네 밤짜리는 `Short Slice`를 끄면 그대로 돈다.
- 그림 3장 다시 생성(Comfy Cloud, Nano Banana 2 Lite, 16:9, 참조 이미지 없음, 장당 한 번):
  - 바꾼 이유: 2차 그림(생성 59~61)의 노 가면 얼굴은 Shadow Corridor의 귀신과 겹친다. 이 게임의 설정(오봉에 돌아온 죽은 이)에서 나온 얼굴로 바꿨다: 장례 때 고인의 얼굴에 덮는 흰 천.
  - 프롬프트 요지(영어 원문은 prompt_id로 확인): 62 "… a woman in a black mourning kimono whose whole face is hidden under a square of thin white cotton cloth, the plain white face cloth that is laid over the face of the dead at a Japanese funeral. The cloth is damp and clings to her face … lit only from below by a small wood fire … No mask …" / 63 "… window of frosted glass panes glowing dull ember red from a small welcoming fire burning in the yard outside … a pale white square, a funeral face cloth … a low round wooden table with two teacups …" / 64 "… bends over the camera and reaches down with both thin pale hands … face completely hidden under a square white funeral face cloth … a paper lantern far behind her …"
  - 생성 결과와 선택 이유(Claude가 눈으로 확인): 62 = 젖은 흰 천 아래로 눈·입의 윤곽이 비치는 얼굴 / 63 = 붉은 창 너머에 손을 댄, 얼굴 자리에 흰 네모가 있는 형체. 마당의 불과 찻잔 두 개가 들어 있어 이 게임의 장면과 맞는다 / 64 = 붉은 복도에서 흰 천을 늘어뜨리고 두 손을 뻗는 형체. 세 장 모두 채택.
  - 직접 수정한 부분(Claude): 960×540으로 줄이고 JPEG(품질 0.78). 내용은 손대지 않았다.
  - 테스트 결과: Unity에서 뜨는 장면은 아직 보지 못했다. 최종 사용 여부: 사용.
- 오늘 생성에 쓴 크레딧: 그림 9장, 약 78(장당 약 8.6 기준. 청구 내역은 확인하지 않음). 최종으로 쓰는 것은 3장이다.
- 제작자 판단(작성 필요): 한 판의 두 결말 문구, 실패 조건(창에 두 번), 흰 천 얼굴의 채택.

### 2026-12-04 (5) — 오류 검토, 한 판을 3~5분에 묶는 시간 제한
- 제작자 요청(15:01): "오류 검토하고 3~5분에 맞게."
- 컴파일 확인(간접): 프로젝트 폴더의 `Library/ScriptAssemblies/Assembly-CSharp.dll`·`Majungbul.Core.dll`·`Assembly-CSharp-Editor.dll`이 12/4 03:39에 새로 만들어졌고, 마지막으로 넣은 스크립트(03:34, ADR 0023 묶음)보다 뒤다. Unity가 그 묶음까지 오류 없이 컴파일했다는 뜻이다. Console을 직접 본 것은 아니다. `House.unity`는 03:31에 다시 만들어졌다(ADR 0022까지 반영).
- 코드 검토(Claude가 한 판의 경로를 읽으며 따라감: 알리기 → 마무리 → 정전 → 부름 → 복구/실패 → 결말 → 다시 하기):
  - 문제 1: 한 판에 시간 상한이 없었다. 아이를 움직이지 못하면 끝나지 않는다 → 마중불 180초(`sliceFireSeconds`)가 다 타면 "꺼진 불"로 끝나게 했다. 규칙은 `SliceRule.Decide`에 넣고 테스트 1개 추가(Core 39개).
  - 문제 2: 정전 중 물건을 처음 울릴 때마다 조사 문장 창이 떠서 E로 닫아야 했다(8월 13일용 문장이라 정전 상황과도 안 맞음) → 한 판의 정전에서는 띄우지 않는다.
  - 문제 3: 결말 기록 문장이 "문을 두드렸다"로 나왔다(한 판에는 노크가 없다) → "창밖에서 아이를 n번 불렀다"로.
  - 확인만 한 것(문제 없음): 차단기 참조는 시작 때 잡힌다, 목표 띠를 끄는 코드는 같은 오브젝트의 Image라 안전하다, 다시 하기는 오프닝 없이 알리기부터 시작한다, 정전 시작 때 부름 횟수가 0으로 돌아간다.
- 이 묶음은 Unity에서 컴파일·실행해 보지 않았다(Unity 밖 `verify.sh`만 통과).
- 제작자 판단(작성 필요): 불 180초가 알맞은지(직접 재 본 한 판의 시간을 여기에 적는다).

### 2026-12-07 — UI를 다시 그림, 12/5에 찾은 버그 세 개 수정 (ADR 0024)
- 계기: 14주차 피드백에서 교수님이 "UI가 너무 별로고 대충 만든 것 같다". 제작자 요청: "좀 올드한 느낌이 나지만 올드하지 않은 느낌으로", 피드백 받기 좋게 더 개선.
- UI(Claude, 코드로 그림. 생성 AI 안 씀): `tools/art/draw_ui.py`를 새로 써서 그림 17장을 다시 그림. 색 세 가지(먹색·뼈색·불씨 빨강), 1픽셀 선과 모서리 꺾쇠, 픽셀 커서·불꽃. 시스템 글자는 픽셀 글꼴 Galmuri11, 이야기 글은 바탕체로 역할을 나눔. 목표 줄은 "0/3"을 앞에 빨갛게.
- 판단 자료: 12/5에 저장한 실제 게임 화면 위에 새 그림을 얹은 시안 4장(`docs/adr/0024-ui-mock.png`). Claude가 보고 정함.
- 버그(Claude, 원인을 코드에서 찾음): (1) 아이 머리 위 "!"가 안 보임 → 오프닝 건너뛰기 표시가 첫 독백에서 다시 켜지던 것, (2) 타이틀 "이어서"가 예전 네 밤짜리 기록을 보임 → 한 판짜리는 첫 밤으로, (3) 정전 진행 수가 늘어남 → "남은 소리 n"으로.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서 실행해 보지 않았다(씬을 다시 만들어야 반영).
- 제작자 판단(작성 필요): 새 UI의 채택, 픽셀 글꼴과 바탕체를 나눈 규칙.

### 2026-12-13 — 릴리스 관문에 맞춘 수정 일곱 가지 (ADR 0025)
- 계기: 수업 12~15주차 자료와 16주차 안내를 읽고 게임을 검토(12/12, Claude가 코드와 12/5 실행 기록으로 검토). 제작자: "싹 고쳐 달라, 교수님 자료에 맞춰서."
- 15주차의 범위 동결을 따랐다: 새 기능·새 콘텐츠·새 생성 에셋 없음. 고치거나 뺀 것만 있다.
- 변경(Claude 작성, Unity 미확인): 실패 조건 2 → 3회와 첫 부름 18 → 25초, 창에 닿은 횟수 알림, 줄인 메뉴(이어서·저장하기·처음부터 제거), R 키는 결말 화면에서만, 다시 하기의 상태 초기화, 한 판짜리 도움말, 아이가 듣는 소리에는 조사 문장 창을 띄우지 않음.
- 그림(Claude, 코드로 색 보정. 생성 AI 안 씀): 타이틀 배경 1장과 결말 그림 4장을 `tools/art/grade_red.py`로 검정·붉은색 계열로 바꿈. 원본(이전에 생성해 가공한 푸른 밤 그림)은 `ArtSource/ui-original/`에 보존. 직접 수정 내용 = 색 대응표(밝기 → 색)와 밝기 1.7배. 픽셀 위치는 그대로. 전후는 `docs/adr/0025-grade-before-after.png`.
- 수치의 근거: 12/5 실행에서 정전 시작 뒤 약 70초에 실패 결말이 났다(아이를 막지 않았을 때). 3회·25초는 계산으로 정한 값이고 사람이 해 보고 정한 값이 아니다.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서는 12/5 이후 아무것도 실행하지 않았다(12/7, 12/13 변경 모두).
- 제작자 판단(작성 필요): 실패 3회·첫 부름 25초가 알맞은지(직접 해 본 뒤), 붉게 바꾼 타이틀·결말 그림의 채택.

### 2026-12-13 (2) — 다른 게임의 UI·UX 원칙으로 다듬기 (ADR 0026)
- 계기: 제작자: "다른 괜찮은 게임들의 UI·UX를 알아보고 개선할 수 있는 것을 적용해 달라. 내일이 피드백이다."
- 조사(Claude, 웹 검색): 공포 게임 HUD·온보딩·피드백에 관한 글 8개에서 원칙 7개를 뽑아 현재 화면과 대조. 출처는 ADR 0026 끝에 적음.
- 변경(Claude 작성, Unity 미확인): 정전 때 바닥의 길 안내 점(`GridMap.PathTo`, `HouseBeacon.ShowTrail`), 미니맵을 정전부터 보임, 첫 조작 안내 1회, 마중불 1/4 경고(글 + 화면 맥박), "창 1/3" 표시, 이미 쓴 물건 안내에서 E 키 모양 제거, 결말 화면 키 안내를 키 모양으로.
- 추가(같은 날 14:52, 제작자가 Unity 캡처를 보내며 "왜 이리 구리지"): 왼쪽 위 목표 묶음을 다시 배치(왼쪽 선 하나, 목표 글 → 불 막대 → 힌트 순서, 세는 말은 빨강, 막대 틀을 코드로 다시 그림). 이 캡처로 12/13 코드가 Unity에서 컴파일되고 정전 구간까지 실행된다는 것은 제작자가 확인한 셈이다(그 밖의 항목은 미확인).
- 범위 동결: 새 규칙·콘텐츠·생성 에셋 없음. 길 안내 점은 `guideTrail`을 끄면 이전과 같다.
- 확인: Unity 밖 `verify.sh` 통과(Core 테스트 42개). Unity에서는 실행하지 않았다.
- 제작자 판단(작성 필요): 길 안내 점을 둘지(과제 4의 "정전 안내의 양" 질문과 겹친다. 교수님 답을 듣고 정한다), 미니맵을 정전부터 보이는 것이 알맞은지.

### 2026-12-13 (3) — HUD를 초 하나로, 소리 표시, 첫 독백 수정 (ADR 0027)
- 계기: 제작자: "저 UI 자체가 너무 올드하고 구리다. 창으로 만들어도 구리다." → Claude가 시안 두 장(A 불씨 선, B 초)을 12/5 캡처 위에 그려 보임 → 제작자가 B를 고르고 두 가지를 더 요청(소리로 이끄는 게임이라는 점을 UI에 살릴 것, 초반 "내 아이다"가 이상하니 고칠 것).
- 변경(Claude 작성, Unity 미확인): 왼쪽 위 목표 글과 불 막대를 없애고 왼쪽 아래 초로 남은 불을 보임, 목표 글은 바뀔 때만 위쪽 가운데에 4.5초, 일시 정지 화면에 목표 글, "남은 소리 n" 제거, 창 횟수는 초 아래 마름모 셋, "아이 부르기" 뒤 소리 표시, 첫 독백 세 문장.
- 첫 독백(Claude가 쓴 문장. 제작자가 읽고 고칠 것): "불을 따라왔다. 문턱의 높이도, 마루가 우는 자리도 발이 먼저 안다. …내 집이다." / "아이가 혼자 앉아 있다. 얼굴은 잘 떠오르지 않는다. 그래도 내 집에 불을 켜 둔 아이라면, 내 아이일 것이다." / "돌아왔다고 알려 주고 싶다. 산 사람은 나를 보지 못한다. 소리라면 닿을 것이다."
- 새 그림 파일 없음(초는 사각형·기존 불 아이콘·실행 중에 만든 빛). `gauge_frame.png`은 `draw_ui.py`로 다시 그렸으나 이제 누르고 있기 막대에만 쓰인다.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서는 실행하지 않았다. 첫 독백은 씬을 다시 만들어야 반영된다.
- 제작자 판단(작성 필요): 초 HUD를 고른 까닭(직접 쓴 문장으로), 첫 독백 문장의 채택·수정.

### 2026-12-13 (4) — 끝내기 수정, 결말 글, 글꼴 통일과 창 단순화 (ADR 0028)
- 계기: 제작자가 Unity에서 실행해 보고 캡처와 함께 세 가지를 지적: "게임 끝내기가 안 눌린다 / 엔딩 설명이 너무 성의 없다 / 그럼에도 UI가 별로다, 너무 어수선하다."
- 제작자가 Unity에서 확인한 것(캡처 기준): 12/13 변경분이 컴파일되어 실행됨, 일시 정지 화면 위쪽에 목표 도움말이 보임, 줄인 메뉴 네 줄.
- 변경(Claude 작성, Unity 미확인): 편집기에서 "게임 끝내기"가 Play를 멈추게 함(빌드에서는 원래 닫힘), 결말 3종의 글을 여러 줄로 늘리고 결말 화면 배치를 넓힘, 글꼴을 본문 글꼴 하나로 통일(픽셀 글꼴 끔), 창·미니맵 틀·선택 막대·구분선 그림을 `draw_ui.py`로 다시 그려 선과 빨강을 줄임, 일시 정지 화면을 더 어둡게·제목 작게·날짜 줄 숨김.
- 결말 글은 Claude가 쓴 문장이다. 제작자가 읽고 고칠 것(`HouseFlow`의 `sliceEnd*`, 전문은 story.md 5절).
- 확인: Unity 밖 `verify.sh` 통과. Unity에서는 실행하지 않았다.
- 제작자 판단(작성 필요): 결말 글 채택·수정, 픽셀 글꼴을 끈 모습의 채택.

### 2026-12-13 (5) — 위쪽 가운데에 글 하나만 (ADR 0029)
- 계기: 제작자가 시작 직후 캡처를 보냄: 방 이름·조작 안내·목표 글·도움말이 위쪽 가운데에 네 줄로 쌓임. "너무 어수선함. 이런 거 고치는 게 UIUX 아닌가."
- 원인: ADR 0027에서 목표 글을 위쪽 가운데로 옮기면서 방 이름·알림과 같은 곳에 놓았다. Claude가 겹침을 예상하고도 그대로 둔 것이 잘못이었다.
- 변경(Claude 작성, Unity 미확인): 방 이름을 왼쪽 위로, 알림과 목표 글은 같은 자리에서 번갈아(알림이 먼저), 진행 수만 바뀔 때는 도움말 줄 생략, 알림의 띠와 빨강 제거, 띠 그림의 위아래 선 제거(`draw_ui.py`), 첫 조작 안내 3.5초.
- 추가(15:43, 제작자: "키 관련 안내는 밑이나 오른쪽 하단에 둬"): 조작 안내를 오른쪽 아래의 키 모양 안내로 옮김(`ShowKeyHint`). Unity 미확인.
- 제작자가 Unity에서 확인한 것(캡처 기준): 글꼴 통일(ADR 0028)이 적용됨, 목표 글과 진행 수 "0/3", 첫 조작 안내가 뜸.
- 확인: Unity 밖 `verify.sh` 통과. Unity에서는 실행하지 않았다.

### 2026-12-13 (6) — 남은 불을 아래 가장자리 선으로, 목표 글 위치 올림
- 계기: 제작자가 Unity 캡처(목표 글)와 시안 A의 아래쪽 그림을 보내며: "이거 위치 조금만 더 올려줘. 그리고 이렇게 밑에 점점 사라지는 걸로 바꿔줘."
- 변경(Claude 작성, Unity 미확인): 남은 불 표시를 초에서 화면 아래 가장자리의 불씨 선으로(`fireLine`, 초는 끄면 돌아옴), 창 횟수 마름모를 선 왼쪽 위로, 목표 글·알림을 30만큼 위로. ADR 0027에 수정 절을 덧붙임.
- 제작자가 Unity에서 확인한 것(캡처 기준): 위쪽 가운데에 목표 글과 도움말 줄만 뜸(ADR 0029 적용).
- 확인: Unity 밖 `verify.sh` 통과. Unity에서는 실행하지 않았다.
- 제작자 판단(작성 필요): 초 대신 불씨 선을 고른 까닭.

### 2026-12-13 (7) — Unity·빌드에서 한 판씩 직접 실행해 확인하고 고침, Windows 빌드
- 계기: 제작자: "빌드하기 전까지 너가 다 테스트해. 로컬로 조종하고, 다 하고 빌드."
- 방법(Claude, 컴퓨터 조작): 제작자 PC의 Unity 편집기에서 씬을 다시 만들고 Play로 한 판씩 진행. 정전 구간은 편집기 전용 F7로 바로 들어간 판도 있다. 그 뒤 Windows 빌드를 만들어 편집기 밖에서 한 판을 처음부터 끝까지 진행.
- 확인한 것(Unity 편집기): 타이틀 → 서사 카드 → 오프닝 → 첫 독백(새 문장) → 첫날 알리기 3개(선풍기·벽시계·텔레비전, "!"와 "아이가 소리를 들었다" 알림, 진행 0/3→3/3) → 정전 그림 → 정전. 결말 3종을 모두 봄: 꺼진 불(불이 다 탐), 남은 자리(창 3번), 빼앗은 불(전화기 → 세탁기 → 차단기). R 다시 하기, 일시 정지의 "다시 하기", 오른쪽 아래 키 안내, 아래 가장자리 불씨 선과 1/4 경고, 창 횟수 마름모, 결말 화면 글 배치.
- 확인한 것(Windows 빌드, 편집기 밖): 실행 → 타이틀 → 첫날 → 정전 → 빼앗은 불까지 F 키 없이 한 판. 첫날 시작부터 전기가 돌아오기까지 약 2분(불이 40%쯤 남음). R 다시 하기 뒤 일시 정지 → "게임 끝내기" 두 번으로 프로그램이 닫힘. 화면 비율 16:10 모니터의 전체 화면에서 확인(16:9 모니터에서는 아직 보지 않음).
- 찾아서 고친 것:
  1. 정전 때 바닥 길 안내 점이 하나도 나오지 않음 → 주인공이 서 있는 칸이 "막힘"으로 표시돼 길 찾기가 출발하지 못함. `GridMap.PathTo`가 출발 칸을 묻지 않게 고침(테스트 추가).
  2. 주인공이 다용도실 입구처럼 한 칸짜리 길목에 서 있으면 세탁기를 울려도 아무 일도 없음(아이가 올 길이 막힘, 알림도 없음) → 주인공(망자)은 칸을 막지 않게 함(`HouseActor.BlocksCell`, 서사 규칙 R1과 맞음). 그래도 길이 막히면 "아이가 이쪽으로 올 길이 없다" 알림.
  3. 같은 원인으로 주인공이 문간에 서면 길 안내가 다른 물건으로 바뀜 → 2로 함께 해결.
  4. 두 번째로 뜨는 그림(창을 여는 장면)이 대사 창을 덮어 대사 창이 흐리게 보임 → 그림을 대사 창 바로 아래에 두는 순서 계산을 고침.
  5. 그림 위에 미니맵이 뜸, 첫 독백 동안 미니맵이 보임 → 그림이 떠 있는 동안과 독백 동안 숨김.
  6. 일시 정지 화면 위쪽에 목표 글이 두 겹으로 겹침 → 일시 정지 때 위쪽 목표 글을 바로 지움.
  7. 결말 기록 문장 "나는 한 번 모두, 아이를 돌려세웠다" → 한 번뿐일 때 "나는 그 한 번, 아이를 돌려세웠다".
  8. 아주 짧게 누른 방향키가 무시되는 경우 → 이번 프레임에 눌린 키도 읽음.
  9. 쓰지 않는 조정값 3개(경고 원인) 제거.
- Windows 빌드: 메뉴 `Majungbul ▸ Build Windows`(새 Editor 스크립트 `BuildWindows.cs`)로 `Build/Windows/Majungbul.exe`. 씬은 House 하나. 결과는 `Build/Windows/build-report.txt`(오류 0). `Build/`는 `.gitignore`에 들어 있어 커밋되지 않는다.
- 남은 것: 정전 때 목표 물건이 오른쪽 위 미니맵 아래에 가려지는 위치가 있다(M으로 끌 수 있음). Unity Test Runner는 실행하지 않았다(Unity 밖 `verify.sh` 44개 통과). 소리는 들어 보지 않았다(원격 조작으로는 소리를 들을 수 없음). 처음 보는 사람 플레이테스트는 아직 없다.

### 2026-12-13 (8) — 도움말에 지도 색, 첫날 연속 소리
- 계기(제작자): "미니맵 색의 의미를 도움말에 적어 두자." / "소리 내서 아이 부르는 거 하나 누르고 바로 다음 거 누르면 씹힌다."
- 원인(두 번째): 아이가 앞의 물건으로 걸어가는 중에 다른 물건을 울리면 아이가 방향을 바꿨고, 앞의 물건은 "쓴 물건"이 되었지만 알린 개수에는 들어가지 않았다.
- 변경(Claude 작성): 도움말 창 아래에 지도 색 8가지(나·아이·지금 갈 곳·차단기·문·창·가구·벽, `HouseUI.SetMinimapLegend`, 색은 미니맵 값 그대로). 첫날에는 걸어가는 동안 울린 다음 물건을 기억했다가 앞의 물건에 들른 뒤 이어서 간다("아이가 앞의 소리부터 들르고, 이쪽으로 온다" 알림). 정전 때는 예전처럼 바로 방향을 바꾼다(창으로 가는 아이를 돌려세우는 규칙).
- 확인: Unity에서 컴파일됨(오류 0). 플레이 확인은 제작자가 마우스를 쓰는 중이라 하지 못했다.

### 2026-12-14 — 은은한 공포: 더 어둡게, 갑툭튀 없이 분위기로 (ADR 0030)
- 계기 1(12/14 오전 피드백, 제작자가 전함): "UI는 괜찮다. 분위기가 덜 무섭다, 더 어둡게. 갑툭튀가 뜬금없다, 도트 갑툭튀가 나을 듯. 최대한 무서울 때 갑툭튀. 일상에서 갑툭튀는 별로. 긴장감, 음악도 더 긴장감 있게."
- 첫 안(Claude 작성, 버림): 놀람을 세 순간에만, 그림을 코드로 그린 도트 그림 3장으로. 제작자가 그림을 보고 받아들이지 않았다.
- 계기 2(제작자, 13:46): "그런 도트는… 갑툭튀보다 은은한 무서움을 주고 싶어. 분위기부터."
- 변경(Claude 작성): 밝기 값 낮춤. 화면 가득 뜨는 놀람은 모두 끔. 알리기 동안 창밖에 그것이 소리 없이 서 있다가 다가가면 사라짐(아이가 먼저 돌아봄), 전등이 가끔 한순간 흐려짐, 마중불이 줄수록 화면이 어두워짐. 정전에도 심장 소리(아이가 창에 가까울수록). 큰 순간 셋(창 두 번째, 창이 열림, 불이 꺼짐)에는 음악이 끊김. 등 뒤 발소리를 첫날에도, 더 작게. 곡 2개 합성(`tools/audio/synth_bgm_tension.py` → `bgm_unease`·`bgm_tension`).
- 추가(제작자, 15:59, 캡처 2장): "이거(창밖의 형체 그림) 해상도를 낮춰서 도트처럼 보이게. 노란색 선(바닥 길 안내 점)은 없애자." → 화면 가득 뜨는 그림 3장을 320픽셀·48색으로 줄여 다시 만듦(`tools/art/pixelate.py`, 원본은 `ArtSource/ui-original/`), `guideTrail` 끔.
- 추가(제작자, 16:01): "물건 두 개를 겹쳐 눌렀을 때 위에 뜨는 '아이가 나중에 온다' 글이 마음에 안 든다." → 그 알림 글만 뺌. 앞의 물건에 들른 뒤 다음 물건으로 가는 동작(12/13 (8))은 그대로다.
- 추가(제작자, 16:05): "음악도 좀 더 무서웠으면 해." → 두 곡을 다시 합성(오르골 가락·콧노래·끝없이 올라가는 음·거꾸로 돌린 소리·속삭임 같은 잡음). 수치로만 확인했고 들어 본 사람은 아직 없다.
- 추가(제작자, 17:09): "좀 더 어둡게. 갑툭튀가 아예 없는 것도 좀 그러니 이것(창밖 그림)만 도트 느낌으로 띄워 주는 정도로." → 밝기 값을 한 단계 더 낮춤. 창 두 번째 순간에 창밖 그림 놀람 하나만 켬(`windowScare`).

### 2026-12-14 (2) — 방과 복도의 경계 (ADR 0031)
- 계기(교수님 피드백, 제작자가 전함, 17:09): "방이랑 복도 경계가 너무 헷갈린다. 구분이 제대로 갔으면."
- 원인(Claude가 미리보기와 타일 밝기 값으로 확인): 가로 벽과 바닥의 밝기가 거의 같고, 세로 벽은 어둠과 같은 검정, 복도와 거실·부엌이 같은 마루, 문틈에는 다다미가 깔려 있었다. 붉고 어두운 조명에서는 색 차이가 사라진다.
- 변경(Claude 작성): 벽 앞면을 밝은 회벽으로, 벽 윗면에 윤곽선, 복도 전용 바닥, 문틈에 문지방, 벽 아래 그림자(`tools/art/draw_tiles.py`, 씬 빌더의 타일 고르는 부분). 지도·판정은 그대로.
- 확인: Unity 밖 미리보기 그림과 `verify.sh`. Unity 실행은 미확인.
- 확인: Unity 밖 `verify.sh` 통과. Unity 실행·소리는 미확인. 씬을 다시 만들어야 반영된다.

### 2026-12-19 — 아이와 주인공이 한 칸에 겹쳐 서던 문제
- 계기(제작자, 캡처 1장): 다용도실에서 아이와 주인공이 같은 칸에 겹쳐 서 있었다.
- 원인: 12/13에 주인공이 칸을 막지 않게 바꾼 뒤(좁은 문틈에서 아이 길이 막히던 문제의 수정), 아이가 물건 옆에 설 칸을 고를 때 주인공이 선 칸도 빈 칸으로 쳤다.
- 변경(Claude 작성): 아이가 설 칸을 고를 때 주인공이 선 칸을 피한다(`GridMap.TryNearestNeighbor`의 avoid, Core 테스트 1개 추가). 걷는 중에 주인공이 그 칸으로 들어오면 아이는 한 칸 앞에서 멈춘다(`HouseNpc.WalkTo`의 avoidPlayer). 자리로 돌아갈 때도 같다. 지나가는 길에 잠깐 겹치는 것은 그대로 둔다(한 칸짜리 문틈 때문).
- 확인: Unity 밖 `verify.sh` 통과(Core 테스트 45개). Unity 실행은 미확인.

### 2026-12-19 (2) — 트레일러, 편집기에서 한 판씩 다시 확인
- 계기: 기말 제출물이 "빌드 파일 + 트레일러 영상"으로 공지됨. 제작자: "이걸 확정으로 하고 트레일러를 뽑자. 레퍼런스부터 찾아보자." → "최대한 좋게 잘 만들어줘, 네가 알아서."
- 레퍼런스(Claude가 검색): 요마와리 첫 트레일러(독백 글 → 제목 → 게임 화면), 반교, Ib 리메이크, 더 코마 2, Derek Lieu의 "훅 → 장르 → 내용" 구조와 "느린 도입부·첫 화면 로고는 피한다"는 조언. 영상 자체는 Claude가 볼 수 없어 기사에 적힌 설명을 근거로 했다.
- 녹화(Claude 작성·실행): 에디터 전용 `HouseTrailerRecorder`(Play 중 F10, 매 프레임 JPG + 실제 시각 기록, 빌드에는 들어가지 않음). Claude가 Unity를 원격 조작해 다섯 번 녹화했다(약 28fps, 1280×720).
- 편집(Claude 작성·실행): `tools/trailer/build.py`(장면 16개, 자막, 1080p)와 `tools/trailer/audio.py`(게임에 든 음악·효과음 파일만 사용). 결과 `Trailer/마중불 트레일러.mp4`, 63초. 자막 문구는 게임 독백에서 가져오거나 Claude가 썼다. 반전(사진, 부모)은 넣지 않았다.
- 확인(12/19, Claude가 Unity 편집기에서): 결말 3종에 모두 도달(꺼진 불 1회, 남은 자리 2회, 빼앗은 불 1회). 창 두 번째 순간의 그림 놀람이 약 0.4초 뜨는 것을 녹화본에서 확인. 알리기 동안 창밖의 그것이 보였다 사라지는 것, 벽·복도·문지방 타일, 아이가 주인공과 같은 칸에 서지 않는 것(선풍기·차단기 앞)을 화면으로 확인.
- 관찰: 정전에서 그것이 25초 뒤부터 아이를 계속 불러, 원격 조작으로는 네 번 중 한 번만 이겼다(조작 한 번마다 몇 초씩 늦는 환경이라 사람의 난이도와는 다르다). 다른 사람의 플레이 확인은 아직 없다.
- 빌드(12/19 01:59, Claude가 메뉴 `Majungbul ▸ Build Windows` 실행): 결과 Succeeded, 오류·경고 0. `Build/Majungbul-Windows-1219.zip`(204개 파일, 약 47MB, 백업 폴더 제외). 빌드된 코드에 녹화 스크립트가 들어가지 않은 것을 확인.
- 빌드 실행 확인(12/19 02:2x, Claude 원격 조작, 일부만): 실행 → 타이틀 → 서사 카드 → 오프닝 → 첫날 알리기 3/3(선풍기·시계 연속 입력 포함) → 정전 직전 대사까지. 그 뒤는 창 포커스가 계속 바탕 화면으로 넘어가 진행하지 못했다. 빌드에서 정전·결말·종료는 미확인.
- 미확인: 소리(트레일러의 소리 크기는 수치로만 맞췄고 Claude는 들을 수 없다), 빌드에서의 정전 이후.

### 2026-12-19 (3) — 트레일러 2판: HUD 없는 녹화, 화면 속 화면 편집
- 계기(제작자, 1판을 보고): "게임이랑 아예 같은 요소(위쪽 알림·목표 글)를 빼고, 미니맵도 없는 화면에서 찍고, 화면 안에 또 다른 화면을(테두리도 다르게) 넣어 좀 더 트레일러답게."
- 녹화용 화면 정리(Claude 작성): 에디터 전용 F11. `HouseUI.SetCleanHud`가 목표·알림·방 이름·미니맵·불씨 선·창 횟수·키 안내·앞 칸 안내·대사 창·컷신 띠를 화면에서만 감추고(크기 0), `HouseBeacon.HideMarks`가 물건 위 마름모를 감춘다. 진행·입력·판정은 바뀌지 않는다. 소리 고리와 아이 머리 위 "!"는 규칙을 보여 주는 표시라 남겼다. 빌드에는 켜는 키가 없다(`HouseTrailerRecorder`가 에디터 전용).
- 녹화(12/19 02:48~02:59, Claude가 Unity 원격 조작): 한 번에 약 11분(18,290프레임, 평균 26.8fps). 타이틀 → 오프닝 → 알리기 3개(선풍기·벽시계·텔레비전) → 정전 → 결말 "남은 자리", 다시 하기 뒤 F7로 정전 두 번.
- 이번 녹화에서 본 것(편집기): 화면 정리 상태로 한 판이 끝까지 진행됨. 창 두 번째 순간의 그림 놀람(약 0.5초), 알리기 중 창밖의 그것. 정전 두 번은 모두 "남은 자리"로 끝났다(전화기 앞 한 칸을 잘못 서서 벨이 울리지 않았거나, 아이가 세탁기 소리를 듣지 못함). 이번에는 "빼앗은 불"에 도달하지 못했다.
- 편집(Claude 작성·실행): `tools/trailer/render2.py`(OpenCV로 프레임을 직접 합성, 장면 12개)와 `tools/trailer/audio2.py`. 구성: 주 화면(뼈색 꺾쇠 테두리) + 확대 창(불씨 빨강 테두리, 아이·창밖을 따라감) + 겹선 테두리 창, 창과 확대 창을 잇는 선, 화면 밖 검은 여백에 자막과 소리 글자("덜덜덜덜", "댕", "따르릉"), 빠른 장면 7컷, 정적 뒤 화면 가득 그림. 결과 `Trailer/마중불 트레일러 v2.mp4`, 64.5초, 약 66MB. 1판 파일은 그대로 둠.
- 소리: 게임에 든 음악·효과음 파일. 텔레비전 잡음만 파일이 없어(게임에서도 코드로 만든다) 편집 스크립트에서 잡음을 만들어 넣었다. 음량 -16.9 LUFS, 놀람 구간이 가장 큼(-10.4dB RMS), 그 앞 2.7초는 무음. 수치로만 맞췄고 Claude는 들을 수 없다.
- 미확인: 소리를 사람이 들어 보는 것, 영상을 처음부터 끝까지 재생해 보는 것(Claude는 정지 화면 약 90장으로 확인).

### 2026-12-19 (4) — 트레일러 3판: 끝 화면과 자막 손질
- 계기(제작자, 2판의 끝 화면을 캡처해 보내며): "너무 AI 티 나. 더 자연스럽게 고쳐."
- 바꾼 것(Claude): 끝 화면을 타이틀 그림 + 소개 문구 세 줄("소리로 아이를 이끄는 민속 공포", "한 판 3~5분 · 결말 세 가지 · Windows", 과목·제작자) 대신, 실제 게임 장면(오프닝에서 혼자 타는 마중불) 위에 로고와 "제작 황윤선"만 두었다. 자막은 쉼표·마침표·긴 줄표를 빼고 두 줄을 말하듯 고쳤다("소리라면, 닿을 것이다." → "하지만 소리는 들린다", "물건을 울려, 내가 돌아왔음을 알린다." → "소리를 내서 내가 돌아온 걸 알린다", "떠난 이들이" → "죽은 사람이"). 장면 순서·길이·소리는 2판과 같다.
- 결과 `Trailer/마중불 트레일러 v3.mp4`, 64.5초, 약 65MB. 확인은 정지 화면으로만 했다(재생·소리 미확인).

### 2026-12-19 (5) — 트레일러 4판: 카드와 편집을 다시 짬
- 계기(제작자, 3판의 "오봉" 카드를 캡처해 보내며): "오봉 말고 로고처럼 한자로, 저런 흔한 것보다 좀 무섭게. 지금 너무 단순하고 AI 짜깁기 편집 영상 수준."
- 바꾼 것(Claude 작성·실행, `tools/trailer/render3.py`·`audio3.py`):
  - 카드: "お盆"을 로고와 같은 글꼴(Shippori Mincho B1)·붉은 번짐·금선·작은 한글 "오 봉"으로 그림. 글자 뒤에 창밖의 그것 그림이 아주 옅게 깔리다가, 3프레임 동안 흰 천 얼굴이 화면을 채우고, 그 뒤에는 형체가 또렷이 남고 설명 글이 붉게 떤다.
  - 순서: 불 켜는 장면(화면 가득)으로 시작 → お盆 카드 → 선풍기 → 벽시계·텔레비전 → 창밖 → 정전 → 창으로 → 전화기 → 빠른 장면 → 정적·놀람 → 문구 → 제목. 60.6초.
  - 컷: 장면 사이 페이드를 없애고 바로 자름. 글자는 깜빡이며 켜지고 붉은 잔상이 깔림. 창은 가로 띠가 어긋나며 들어옴. 긴장 구간에 2프레임 끼움 화면 4번, 빠른 장면은 7컷 → 13컷으로 늘리고 뒤로 갈수록 짧게.
  - 화면 질감: 주사선, 색 번짐 1픽셀, 가장자리 어둠, 충격 순간의 가로 띠 어긋남, 심장 소리에 맞춘 어두워짐.
  - 소리: 풀벌레로 시작해 카드에서 끊김. 게임 소리를 가공한 낮은 쿵(차단기 소리를 4배 느리게), 빨려드는 소리(놀람 소리를 거꾸로), 끼움 화면용 짧은 놀람 소리를 컷에 맞춤. -16.9 LUFS, 놀람 구간이 가장 큼.
- 결과 `Trailer/마중불 트레일러 v4.mp4`, 약 80MB. 확인은 정지 화면(1초 간격 61장 + 장면별)과 음량 수치로만 했다. 재생과 소리는 사람이 확인해야 한다.

### 2026-12-19 (6) — 트레일러 5판: 자막 글꼴·문장, 테두리 색, 음악 높이
- 계기(제작자, 4판을 보고): "글씨체 바꾸고, 안의 글들이 짜치고 너무 AI 같다(설명하는 틀에 맞춘 문장, 넓은 뜻의 낱말, 지나치게 정돈된 구조를 빼고 고치고 지울 것)", "테두리 주황색 선 말고 빨간색 선으로", "노래도 한 톤 정도 더 어둡게".
- 자막(Claude가 다시 씀): 화면을 설명하는 평서문을 지우고, 주인공이 아이에게 혼자 건네는 짧은 말로 바꿨다. "아이가 마중불을 켰다 / 나는 그 불을 따라왔다" → "불 켜 놨네 / 저 불 보고 왔어", "산 사람은 나를 보지 못한다 / 하지만 소리는 들린다" → "나 안 보이지 / 이건 들리는구나", "소리를 내서 내가 돌아온 걸 알린다"(삭제) → "여기야 / 이번엔 여기 / 잘 따라오네", "창밖에 누가 서 있다" → "근데 밖에 누구야", "창밖의 그것도 아이를 부른다" → "저것도 널 부른다", "아이가 창으로 걸어간다" → "그쪽 아니야", "창에 세 번 닿으면 끝난다" → "세 번째엔 창을 연다", "어둠 속에서 소리로 아이를 이끈다" → "이쪽이야 / 소리 나는 데로 와", 끝 문구 → "저 불 꺼지면 / 나는 가야 돼". お盆 카드의 설명은 "죽은 사람이 집에 오는 날", 끼움 화면 뒤에는 "나만 온 게 아니다".
- 글꼴: 자막을 Gowun Batang에서 나눔손글씨 붓(Nanum Brush Script, NAVER, SIL OFL 1.1, 받은 곳 https://github.com/google/fonts/tree/main/ofl/nanumbrushscript)으로 바꿨다. 글꼴 파일은 프로젝트에 넣지 않았고 영상에 그린 글자로만 쓰였다. 로고와 お盆은 Shippori Mincho B1 그대로.
- 테두리·강조 색: 주황 기가 도는 불씨 빨강(200, 58, 44)에서 빨강(210, 16, 26)으로. 음악: 두 곡을 온음(반음 둘) 낮춤(느리게 돌려 낮춰 빠르기도 약 11% 느려짐) + 높은 소리를 조금 덜어 냄.
- 스크립트 `tools/trailer/render4.py`·`audio4.py`, 결과 `Trailer/마중불 트레일러 v5.mp4`(60.6초, 약 80MB). 확인은 정지 화면과 음량 수치(-17.0 LUFS, 놀람 구간이 가장 큼)로만 했다. 재생·소리는 사람이 확인해야 한다.

### 2026-12-19 (7) — 트레일러 6판: 공포물 문구 투의 자막, 닳은 명조
- 계기(제작자, 5판을 보고): "글씨체 너무 구리다(공포게임에 쓰는 글씨체로). 말투도 별로다. 일반적인 공포게임 레퍼런스를 찾아 그런 느낌으로."
- 레퍼런스(Claude가 검색): 일본 공포 게임의 광고 문구. 령 제로 누레가라스의 무녀 "죽음의 산, 유혼, 가미카쿠시. 모든 것은 물로 이어져 있다."(renote.net), 심야마와리 "당신을 데리러 밤이 온다"(renote.net, App Store 소개), 카마이타치의 밤 "당신 때문에 시체가 늘어난다"(inside-games.jp). 공통점으로 본 것: 한 줄짜리 단정문, 보는 사람에게 하는 경고·명령. 번역은 Claude가 했다.
- 자막(Claude가 다시 씀): 혼잣말 투를 버리고 단정문·명령문으로. "아이가 마중불을 켰다 / 그 불을 따라 내가 왔다", お盆 카드 "죽은 자가 돌아오는 밤" → 끼움 화면 뒤 "돌아온 것은 둘이다", "산 자는 죽은 자를 보지 못한다 / 닿는 것은 소리뿐이다", "소리로 아이를 불러라", "창밖에 무언가 서 있다", "그것도 아이를 부른다", "아이를 창으로 보내지 마라 / 세 번 닿으면 끝이다", "어둠 속에서 소리로 이끌어라", 끝 "마중불이 꺼지기 전에".
- 글꼴: 자막을 송명(Song Myung, YoonDesign Inc., SIL OFL 1.1, 받은 곳 https://github.com/google/fonts/tree/main/ofl/songmyung)으로 바꾸고, 글자가 군데군데 닳고 살짝 번지게 처리했다(일본 공포물의 낡은 명조 자막을 따름). 글꼴 파일은 프로젝트에 넣지 않았다. 5판의 나눔손글씨 붓은 쓰지 않는다.
- 스크립트 `tools/trailer/render5.py`(소리는 5판의 `audio4.py` 그대로), 결과 `Trailer/마중불 트레일러 v6.mp4`(60.6초, 약 80MB). 정지 화면으로만 확인했다.

### 2026-12-19 (8) — 트레일러 7판: 자막 글꼴 확정
- 계기(제작자, 글꼴 후보 비교 그림을 보고): "4번 괜찮네." 비교 그림의 네 번째 줄은 함렛(Hahmlet) + 닳은 효과다.
- 바꾼 것(Claude): 자막 글꼴만 송명에서 함렛(Hahmlet, Hypertype, SIL OFL 1.1, 받은 곳 https://github.com/google/fonts/tree/main/ofl/hahmlet)으로. 문장·컷·소리는 6판과 같다. 글꼴 파일은 프로젝트에 넣지 않았다.
- 스크립트 `tools/trailer/render6.py`(소리 `audio4.py`), 결과 `Trailer/마중불 트레일러 v7.mp4`(60.6초). 정지 화면으로만 확인했다.

### 2026-12-19 (9) — 트레일러 8판: 글 최소화, 화면 가득, 테두리는 한 장면만
- 계기(제작자, 7판을 보고): "댕·치지직 같은 것 빼고, 테두리는 필요할 때만. 글씨체는 3번으로. '아이를 창으로 보내지 마라' 같은 말은 오글거리니 글자는 최소화. 다른 공포 게임 트레일러가 글을 어떻게 입히는지 참고해 진짜 발매하는 공포 게임처럼."
- 참고한 것(Claude가 검색): 트레일러 편집자 Derek Lieu의 글과 인터뷰 — 할 말이 없으면 글 카드를 쓰지 말 것, 글을 넣을 때는 화면에 글만 둘 것(derek-lieu.com 블로그), 카드로 한마디 하고 바로 그 장면을 보여 줄 것·HUD와 게임 안 글은 숨길 것(gamedeveloper.com "Salvage your game trailer"), 느린 도입과 로고 먼저는 피할 것(gameworldobserver.com), 높낮이를 둘 것(PC Gamer).
- 바꾼 것(Claude 작성·실행, `tools/trailer/render7.py`·`audio5.py`):
  - 게임 화면 위 자막과 소리 글자를 전부 없앴다. 글은 검은 화면에 혼자 뜨는 카드 세 장("아이는 나를 보지 못한다", "소리는 닿는다", "마중불이 꺼지기 전에")과 お盆 카드("죽은 자가 돌아오는 밤"), 첫 장면의 작은 날짜뿐이다. 카드 뒤에는 바로 그 내용의 장면이 온다.
  - 꺾쇠·겹선 테두리 창을 없애고 게임 화면을 전부 화면 가득 보여 준다. 확대는 작은 창 대신 컷으로 한다(넓은 화면 → 창가로 바짝). 빨간 테두리 창은 창으로 걸어가는 아이와 창밖의 그것을 동시에 보여 주는 한 장면에만 남겼다.
  - 주사선과 색 번짐을 빼서 도트가 또렷하게 보이게 했다. 어긋나는 효과는 끼움 화면과 놀람 순간에만 남겼다.
  - 자막 글꼴은 송명 + 닳은 효과(후보 비교의 3번). 56.8초.
- 결과 `Trailer/마중불 트레일러 v8.mp4`(약 52MB, -16.7 LUFS). 정지 화면(1초 간격 57장 + 장면별)으로만 확인했다. 재생·소리는 사람이 확인해야 한다.

### 2026-12-19 (10) — 제출 묶음
- 제작자가 8판을 확정("지금 좋은 것 같아. 제출 준비하자"). Claude가 `제출/` 폴더에 두 파일을 모았다: `20251967_황윤선_마중불_빌드.zip`(12/19 02:01 빌드 압축본에 `읽어 주세요.txt`만 추가, 압축 검사 통과), `20251967_황윤선_마중불_트레일러.mp4`(8판과 같은 파일).
- 이 빌드는 녹화용 F11 코드가 들어가기 전에 만든 것이다. 그 뒤 바뀐 코드는 녹화용 화면 정리뿐이라 게임 진행은 같다.
- 제출 전 사람이 할 확인(미완): 빌드로 한 판을 끝까지(정전·결말·끝내기), 게임과 트레일러의 소리.

### 2026-12-19 (11) — 트레일러 9~15판: 트레일러 전용 일러스트, 문구 손질, 제출 묶음 교체
- 9판: 인물 카드 세 장(게임 도트 그림을 크게)을 넣음 → 제작자 "화질이 너무 안 좋다" → 10판부터 트레일러 전용 일러스트로 바꿈.
- 일러스트는 트레일러에만 쓰고 게임에는 들어가지 않는다. Comfy Cloud의 Nano Banana Pro(`vertexai/nano-banana-pro`)로 8장 생성: 인물 3장(아이·나·그것, 896×1200, 다시 뽑지 않음, 106크레딧), 스토리 컷 5장(2752×1536, 179크레딧. "창밖의 그것" 컷은 구도가 어색해 한 번 다시 뽑았고 4장을 씀). 프롬프트는 Claude가 썼고, 제작자는 그림체(2D 애니풍)와 크레딧 한도(250, 500)를 정했다. 참고 그림으로는 이 작업에서 먼저 만든 인물 일러스트만 넣었다.
- 작업 환경에서 Comfy 서버의 원본 파일을 내려받을 수 없어, 브라우저에 띄운 화면을 조각으로 캡처해 이어 붙인 그림을 썼다(인물 1211×1622 무손실, 스토리 컷 2100×1181은 JPEG 조각). 원본은 Comfy 라이브러리에 있다. PC의 `Trailer/일러스트/`에 있는 것은 이어 붙인 그림이다.
- 11판: 제작자가 가져온 ChatGPT 평가(게임플레이 전달력 7.0, UI 7.5)를 보고 고침. 스토리 컷 4장, 문구 「그것이 아이를 부른다」「아이가 창에 닿기 전에」 추가. 창 끌림 장면에 게임이 띄우는 붉은 사각 테두리는 안쪽만 잘라 빼고 가장자리에서 번지는 붉은 빛으로 대신함(Claude가 처음에는 이 테두리를 트레일러 편집 탓이라고 잘못 말했고, 녹화 원본을 본 뒤 바로잡음). 게임 화면의 순백색(느낌표 말풍선·소리 고리)은 상아색으로 낮춤. 게임과 빌드는 바꾸지 않았다.
- 12판: 인물 카드 1.3·1.6·1.4초 → 2.2·2.8·2.2초, 설명 글 크기 42 → 50, 「소리는 닿는다」 카드에 「들리는 곳까지만」 추가(1.4 → 2.2초), 놀람 앞의 정적 2.45 → 1.35초.
- 13·14판: 제작자 지시로 문장 끝에 마침표, 「~전에」 두 줄은 쉼표.
- 15판(제출본, 70.7초): お盆 카드 자리에 "마중불을 피우는 아이" 컷과 작은 제목, 「오봉, 죽은 자가 돌아오는 밤」. お盆 카드에 있던 얼굴 번쩍임은 빠졌다.
- 제출 묶음: 과제 안내가 "빌드와 트레일러를 zip 하나로"여서 `제출/20251967_황윤선_마중불.zip`을 만들었고(처음에는 8판), 12/20에 트레일러를 15판으로 바꿨다(114.6MB, 압축 검사 통과, 빌드 파일 205개의 CRC는 바꾸기 전과 같음). `제출/20251967_황윤선_마중불_트레일러.mp4`도 15판이다.
- 확인: Claude는 판마다 바뀐 장면의 정지 화면과 길이·음량 수치만 봤다. 영상 재생과 소리는 제작자가 확인(8판 때 "소리 다 괜찮다"). 9판 뒤에 더한 소리(스토리 컷 구간)를 제작자가 들었는지: 작성 필요.
- 편집 스크립트: `tools/trailer/render8~14.py`, `audio6~9.py`.

### 2026-12-23 — 저장소에 README와 트레일러
- 제작자 요청("깃허브에 트레일러도 올려줘, 리드미에 올릴 수 없나"). Claude가 `README.md`를 새로 썼다(게임 소개, 트레일러, 조작, 규칙, 실행 방법, 문서 안내, AI 활용 고지). 조작과 규칙은 제출본의 `읽어 주세요.txt`와 같은 내용이다.
- 트레일러 15판을 저장소용으로 다시 인코딩해 `docs/media/majungbul-trailer.mp4`(1080p, 19.6MB)로 넣었다. README 맨 위에는 소리 없는 12초 미리보기 `docs/media/trailer-preview.gif`(가로 480, 5MB)가 보이고, 누르면 전체 영상 파일로 간다. 원본 15판(68MB)은 `Trailer/`에 있고 저장소에는 올리지 않는다.
- GitHub은 저장소 안의 영상 파일을 README에서 재생기로 보여 주지 않는다. 재생기로 보이게 하려면 GitHub 웹 편집기에 영상을 끌어다 놓아야 하고 무료 요금제는 10MB까지라, 그 용도의 720p 판(8.5MB)을 `Trailer/마중불_트레일러_README용_10MB이하.mp4`로 만들어 두었다. 끌어다 놓는 일은 제작자가 한다(미완).
- 확인: 다시 인코딩한 영상의 길이(70.7초)와 미리보기 GIF의 장면 7장을 봤다. GitHub 화면에서 README가 실제로 어떻게 보이는지는 푸시 뒤 확인해야 한다.

## 3. AI 활용

| 도구 | 사용 범위 | 직접 수정·검증한 내용 |
|---|---|---|
| ChatGPT | 중간 GDD(v1) 작성 단계. 구체 범위: 작성 필요 | 작성 필요 |
| Claude (Claude Code 세션) | 제작자의 방향 지시에 따라: 설계 논의(ADR 0001~0007, story.md), C# 코드 전체(`Assets/Scripts/`, `Assets/Tests/`), 씬 빌더(`Assets/Editor/`), 코드로 만든 임시 소리(`HouseAudio.cs`), 문서(`docs/`, `CLAUDE.md`). 사용한 스킬: 작성 필요 | 방향과 설계 결정, 빌드마다 Unity Editor에서 직접 플레이하고 피드백(2절). 코드를 직접 수정한 부분: 작성 필요 |
| Claude (Claude 앱 세션, 2026-11-23) | Comfy Cloud MCP 연결 상태 읽기(생성 없음), 제작자가 찍은 캡처 2장 잘라 맞추기, 소리 기획·아트 방향 메모 초안, 그림·소리 대체 코드와 연출 비교 코드, `tools/art/art.py`, 이 기록의 11/23 항목 | Play 화면 캡처와 씬 다시 만들기는 제작자가 직접 함. 소리 기획의 결정 4개는 제작자가 정함. 코드는 Unity에서 아직 확인 전. 직접 수정한 부분: 작성 필요 |
| Comfy Cloud (Nano Banana 2 Lite) | 2026-11-23 시안 이미지 3장, 11-24 기준 애셋 후보 3장 생성(2절 AI 제작 로그). 구독은 11/23 시작, 한 달만 사용 | 결과는 제작자가 화면으로 보고 판단. 프롬프트는 AI가 쓰고 제작자가 승인·수정 지시 |
| Comfy Cloud (ElevenLabs 효과음 모델) | 2026-11-30 소리 10개 생성(2절 생성 28~37). 프롬프트는 AI가 썼고, 제작자는 "10개 전부 생성"을 승인함 | 받은 소리의 자르기·음량 맞추기·되풀이 이음매 처리는 AI가 코드로 함. 제작자가 들어 보고 판단한 것: 작성 필요 |
| Claude (Claude 앱 세션, 2026-11-30) | 규칙 고도화(ADR 0011), 오프닝 컷신(0012), 타이틀·이어 하기(0013), 저장 키·소리 연결·화면 연출(0014), 집 안 음악 합성 코드(`tools/audio/synth_bgm_game.py`), 이 기록의 11/30 항목 | 제작자가 Unity에서 직접 확인한 것: 작성 필요 |
| Comfy Cloud (Nano Banana Pro) | 2026-12-19 트레일러 전용 일러스트 8장 생성(인물 3장, 스토리 컷 5장 중 4장 사용), 285크레딧. 게임에는 쓰지 않음 | 프롬프트는 AI가 씀. 제작자가 그림체와 크레딧 한도를 정하고 결과를 보고 채택. 그림을 트레일러에 넣는 편집은 AI가 코드로 함 |

- 제작자 확인 사항: 작성 필요 (예: AI가 만든 문장·수치 중 직접 고친 것, 받아들이지 않은 제안)

## 4. 검증 상태
상태: 예정 / 확인 완료 / 수정 필요.

| 대상 | 상태 | 근거·비고 |
|---|---|---|
| EditMode 테스트 16개(`Assets/Tests/EditMode/CoreTests.cs`) | 예정 (Unity Test Runner) | Unity 밖에서 Mono 컴파일러와 간이 NUnit 대체 코드로 컴파일·실행해 통과. Unity Test Runner에서는 아직 확인하지 않음 |
| House 스크립트 컴파일 | 예정 (Unity, 미니맵 변경분) | Unity 밖에서 손으로 쓴 API 대체 코드에 대해 타입 검사만 함. 미니맵 커밋(11/11)의 `HouseFlow.cs`·`HouseUI.cs` 변경분은 Unity에서 컴파일된 적이 없음 |
| 미니맵 | 예정 | Unity에서 한 번도 실행되지 않음(11/11 커밋으로 처음 전달) |
| 첫날~결말 한 판 진행(제작자) | 작성 필요 | 제작자가 Editor에서 플레이함(2절). 어느 결말까지 확인했는지: 작성 필요 |
| 11/23 변경분 컴파일(`HouseFx`, `HouseSoundBank`, `HouseFlow`, `HouseActor`, `HouseSceneBuilder`) | 확인 완료 (2026-11-24, Unity에서 컴파일·씬 재생성·Play 시작, Console 오류 0) — 이하 원래 비고: | Unity 밖 `verify.sh` 6항목 통과(Core 테스트 18개 포함). 스텁에 대한 타입 검사일 뿐이며 Unity에서는 컴파일·실행한 적이 없음 |
| 그림·소리 파일이 없을 때 이전과 같은가 | 예정 (Unity) | 씬을 다시 만든 뒤 한 판 확인 필요 |
| 연출 A안·B안(`noiseFeedback`) | 예정 (Unity) | 2절 11/23 제작 판단 기록 (2)의 확인 항목 |
| 블록아웃 캡처 2장 | 확인 완료 (파일) | 1280×720, 격자선 간격 64px. UI 포함 |
| 처음 보는 사람 플레이테스트 | 예정 | 아직 없음. 13주차 3인 테스트 예정 |
| 12/13 한 판 진행과 결말 3종(Unity 편집기) | 확인 완료 (2026-12-13, Claude가 컴퓨터 조작으로 실행) | 2절 12/13 (7). 꺼진 불·남은 자리·빼앗은 불, R 다시 하기, 일시 정지 다시 하기 |
| Windows 빌드 편집기 밖 실행 | 확인 완료 (2026-12-13, 16:10 전체 화면) | 실행 → 빼앗은 불까지 한 판 약 3분, "게임 끝내기"로 종료. 16:9 화면, 다른 PC에서는 아직 |
| 소리 | 예정 | 원격 조작으로는 들을 수 없어 아무도 들어 보지 않음 |
| 한 판 소요 시간(목표 약 20분) | 예정 | 측정 기록 없음 |
| 11/24 (3) 변경분(지도 재배치, `=` 막힌 칸·`Decor`, 깊이 순서, 걷기 그림 비율, 좌우 벽 창문) | 예정 (Unity) | Unity 밖 `verify.sh` 6항목 통과. Unity에서는 컴파일·실행한 적이 없음 |
| 11/30 규칙 고도화(ADR 0011): Core 테스트 28개, 지도 검사 | 확인 완료 (Unity 밖, `verify.sh`) | Unity Test Runner 통과는 아직 아님 |
| 11/30 규칙 고도화 1차분(한 밤에 한 번, 노크 7번, 불 막대, 누르고 있기, 밤 다시 하기) | 일부 확인 (2026-11-30, Unity) | 컴파일 오류 0. Play에서 본 것: 첫날 3개 알리기와 쓴 물건 표시, 둘째 날 노크 시작(1/7), R로 둘째 날 다시 시작, F4로 사흘째 시작, 불 막대·목표 글, 붙잡혀 문밖으로 내쳐짐. Console 오류 0. 보지 못한 것: 사진 누르고 있기로 반전까지 가기, 결말 화면의 기록, 심장 소리가 들리는지, 노크 7번을 끝까지 |
| 11/30 확인 중 찾은 문제 | 수정 (Unity에서 재확인) | 다시 Play 하면 앞선 Play의 밤 번호가 남아 둘째 날부터 시작함 → `HouseSession.ResetOnPlay`로 Play 시작 때 비움. 수정 뒤 서사 카드부터 시작하는 것을 확인 |
| 11/30 2차분(정전 줄다리기, 타이틀, 일시 정지, F6) | 예정 (Unity) | Unity 밖 `verify.sh`만 통과. Unity에서 컴파일한 적 없음 |
| 11/30 오프닝 컷신(ADR 0012) | 예정 (Unity) | Unity 밖 `verify.sh`만 통과. 씬을 다시 만들어야 그림·카드가 반영된다 |
| 11/30 타이틀 메뉴·이어 하기(ADR 0013) | 예정 (Unity) | Unity 밖 `verify.sh`만 통과. 씬을 다시 만들어야 배경 그림이 연결된다 |
| 11/30 저장 키·첫날 밤 이어 하기(ADR 0014) | 예정 (Unity) | Unity 밖 `verify.sh`만 통과 |
| 11/30 화면 연출(후처리, 흔들림·확대, 불빛 흔들림, 글자 찍힘) | 예정 (Unity) | Unity 밖 타입 검사만 통과. 후처리가 실제로 켜지는지, 도트 그림이 뿌옇지 않은지 본 적 없음. 씬을 다시 만들어야 `HousePost`·`HouseFlicker`가 붙는다 |
| 11/30 소리 파일 11개 | 예정 (Unity·귀) | 길이·최대 진폭·주파수 대역·되풀이 이음매를 수치로만 확인. 들어 본 사람 없음. 씬을 다시 만들어야 소리 목록에 들어간다 |
| 11/30 방 조명·인물 가독성·목표 창(ADR 0015) | 예정 (Unity) | Unity 밖 `verify.sh`만 통과(Core 테스트 30개). `Light2D.SetShapePath`는 Unity에서 컴파일해 본 적 없는 API다. 씬을 다시 만들어야 반영된다 |
| 12/1 UI 한 벌(ADR 0017) | 예정 (Unity) | Unity 밖 타입 검사만 통과. 9조각 테두리, 글 넘침, 일시 정지 메뉴 동작은 Unity에서 본 적 없음. 씬을 다시 만들어야 그림이 연결된다 |
| 12/1 소리 교체(ADR 0018) | 예정 (Unity·귀) | 소리는 수치 확인만. 12/2에 프로젝트에 넣음 |
| 12/2 금선 UI·글꼴(ADR 0019): 첫날 HUD, 일시 정지 메뉴 | 일부 확인 (2026-12-03, 제작자의 Unity 캡처 2장) | 컴파일되어 표시됨. 목표 창·방 이름 띠·미니맵·앞 칸 안내·일시 정지 메뉴가 넘치지 않음. 대사 창·타이틀·도움말·결말 화면은 캡처가 없어 미확인 |
| 12/4 로고·도움말·한 줄 목표(ADR 0021), 12/3 밝기·"아이 부르기" 안내 | 일부 확인 (2026-12-04, Unity Play) | 컴파일 오류 0, 씬 재생성, 타이틀·도움말·첫날 HUD·앞 칸 안내를 화면으로 봄. 도움말 창 비침은 수정(재확인 필요) |
| 12/4 (4)(5) 3~5분 한 판(ADR 0023): 알리기 뒤 정전, 결말 3종, 불 막대, 다시 하기, 소요 시간 | 예정 (Unity) | 03:34 묶음까지는 Unity가 컴파일함(어셈블리 파일 시각으로 확인). 실행 화면과 15시 묶음은 미확인. Unity 밖 `verify.sh` 통과(Core 테스트 39개) |
| 12/4 (2) 붉은 촛불 분위기(ADR 0022) | 예정 (Unity) | Unity 밖 타입 검사만. 밝기·색은 본 적 없음 |
| 12/4 놀람·컷인 그림(ADR 0021) | 예정 (Unity) | 그림은 연결됨(씬 빌더 로그). 실제로 뜨는 장면은 보지 못함 |
| 12/3 정전 길 안내, 누른 결과 알림(ADR 0020) | 예정 (Unity) | Unity 밖 `verify.sh`만 통과(Core 테스트 36개). 밝기는 눈으로 맞춘 값이 아님. 씬을 다시 만들어야 `GuideBeacon`과 조명 값이 반영된다 |
| 12/2 결말 그림·타이틀·대사 창(ADR 0019의 나머지) | 예정 (Unity) | Unity 밖 타입 검사와 합성한 예상 화면만. 씬을 다시 만들어야 그림·글꼴이 연결된다 |
| Windows 빌드 | 12/19 빌드 성공, 실행은 첫날 끝까지만 확인 | 정전·결말·종료는 12/13 빌드에서만 확인됨. 12/19 빌드에서는 미확인 |
| 12/14 방·복도 경계 타일(ADR 0031) | 확인 완료 (화면, 12/19) | Claude가 Unity 편집기에서 플레이하며 벽·복도·문지방이 구분되는 것을 봄. 다른 사람의 확인은 없음 |
| 12/14 어둡기·창밖의 그것·전등 흐려짐·불에 따른 어둠·정전 긴장·곡 2개·창 그림 놀람 하나(ADR 0030) | 화면 확인 완료 (12/19) / 소리 예정 | Claude가 Unity 편집기에서 결말 3종까지 플레이. 창밖의 그것·창 그림 놀람·붉은 가장자리는 녹화본에서 확인. 전등 흐려짐은 따로 확인하지 못함. 소리는 아무도 듣지 않음 |
| 12/19 아이·주인공 겹침 수정 | 확인 완료 (화면, 12/19) | 선풍기·차단기 앞에서 아이가 옆 칸에 서는 것을 봄. Core 테스트 1개 |
| 12/19 트레일러 | 화면 확인 완료 / 소리 예정 | 완성본 정지 화면 16장과 길이(63초)·음량 수치 확인. 소리는 듣지 못함 |
| 12/19 트레일러 2판 | 화면 확인 완료 / 소리 예정 | 1초 간격 정지 화면 65장과 장면별 확인 화면, 길이(64.5초)·음량 수치 확인. 재생과 소리는 사람이 확인해야 함 |
| 12/19~20 트레일러 9~15판 | 화면 확인 완료 / 소리 예정 | 판마다 바뀐 장면의 정지 화면, 15판 길이(70.7초)·음량 수치(-17.3 LUFS) 확인. 재생과 소리는 사람이 확인해야 함 |

## 5. 플레이테스트 기록
13주차 3인 테스트부터 기록한다. 항목: 날짜, 테스터(이름 대신 A·B·C), 소요 시간, 막힌 위치, 반전을 이해했는지, 도달한 결말, 둘째 날에 연 횟수, 문밖으로 내쳐진 횟수, 기타 발언.

| 날짜 | 테스터 | 소요 시간 | 막힌 위치 | 반전 이해 | 결말 | 비고 |
|---|---|---|---|---|---|---|
| 작성 필요 | | | | | | |

## 6. 출처
- 에셋: 외부에서 가져온 것은 글꼴 2개뿐이다(`docs/research/assets.md`). 그림은 Comfy Cloud 생성(2절 AI 제작 로그), 소리는 Comfy Cloud의 ElevenLabs 생성 9개 + 코드 합성(`tools/audio/synth_bgm_game.py`, `HouseAudio.cs`)이다. 외부 에셋을 쓰면 `docs/research/assets.md`에 제작자·원문 URL·이용 조건을 먼저 기록한다.
- 풍습 자료: 중간 GDD 참고문헌을 따른다(번호 오류는 `docs/improvement-candidates.md` D5).

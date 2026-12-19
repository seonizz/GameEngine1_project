using System.Collections;
using System.Collections.Generic;
using Majungbul.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Majungbul.House
{
    public enum HousePhase { Prologue, Day1, Day2, Day15, Blackout, Day3, Outside, After, Cutscene, Ending }

    /// <summary>
    /// 마중불 진행(ADR 0006).
    /// 오프닝 → 첫날 "알리기"(소리로 아이 부르기 3번 → "…오셨어요?") → 둘째 날 "지키기"(노크 3번, 다른 곳 소리로 아이 주의 돌리기)
    /// → 15일 "차려진 자리"(달라진 것 5개 조사 → 정전, 소리를 이어 내 아이를 차단기까지 이끌기. ADR 0009)
    /// → 사흘째 "쫓김"(송별불, 들어온 그것에게 쫓김. 붙잡히면 문밖으로 내쳐짐) → 불단 사진을 세우면 반전
    /// → 반전 후 송별불이 사그라드는 동안 행동으로 결말이 갈림(EndingRule).
    /// 규칙 판정은 Core(GridMap·Gaze·EndingRule)에 있고, 이 클래스는 순서와 연출을 맡는다.
    /// </summary>
    public class HouseFlow : MonoBehaviour
    {
        [Header("지도")]
        [SerializeField, TextArea(6, 40)] string mapText;
        [SerializeField] string blockingChars = "";

        [Header("참조")]
        [SerializeField] HousePlayer player;
        [SerializeField] HouseChild child;
        [SerializeField] HouseNpc watcher;
        [SerializeField] HouseUI ui;
        [SerializeField] HouseCamera cam;
        [SerializeField] HouseProp[] props;
        [SerializeField] AudioSource sfx;
        [SerializeField] AudioSource ambience;
        [SerializeField] AudioSource music;              // 배경 음악. 곡 파일이 없으면 아무 소리도 나지 않는다
        [SerializeField] HouseSoundBank sounds;          // 파일로 넣은 소리. 없는 id는 코드로 만든 소리(HouseAudio)를 쓴다
        [SerializeField] HouseFx fx;
        [SerializeField] HouseRoomLights roomLights;     // 방 조명(없어도 진행에는 지장이 없다)
        [SerializeField] HousePost post;                 // 화면 후처리(없어도 진행에는 지장이 없다)
        [SerializeField] HouseBeacon beacon;             // 정전 길 안내 표시(없어도 진행에는 지장이 없다. ADR 0020)
        [SerializeField] Color watcherFace = new Color(0.82f, 0.74f, 0.66f);
        [SerializeField] Color watcherAccent = new Color(0.55f, 0.12f, 0.12f);

        [Header("시작 전 서사 (카드 한 칸 = 한 화면, 줄바꿈으로 줄 구분)")]
        [SerializeField, TextArea(3, 8)] string[] introCards =
        {
            "오봉(お盆).\n해마다 8월 13일부터 16일까지,\n세상을 떠난 이들이 집으로 돌아온다고 믿는 일본의 명절."
        };
        [SerializeField] float introLineFade = 0.8f;     // 서사 한 줄이 나타나는 시간(초)
        [SerializeField] float introLineGap = 0.5f;      // 줄 사이 쉬는 시간(초)

        [Header("타이틀 도움말 (ADR 0013)")]
        [SerializeField, TextArea(4, 8)] string helpRules =       // 도움말 창 오른쪽의 규칙(한 줄에 하나, 최대 6줄)
            "산 사람은 나를 보지 못한다. 소리가 난 곳으로 올 뿐이다.\n'아이 부르기'가 뜨는 물건만 아이에게 들린다.\n아이가 들으면 머리 위에 ! 가 뜨고, 그 물건으로 걸어온다.\n같은 물건은 하룻밤에 한 번만 통한다.\n문은 내 손으로 열지 못한다. 아이가 열어 주어야 한다.";

        [Header("오프닝 컷신 (ADR 0012)")]
        [SerializeField] float openingShotUp = 0.5f;         // 화면 중심을 불에서 위로 얼마나 올릴지(칸). 문·불·대문이 한 화면에 들어오게 한다
        [SerializeField] float openingPanSmooth = 2.5f;
        [SerializeField] Color openingShadeTint = new Color(0.12f, 0.12f, 0.15f);   // 불가에 서는 또 하나의 형체의 색
        [SerializeField] float openingShadeAlpha = 0.85f;

        [Header("조정값")]
        [SerializeField] int hearingRange = 14;          // 아이가 소리를 듣는 거리(벽을 돌아가는 걸음 수)
        [SerializeField] float childStepsPerSecond = 2f;
        [SerializeField] int noticeNeeded = 3;           // 첫날: 아이가 알아챈 물건 수
        [SerializeField] float knockFirstDelay = 4f;
        [SerializeField] float knockGap = 7f;            // 둘째 날: 노크 사이 간격(첫 간격)
        [SerializeField] float knockGapShrink = 0.8f;    // 노크 하나가 끝날 때마다 간격이 줄어드는 양(초)
        [SerializeField] float knockGapMin = 4f;         // 간격의 최소값(초)
        [SerializeField] float chaseBonusPerOpen = 0.25f;  // 둘째 날 아이가 연 횟수마다 사흘째 그것이 빨라짐
        [SerializeField] float chaseStepsPerSecond = 2.6f; // 주인공 걷기는 초당 4칸, 달리기는 6.8칸
        [SerializeField] float chaseMaxStepsPerSecond = 4f;   // 아무리 많이 열렸어도 이보다 빨라지지 않는다(달리면 벗어날 수 있어야 한다)
        [SerializeField] float stunAfterReturn = 2.5f;   // 문안으로 돌아온 직후 그것이 멈추는 시간
        [SerializeField] float fireSeconds = 240f;       // 사흘째 밤 전체: 송별불이 켜진 뒤 꺼지기까지(쫓기는 동안에도 준다)
        [SerializeField] float fireAfterTwistMin = 100f; // 반전 순간 남은 시간이 이보다 적으면 이만큼으로 올린다
        [SerializeField] float photoHoldSeconds = 1.5f;    // 불단 사진을 세우려면 E를 이만큼 누르고 있어야 한다

        [Header("고도화 v4 (ADR 0011)")]
        [SerializeField] bool noiseOncePerNight = true;  // 소리 물건은 한 밤에 한 번만 아이를 부른다
        [SerializeField] int day15Needed = 3;            // 15일: 달라진 것 가운데 이만큼 찾으면 정전
        [SerializeField] int dangerNear = 3;             // 그것이 이 걸음 수 안이면 위험 표시가 최대
        [SerializeField] int dangerFar = 13;             // 이 걸음 수 밖이면 위험 표시 없음
        [SerializeField] float beatSlow = 1.1f;          // 심장 소리 간격(초): 멀 때
        [SerializeField] float beatFast = 0.36f;         // 가까울 때
        [SerializeField] float dangerDimMax = 0.38f;     // 화면 가장자리 어둡기의 최대(0~1)
        [SerializeField] float heartbeatVolume = 0.8f;
        [SerializeField] float pullFirstDelay = 18f;      // 정전: 창밖의 그것이 아이를 처음 부르기까지(초)
        [SerializeField] float pullGap = 20f;            // 그다음 부름까지의 간격(초)
        [SerializeField] float pullGapShrink = 1f;     // 부를 때마다 줄어드는 양
        [SerializeField] float pullGapMin = 12f;
        [SerializeField] int pullMinSteps = 10;           // 그것은 아이에게서 이 걸음 수 이상 떨어진 창에서 부른다(막을 시간을 준다)
        [SerializeField] bool editorNightKeys = true;    // Unity Editor에서만: F2·F3·F4로 8월 14·15·16일 밤으로 바로 가고, F6으로 그것을 30초 멈춘다. F7은 15일 밤에 바로 정전, F9는 화면을 .scratch/captures에 저장(확인·녹화용. 빌드에서는 동작하지 않는다)
        [SerializeField] float cupNudge = 0.22f;

        [Header("주인공 독백 (ADR 0010, 상자 한 칸 = 메시지 창 한 번)")]
        // 12/13: "내 아이다"가 근거 없이 단정으로 들린다는 제작자 지적. 집은 몸이 기억하고, 아이는 그 집에 있으니 내 아이일 것이라고 "짐작"하게 고쳤다(반전의 복선)
        [SerializeField] string[] monoDay13Start =
        {
            "불을 따라왔다. 문턱의 높이도, 마루가 우는 자리도 발이 먼저 안다. …내 집이다.",
            "아이가 혼자 앉아 있다. 얼굴은 잘 떠오르지 않는다. 그래도 내 집에 불을 켜 둔 아이라면, 내 아이일 것이다.",
            "돌아왔다고 알려 주고 싶다. 산 사람은 나를 보지 못한다. 소리라면 닿을 것이다."
        };
        [SerializeField] string[] monoDay13End = { "알아봐 주었다." };
        [SerializeField] string[] monoDay14Start = { "밤이 되자, 무언가 문을 두드리기 시작했다.", "아이를 문에 보내면 안 된다." };
        [SerializeField] string[] monoDay15Start = { "내일 밤이면 돌아가야 한다.", "아이가 무언가를 차려 두었다." };
        [SerializeField] string[] monoBlackout = { "불이 나갔다.", "아이가 어둠 속에서 떨고 있다. 창밖에 그것이 서 있다.", "차단기는 다용도실에 있다. 아이에게 들리는 물건을 차례로 울려, 거기까지 데려가자." };
        [SerializeField] string[] monoDay16Fire = { "송별불이다. 저 불이 꺼지기 전에 건너가야 한다.", "그 전에, 불단에 인사를." };
        [SerializeField] string[] monoDay16Enter = { "그것이 들어왔다." };
        [SerializeField] string[] monoTwist = { "문을 두드린 건, 이 사람이었다.", "불은 하나. 건널 수 있는 건 한 사람뿐이다." };

        [Header("화면 연출 (ADR 0014). 규칙은 바꾸지 않는다")]
        [SerializeField] float shakeKnock = 0.06f;           // 두드릴 때 화면이 흔들리는 폭(칸)
        [SerializeField] float shakeOpen = 0.12f;            // 아이가 문·창을 열어 버렸을 때
        [SerializeField] float shakeKick = 0.22f;            // 붙잡혀 내쳐질 때
        [SerializeField] float photoZoom = 0.88f;            // 사진을 세우는 동안 화면이 다가가는 정도(1 = 그대로)
        [SerializeField] float twistZoom = 0.8f;             // 반전 순간
        [SerializeField] float tapVolume = 0.5f;             // 소리 나지 않는 물건을 살펴볼 때의 "툭"
        [SerializeField] bool musicDuringChase = false;      // 쫓기는 동안 음악을 틀지. 끄면 심장 소리만 남는다

        [Header("공포 연출 (ADR 0016). 규칙은 바꾸지 않는다")]
        [SerializeField] float phantomStepsMinGap = 20f;     // 15일·정전: 내 것이 아닌 발소리가 들리는 간격(최소, 초)
        [SerializeField] float phantomStepsMaxGap = 38f;
        [SerializeField] float phantomStepsVolume = 0.32f;   // 그 발소리의 크기(ADR 0030: 0.5 → 0.32, 들릴 듯 말 듯)
        [SerializeField] float childStareGap = 26f;           // 15일: 아이가 보이지 않을 나를 똑바로 쳐다보는 간격(초)
        [SerializeField] int childStareRange = 6;             // 내가 이 칸 수 안에 있을 때만
        [SerializeField] float watcherStepVolume = 0.9f;      // 사흘째 그것의 발소리(가까울수록 크다)

        [Header("배경 음악 (docs/audio-plan.md 5절)")]
        [SerializeField] float musicVolume = 0.35f;
        [SerializeField] float musicFade = 1.5f;             // 곡을 바꿀 때 줄이고 키우는 시간(초)
        [SerializeField] bool musicDuringBlackout = true;    // 정전 중에도 음악을 튼다(ADR 0030: 긴장 곡 bgm_tension)
        [SerializeField] string houseMusicId = "bgm_unease";  // 집 안(알리기) 곡. 파일이 없으면 bgm_game(ADR 0030)
        [SerializeField] string blackoutMusicId = "bgm_tension"; // 정전 곡. 파일이 없으면 bgm_game(ADR 0030)

        [Header("연출 비교 (수업 12주차): 소리 물건을 건드린 순간")]
        [SerializeField] NoiseFeedback noiseFeedback = NoiseFeedback.RingBurst;   // None = 연출 없음. A안 RingBurst, B안 FlyToChild. 제작자가 고르기 전의 임시 기본값은 A안

        [Header("소리 물건 표시")]
        [SerializeField] int soundHintRange = 3;             // 이 칸 수 안에 들어오면 소리 나는 물건에 파동 고리가 보인다

        [Header("8월 15일 (ADR 0009)")]
        [SerializeField] string[] day15Changed = { "futon", "cushion", "sink", "desk", "shoes" };   // 어제와 달라진 것(소품 id)
        [SerializeField] float blackoutDim = 0.46f;          // 정전 때 장면 어둡기(0~1). ADR 0020에서 0.6 → 0.3, ADR 0030에서 0.4 → 0.46
        [SerializeField] float blackoutChildWait = 0f;       // 정전 중 아이가 소리 난 곳에 머물다 자리로 돌아가기까지(초). 0이면 돌아가지 않고 그 자리에 서 있다(ADR 0020)

        [Header("3~5분 한 판 (ADR 0023): 알리기 → 정전 → 결말. 끄면 네 밤짜리 긴 판")]
        [SerializeField] bool shortSlice = true;
        [SerializeField] int sliceFailPulls = 3;             // 아이가 그것이 부른 창에 이만큼 닿으면 창을 열어 준다(실패). ADR 0025에서 2 → 3
        [SerializeField] float slicePullFirstDelay = 25f;    // 한 판짜리 정전: 그것이 아이를 처음 부르기까지(초). 네 밤짜리는 pullFirstDelay(18)
        [SerializeField, TextArea(4, 8)] string sliceHelpRules =   // 한 판짜리의 도움말 규칙(한 줄에 하나, 최대 6줄). 실제 규칙과 맞춘다(ADR 0025)
            "산 사람은 나를 보지 못한다. 소리가 난 곳으로 올 뿐이다.\n'아이 부르기'가 뜨는 물건만 아이에게 들린다.\n아이가 들으면 머리 위에 ! 가 뜨고, 그 물건으로 걸어온다.\n불이 나가면, 빛나는 물건을 차례로 울려 아이를 차단기까지 이끈다.\n창밖의 그것이 아이를 부르면 소리로 돌려세운다. 세 번 창에 닿으면 끝이다.\n마중불이 다 타기 전에 끝내야 한다.";
        [SerializeField] float sliceFireSeconds = 180f;      // 마중불이 타는 시간(초). 알리기와 정전을 합쳐 이 안에 끝내야 한다. 대사·컷신·일시 정지 중에는 줄지 않는다
        [SerializeField] string sliceFireLine = "마중불이 타는 동안만, 나는 이 집에 머물 수 있다.";
        [SerializeField] string sliceFireOutLine = "마중불이 다 탔다. 불이 없으면, 나는 이 집에 머물 수 없다.";
        // 결말 화면의 글(ADR 0028). 한 문장으로는 무슨 일이 있었는지 알 수 없다는 제작자 지적(12/13)에 따라, 일어난 일 → 그 뜻 → 그 뒤 순서로 늘렸다
        [SerializeField, TextArea(4, 10)] string sliceEndStolen =
            "불은 하나였다.\n아이가 부모를 맞으려고 켠 불이었다. 그 불을 따라 먼저 문턱을 넘은 것은 나였고, 불 하나로는 한 사람만 들어올 수 있었다.\n\n나는 그 사람에게서 아이를 지키려 했다. 지킨 것이 아니라 막아선 것이었다. 창밖의 그 사람은 올해도 제 집에 들어오지 못했다.";
        [SerializeField, TextArea(4, 10)] string sliceEndGaveWay =
            "아이가 창을 열었다.\n창밖에 서 있던 사람이 들어왔다. 아이가 불을 켜고 기다린 사람이었다. 불 하나에 자리는 하나여서, 그 사람이 들어온 만큼 나는 밀려났다.\n\n내년에도 이 집에는 불이 켜진다. 나를 위한 불은 아니다.";
        [SerializeField, TextArea(4, 10)] string sliceEndFireOut =
            "마중불이 다 탔다.\n불이 없으면 망자는 집에 머물 수 없다. 나는 문밖으로 밀려났고, 창밖의 그 사람도 끝내 들어오지 못했다. 아이는 어두운 집에 혼자 남았다.\n\n그 뒤로 그 집 현관 앞에는, 기다리는 이가 둘이 되었다.";
        [SerializeField] string[] monoSliceWon =
        {
            "불단 위에 사진이 놓여 있다. 사진 속 어른은, 내가 아니다.",
            "창밖에 서 있던 이가 이 아이의 부모였다. 나는 남의 불을 따라 들어와 있었다."
        };
        [SerializeField] string[] monoSliceLost =
        {
            "아이가 창을 연다.",
            "“…엄마?”",
            "아이는 나를 돌아보지 않는다. 처음부터 나를 본 적이 없었다."
        };

        [Header("길 안내와 들림 표시 (ADR 0020)")]
        [SerializeField] bool blackoutGuide = true;          // 정전 때 지금 울릴 물건을 빛으로 가리킨다
        [SerializeField] bool guideTrail = false;            // 정전 때 지금 울릴 물건까지 걸어갈 길을 바닥에 점으로 찍는다(ADR 0026). 12/14 제작자 판단으로 끔: 빛·화살표·지도만 남는다
        [SerializeField] int guideTrailSteps = 14;           // 점을 찍는 걸음 수(가까운 쪽부터)
        [SerializeField] float guideRefresh = 0.25f;         // 길 안내를 다시 계산하는 간격(초)
        [SerializeField] bool blackoutFaceScare = false;     // 정전 순간 얼굴 그림을 번쩍 띄울지. ADR 0030: 조사 직후라 뜬금없어 끔(뒤에 선 그것만 보인다)
        [SerializeField] bool pullStartScare = false;        // 그것이 창에서 아이를 부를 때마다 놀람을 줄지. ADR 0030: 노크 소리와 창 깜빡임만 남김
        [SerializeField] bool windowScare = true;            // 갑툭튀는 이것 하나(12/14 17:09 제작자): 아이가 창에 두 번째로 닿은 순간, 조용함 뒤에 창밖의 그것 그림(도트풍)이 번쩍 뜬다
        [SerializeField] float blackoutCgAlpha = 0.45f;      // 정전 직후 글 뒤로 떠오르는 같은 그림의 진하기. 놀람 때 처음 또렷이 보이게 흐리게 둔다(전에는 0.85)
        [SerializeField] bool peakScares = false;            // 가장 무서운 세 순간에 그림을 번쩍 띄울지. ADR 0030: 끔(은은한 공포. 그 순간에는 소리가 끊기기만 한다)
        [SerializeField] float scareHush = 0.6f;             // peakScares를 켰을 때 놀람 직전에 조용히 두는 시간(초)
        [Header("은은한 공포(ADR 0030, 규칙과 무관)")]
        [SerializeField] bool glimpses = true;               // 알리기 동안 가끔 창밖에 그것이 소리 없이 서 있다가, 다가가면 사라진다
        [SerializeField] float glimpseMinGap = 22f;          // 다음에 서 있기까지의 간격(초)
        [SerializeField] float glimpseMaxGap = 40f;
        [SerializeField] float glimpseFirstDelay = 25f;      // 첫 번째는 이만큼 지난 뒤에
        [SerializeField] int glimpseMinCells = 5;            // 주인공에게서 이 칸 이상 떨어진 창에만 선다
        [SerializeField] int glimpseMaxCells = 11;           // 이 칸 이하(화면 안이나 바로 바깥)
        [SerializeField] int glimpseVanishCells = 4;         // 주인공이 이 칸 안으로 오면 사라진다
        [SerializeField] float glimpseSeconds = 7f;          // 다가가지 않아도 이만큼 지나면 사라진다
        [SerializeField] float glimpseAlpha = 0.6f;          // 얼마나 또렷한지(1 = 다 보임)
        [SerializeField] bool lightDips = true;              // 알리기 동안 내가 있는 방의 전등이 가끔 한순간 흐려진다
        [SerializeField] float lightDipMinGap = 18f;
        [SerializeField] float lightDipMaxGap = 34f;
        [SerializeField] float fireGloom = 1f;               // 마중불이 줄수록 화면이 어두워지는 정도(0 = 끔). 가장자리 어둠과 주인공 둘레 빛에 쓴다
        [SerializeField] float fireGloomLight = 0.3f;        // 불이 다 탔을 때 주인공 둘레 빛이 줄어드는 비율
        [SerializeField] float hushSeconds = 6f;             // 아이가 창에 두 번째로 닿은 뒤·결말 직전에 음악이 끊겨 있는 시간(초). 심장 소리만 남는다
        [SerializeField] bool blackoutTension = true;        // ADR 0030: 정전 중에도 아이가 창에 가까울수록 심장 소리·가장자리 어둠
        [SerializeField] int pullDangerNear = 2;             // 아이가 창까지 이 걸음 이하면 긴장 최대
        [SerializeField] int pullDangerFar = 14;             // 이 걸음 이상이면 창 때문의 긴장 없음
        [SerializeField] float pullDangerPerTouch = 0.15f;   // 아이가 창에 닿은 횟수마다 더하는 긴장
        [SerializeField] float fireDangerFrom = 0.3f;        // 남은 불이 이 비율 아래로 떨어지면 긴장이 오른다
        [SerializeField] float scareSeconds = 0.28f;         // 놀람 그림이 화면에 떠 있는 시간(초). 짧을수록 "본 것 같다"에 가깝다(ADR 0021)
        [SerializeField] bool eventPictures = true;          // 창밖의 형체 그림을 천천히 띄우는 컷인을 쓴다
        [SerializeField] float alertSeconds = 1.4f;          // 아이 머리 위 "!"가 떠 있는 시간(초)
        [SerializeField] float noticeSeconds = 1.8f;         // 위쪽 알림 한 줄이 떠 있는 시간(초)

        // 둘째 날 노크 순서(ADR 0011, 0016에서 7번 → 5번). 아이 자리에서 들리는 물건(6개)으로도 다 막을 수 있다.
        // (아래는 0011 당시의 설명) 아이 자리에서 들리는 물건(6개)보다 노크(7번)가 많아서,
        // 뒤쪽 노크는 아이가 걸어가는 길목의 먼 물건으로 막아야 한다. tools/verify 지도 검사가 이 조건을 확인한다.
        static readonly string[] KnockOrder =
            { "window_child", "door_front", "window_master", "door_back", "window_utility" };

        public HousePhase Phase { get; private set; } = HousePhase.Prologue;
        public bool PlayerCanAct => !_paused && !ui.Busy &&
            (Phase == HousePhase.Day1 || Phase == HousePhase.Day2 || Phase == HousePhase.Day15 || Phase == HousePhase.Blackout || Phase == HousePhase.Day3
             || Phase == HousePhase.Outside || Phase == HousePhase.After);

        GridMap _map;
        readonly Dictionary<Cell, HouseProp> _propAt = new Dictionary<Cell, HouseProp>();
        readonly Dictionary<string, HouseProp> _byId = new Dictionary<string, HouseProp>();
        readonly HashSet<string> _noticed = new HashSet<string>();
        readonly HashSet<string> _told = new HashSet<string>();
        readonly Dictionary<HouseProp, bool> _doorOpen = new Dictionary<HouseProp, bool>();
        readonly HashSet<string> _changedFound = new HashSet<string>();
        HouseProp _breaker, _watcherWindow;
        string _room;

        HouseProp _cup, _table, _altar, _fire, _lantern, _trunk, _doorFront, _doorBack;
        Cell _start, _day3Start, _seat, _fireSpot, _watcherWait, _exit, _kickout;
        int _stage = 1;
        bool _inIntro;                                   // 서사 카드 중에는 E가 오프닝 건너뛰기로 쓰이지 않는다
        bool _skip, _twist, _lanternLit, _fireLit, _photoFound, _childCalled;
        float _stun;
        readonly NoiseBudget _budget = new NoiseBudget();
        KnockNight _knocks = new KnockNight(KnockOrder.Length);
        FireClock _clock;
        HoldTimer _hold;
        float _dangerCheck, _danger, _beatTimer;
        float _glimpseTimer = -1f, _dipTimer = 20f, _hush;
        Coroutine _glimpse;
        HouseFlicker _playerLight;
        HouseProp _pullTarget;                                      // 지금 그것이 아이를 부르는 창(정전 긴장 계산용)
        int _kicked;
        float _pullTimer;
        bool _pullActive;
        int _pullCount;
        bool _paused;

        /// <summary>일시 정지 중인가(Esc). 정지 중에는 시간이 멈추고 조작을 받지 않는다.</summary>
        public bool Paused => _paused;
        HouseProp _knockTarget;
        bool _knockActive;
        string _musicWanted, _musicPlaying;
        bool _titleMusic;
        bool _powerOff, _resumePending;
        float _phantomTimer = 35f, _stareTimer = 20f;
        Cell _watcherLastCell;                                  // 정전 중(방 조명이 모두 꺼진다)
        float _lightCheck;
        string _seatRoom;
        Camera _camera;                                // 타이틀 메뉴와 첫 서사 카드 동안

        // ───────────────────────── 시작 ─────────────────────────

        void Start()
        {
            _map = new GridMap(mapText, blockingChars);
            foreach (var p in props)
            {
                if (p == null) continue;
                _propAt[p.Cell] = p;
                if (!string.IsNullOrEmpty(p.Id)) _byId[p.Id] = p;
            }
            _cup = Get("cup"); _table = Get("table"); _altar = Get("altar"); _fire = Get("fire");
            _lantern = Get("lantern"); _trunk = Get("trunk"); _doorFront = Get("door_front"); _doorBack = Get("door_back");
            _breaker = Get("breaker");

            _map.TryMarker('P', out _start);
            _map.TryMarker('Q', out _day3Start);
            _map.TryMarker('F', out _seat);
            _map.TryMarker('G', out _fireSpot);
            _map.TryMarker('V', out _watcherWait);
            _map.TryMarker('X', out _exit);
            _map.TryMarker('Y', out _kickout);

            ui.BuildMinimap(_map, MiniColor);
            child.StepsPerSecond = childStepsPerSecond;
            child.SetSeat(_seat);
            if (cam != null) cam.SetBounds(_map.Width, _map.Height);
            if (ambience != null) { ambience.clip = Clip("amb_night", HouseAudio.Crickets); ambience.loop = true; }
            _hold = new HoldTimer(photoHoldSeconds);
            _seatRoom = RoomOf(_seat);
            if (cam != null) _camera = cam.GetComponent<Camera>();
            ui.SetCompactMenus(shortSlice);
            // 도움말에 미니맵 색의 뜻을 적는다(12/13 제작자 요청). 색은 미니맵이 쓰는 값 그대로
            ui.SetMinimapLegend(
                new[] { MiniPlayer, MiniChild, MiniGoal, MiniFinal, MiniDoor, MiniWindow, MiniFurniture, MiniWall },
                new[] { "나", "아이", "지금 갈 곳 (깜빡임)", shortSlice ? "차단기 (정전 때)" : "마지막 목적지", "문", "창", "가구", "벽" });                              // 한 판짜리: 이어서·저장·처음부터를 메뉴에서 뺀다(ADR 0025)
            ui.SetHelp(HelpRules);
            ui.SetSounds(sfx, Clip("ui_move", HouseAudio.Tick), Clip("ui_confirm", HouseAudio.Tick), HouseAudio.Tick);
            StartCoroutine(Boot());
        }

        static readonly string[] NightNames = { "", "8월 13일 밤", "8월 14일 밤", "8월 15일 밤", "8월 16일 저녁" };

        /// <summary>
        /// 시작: R로 밤을 다시 시작한 경우에는 바로 그 밤으로 간다. 그렇지 않으면 타이틀 메뉴를 보인다.
        /// 처음부터 → 서사 카드와 오프닝 컷신. 이어서 → 남겨 둔 밤의 처음부터(ADR 0013).
        /// </summary>
        IEnumerator Boot()
        {
            bool direct = HouseSession.SkipTitle;                     // R로 이 밤을 다시 시작했다
            HouseSession.SkipTitle = false;
            if (direct || HouseSession.StartStage > 1) { yield return Resume(HouseSession.StartStage); yield break; }

            Phase = HousePhase.Prologue;
            _inIntro = true;
            _titleMusic = true;
            ui.SetHud(false);
            ui.SetBlack(1f);
            if (ambience != null) ambience.Play();
            int saved = HouseSession.SavedStage;
            if (shortSlice && saved > 1) saved = 1;                      // 한 판짜리: 예전 네 밤짜리 기록도 첫 밤으로 보인다
            yield return ui.TitleMenu("마중불", saved > 0, saved > 0 ? "이어서  (" + NightNames[saved] + ")" : "이어서", HelpRules);
            if (ui.TitleChoice == 1 && HouseSession.Load())
            {
                _inIntro = false;
                _titleMusic = false;
                ui.SetHud(true);
                yield return Resume(HouseSession.StartStage);
                yield break;
            }
            HouseSession.Clear();
            yield return Prologue();
        }

        string RoomOf(Cell c) => Rooms.NameAt(c.X, _map.Height - 1 - c.Y);

        static readonly string[] ChapterNames = { "", "8월 13일 · 맞이하는 밤", "8월 14일 · 두드리는 밤", "8월 15일 · 차려진 밤", "8월 16일 · 보내는 밤" };

        /// <summary>
        /// 방 조명(ADR 0015): 어느 방이 밝은지는 Core.RoomLights가 정한다. 처음에는 아이가 있는 방만 밝다.
        /// 주인공이 들어가 본 방은 HouseSession.Visited에 남아 어둑하게 보인다.
        /// </summary>
        void UpdateRoomLights()
        {
            if (roomLights == null) return;
            _lightCheck -= Time.unscaledDeltaTime;
            if (_lightCheck > 0f) return;
            _lightCheck = 0.15f;
            string here = RoomOf(player.Cell);
            if (here != null && Phase != HousePhase.Prologue) HouseSession.Visited.Add(here);
            string childRoom = RoomOf(child.Cell);
            string watcherRoom = Phase == HousePhase.Day3 && watcher.gameObject.activeSelf ? RoomOf(watcher.Cell) : null;
            int night = Mathf.Clamp(_stage, 1, 4);
            for (int i = 0; i < roomLights.Count; i++)
            {
                string room = roomLights.NameOf(i);
                roomLights.SetLevel(i, RoomLights.Level(room, _seatRoom, childRoom, HouseSession.Visited.Contains(room), night, !_powerOff));
                roomLights.SetFlicker(i, room == watcherRoom);              // 그것이 지나가는 방은 불빛이 떨린다(ADR 0016)
            }
        }

        /// <summary>
        /// 놀람 한 번(ADR 0016): 날카로운 소리, 화면 흔들림, 색 번짐. face면 그것의 얼굴이 화면 가득 한순간 보인다.
        /// 규칙과 무관하고, 같은 장면에서 되풀이되지 않게 부르는 쪽이 조건을 건다.
        /// </summary>
        void Scare(bool face) => Scare(face, 0);

        void Scare(bool face, int art)
        {
            if (face && art != 0) { ScareArt(art); return; }
            if (sfx != null) sfx.PlayOneShot(Clip("sting", HouseAudio.Sting), face ? 1f : 0.55f);
            Jolt(face ? shakeKick : shakeOpen, face ? 0.5f : 0.35f, true);
            ui.Flash(face ? 0.35f : 0.18f, 0.25f);
            if (face) ui.ScareFace(scareSeconds, 0);
        }

        /// <summary>그림 한 장을 번쩍 보이는 놀람(art는 HouseUI.scareArt의 순서).</summary>
        void ScareArt(int art)
        {
            if (sfx != null) sfx.PlayOneShot(Clip("sting", HouseAudio.Sting), 1f);
            Jolt(shakeKick, 0.5f, true);
            ui.Flash(0.3f, 0.25f);
            ui.ScareFace(scareSeconds * 1.6f, art);
        }

        /// <summary>
        /// 가장 무서운 순간의 놀람(ADR 0030. 한 판짜리에서는 창 두 번째 순간 하나만 쓴다: windowScare. 나머지 둘은 peakScares로 켠다): 음악을 끊고 scareHush초 조용히 둔 뒤 그림 한 장을 번쩍 띄운다.
        /// 음악은 UpdateMusic이 다시 키운다.
        /// </summary>
        IEnumerator PeakScare(int art)
        {
            if (music != null) music.volume = 0f;
            yield return new WaitForSeconds(scareHush);
            ScareArt(art);
            yield return new WaitForSeconds(scareSeconds * 1.6f + 0.4f);
        }

        /// <summary>그것을 주인공 바로 뒤 칸에 잠깐 세운다(정전 순간). 끝나면 원래 있던 곳(창밖)으로 돌려놓는다.</summary>
        void ShowWatcherBehindPlayer(bool on)
        {
            if (on)
            {
                Cell d = Dir4Util.Delta(player.Facing);
                Cell behind = player.Cell + new Cell(-d.X, -d.Y);
                if (!_map.IsWalkable(behind)) behind = player.Cell + new Cell(1, 0);
                watcher.gameObject.SetActive(true);
                watcher.Bind(_map, behind, Dir4Util.Toward(behind, player.Cell, player.Facing));
                SetAlpha(watcher, 1f, 1f);
            }
            else
            {
                SetAlpha(watcher, 0f, 0f);
                watcher.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 조용한 불안(ADR 0016, 규칙과 무관): 15일과 정전에는 가끔 내 등 뒤에서 내 것이 아닌 발소리가 난다.
        /// 15일에는 가끔 아이가 보이지 않을 나를 똑바로 쳐다본다.
        /// </summary>
        void UpdateUnease()
        {
            if (!PlayerCanAct) return;
            if (Phase == HousePhase.Day15 || Phase == HousePhase.Blackout || (shortSlice && Phase == HousePhase.Day1))
            {
                _phantomTimer -= Time.deltaTime;
                if (_phantomTimer <= 0f)
                {
                    _phantomTimer = UnityEngine.Random.Range(phantomStepsMinGap, phantomStepsMaxGap);
                    StartCoroutine(PhantomSteps());
                }
            }
            if (shortSlice && Phase == HousePhase.Day1) { UpdateGlimpse(); UpdateLightDip(); }
            if (Phase == HousePhase.Day15 && child.State == HouseChild.ChildState.Idle
                && Cell.Manhattan(child.Cell, player.Cell) <= childStareRange)
            {
                _stareTimer -= Time.deltaTime;
                if (_stareTimer <= 0f)
                {
                    _stareTimer = childStareGap;
                    child.LookAtCell(player.Cell);
                    ShowEmote(child, Emote.Dots, 2.2f);
                }
            }
        }

        /// <summary>
        /// 창밖의 그것(ADR 0030): 알리기 동안 가끔, 주인공에게서 조금 떨어진 창 바깥에 그것이 소리 없이 서서 아이를 본다.
        /// 소리도 번쩍임도 없다. 주인공이 다가가거나 몇 초가 지나면 스르르 사라진다. 아이가 쉬고 있으면 먼저 그 창을 돌아본다.
        /// </summary>
        void UpdateGlimpse()
        {
            if (!glimpses || _glimpse != null) return;
            if (_glimpseTimer < 0f) _glimpseTimer = glimpseFirstDelay;
            _glimpseTimer -= Time.deltaTime;
            if (_glimpseTimer > 0f) return;
            _glimpseTimer = UnityEngine.Random.Range(glimpseMinGap, glimpseMaxGap);
            if (watcher.gameObject.activeSelf) return;
            HouseProp pick = null;
            int n = 0;
            foreach (var p in props)
            {
                if (p == null || p.Kind != HousePropKind.Window) continue;
                int d = Cell.Manhattan(p.Cell, player.Cell);
                if (d < glimpseMinCells || d > glimpseMaxCells) continue;
                if (UnityEngine.Random.Range(0, ++n) == 0) pick = p;    // 조건에 맞는 창 가운데 고르게 하나
            }
            if (pick != null) _glimpse = StartCoroutine(Glimpse(pick));
        }

        IEnumerator Glimpse(HouseProp window)
        {
            watcher.gameObject.SetActive(true);
            watcher.Bind(_map, OutsideOf(window.Cell), Dir4.Up);
            watcher.TrackActor(child);
            SetAlpha(watcher, 0f, 1f);
            if (child.State == HouseChild.ChildState.Idle) child.LookAtCell(window.Cell);   // 아이가 먼저 알아챈다
            float shown = 0f, age = 0f;
            while (Phase == HousePhase.Day1 && age < glimpseSeconds && Cell.Manhattan(player.Cell, window.Cell) > glimpseVanishCells)
            {
                age += Time.deltaTime;
                shown = Mathf.MoveTowards(shown, glimpseAlpha, Time.deltaTime * 0.6f);
                SetAlpha(watcher, shown, 1f);
                yield return null;
            }
            while (shown > 0f && Phase == HousePhase.Day1)
            {
                shown = Mathf.MoveTowards(shown, 0f, Time.deltaTime * 1.6f);
                SetAlpha(watcher, shown, 1f);
                yield return null;
            }
            _glimpse = null;
            if (Phase == HousePhase.Day1) HideWatcher();                // 다른 단계로 넘어갔으면 그 단계가 그것을 다시 놓는다
        }

        void StopGlimpse()
        {
            if (_glimpse == null) return;
            StopCoroutine(_glimpse);
            _glimpse = null;
            HideWatcher();
        }

        /// <summary>내가 있는 방의 전등이 가끔 한순간 흐려진다(ADR 0030). 소리는 없다.</summary>
        void UpdateLightDip()
        {
            if (!lightDips || roomLights == null) return;
            _dipTimer -= Time.deltaTime;
            if (_dipTimer > 0f) return;
            _dipTimer = UnityEngine.Random.Range(lightDipMinGap, lightDipMaxGap);
            string here = RoomOf(player.Cell);
            for (int i = 0; i < roomLights.Count; i++)
                if (roomLights.NameOf(i) == here) roomLights.Dip(i);
        }

        /// <summary>마중불이 줄어든 만큼 화면이 어두워진다(ADR 0030): 가장자리 어둠이 짙어지고 주인공 둘레 빛이 약해진다.</summary>
        void UpdateGloom()
        {
            float g = SliceClockOn ? Mathf.Clamp01(1f - _clock.Fraction) * fireGloom : 0f;
            if (post != null) post.SetGloom(g);
            if (_playerLight == null && player != null) _playerLight = player.GetComponent<HouseFlicker>();
            if (_playerLight != null) _playerLight.Level = 1f - fireGloomLight * Mathf.Clamp01(g);
        }

        IEnumerator PhantomSteps()
        {
            Cell d = Dir4Util.Delta(player.Facing);
            Vector3 back = player.transform.position - new Vector3(d.X, d.Y, 0f) * 2.5f;
            for (int i = 0; i < 4; i++)
            {
                AudioSource.PlayClipAtPoint(Clip("step", HouseAudio.Step), back, phantomStepsVolume * (1f - 0.16f * i));   // 점점 멀어진다
                yield return new WaitForSeconds(0.42f);
            }
        }

        /// <summary>목표가 화면 밖에 있으면 화면 가장자리에 그쪽을 가리키는 화살표를 보인다(미니맵의 목표 점과 같은 대상).</summary>
        void UpdateGoalArrow()
        {
            Cell goal = default(Cell);
            bool show = _camera != null && PlayerCanAct && TryObjective(out goal);
            Vector2 dir = Vector2.zero;
            if (show)
            {
                Vector3 v = _camera.WorldToViewportPoint(HouseActor.CellToWorld(goal));
                show = v.x < 0.04f || v.x > 0.96f || v.y < 0.08f || v.y > 0.92f;
                dir = new Vector2(v.x - 0.5f, (v.y - 0.5f) * 9f / 16f);
            }
            ui.SetGoalArrow(show, dir);
        }

        HouseProp Get(string id) => _byId.TryGetValue(id, out var p) ? p : null;

        /// <summary>처음부터(서사 카드부터) 다시 시작한다.</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            HouseSession.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>R 키로 다시 시작할 수 있는가. 결말 화면에서만 받는다(플레이 중에 잘못 눌러 판이 날아가지 않게. ADR 0025). 플레이 중에는 Esc 메뉴의 "다시 하기"를 쓴다.</summary>
        public bool RestartKeyAllowed => Phase == HousePhase.Ending;

        /// <summary>지금 밤의 처음부터 다시 시작한다(ADR 0011). 첫날이면 오프닝 없이 첫날 밤부터(ADR 0014). 반전 뒤에는 8월 16일 저녁부터.</summary>
        public void RestartNight()
        {
            Time.timeScale = 1f;
            if (shortSlice) HouseSession.ResetRun();                    // 다녀간 방 표시 등도 처음 상태로(본 결말 기록만 남긴다. ADR 0025)
            HouseSession.StartStage = shortSlice ? 1 : Mathf.Clamp(_stage, 1, 4);
            HouseSession.SkipTitle = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// 오프닝 없이 첫날 밤부터(저장해 둔 첫날 밤을 이어 하거나, 첫날 밤에 R을 눌렀을 때. ADR 0014).
        /// 끝 상태는 오프닝 컷신이 끝난 뒤와 같다: 불은 켜져 있고, 아이는 자리에, 나는 현관 안에 있다.
        /// </summary>
        IEnumerator BeginDay1()
        {
            Phase = HousePhase.Cutscene;
            HouseSession.Clear();
            HouseSession.Save(1);
            yield return ui.Caption("8월 13일 밤|맞이하는 밤", SetupDay1);
            yield return EnterDay1();
        }

        /// <summary>첫날 독백 뒤 조작을 넘겨준다. 한 판짜리(ADR 0023)에서는 여기서 마중불의 시계가 돌기 시작한다.</summary>
        IEnumerator EnterDay1()
        {
            _queuedNoise = null; _day1Going = null;
            Phase = HousePhase.Cutscene;                                // 독백을 E로 넘겨도 오프닝 건너뛰기로 읽히지 않게(12/7: 머리 위 "!"가 안 보이던 원인)
            _skip = false;
            if (shortSlice) ui.ShowMinimap(false);                      // 독백 중에도 지도는 숨긴다(정전 때 꺼낸다. 12/13 실행에서 독백 동안 보였다)
            yield return SayLinesAndWait(monoDay13Start);
            if (shortSlice)
            {
                yield return SayAndWait(sliceFireLine);
                _clock = new FireClock(sliceFireSeconds);
            }
            Phase = HousePhase.Day1;
            ui.SetGoal(Day1Goal());
            if (shortSlice)
            {
                ui.ShowMinimap(false);                                  // 알리기는 불 켜진 방 하나에서 끝난다: 지도는 필요해질 때(정전) 꺼낸다(ADR 0026). M으로는 언제든 켤 수 있다
                if (!HouseSession.MoveHintShown)                        // 조작은 처음 필요한 순간에 한 번만 알린다
                {
                    HouseSession.MoveHintShown = true;
                    ui.ShowKeyHint(7f, "방향키", "이동", "Shift", "달리기");   // 키 안내는 오른쪽 아래에(ADR 0029 6행)
                }
            }
        }

        bool _fireWarned;

        bool SliceClockOn => shortSlice && _clock != null && (Phase == HousePhase.Day1 || Phase == HousePhase.Blackout);

        /// <summary>한 판짜리: 알리기와 정전 동안 마중불이 줄어든다. 다 타면 "꺼진 불"로 끝난다(true를 돌려준다).</summary>
        bool UpdateSliceFire()
        {
            bool died = _clock.Tick(Time.deltaTime, true);
            if (_fire != null) _fire.SetVisualScale(Mathf.Lerp(0.3f, 1f, _clock.Fraction));
            ui.SetFireBar(_clock.Fraction, true);
            if (!_fireWarned && _clock.Fraction <= 0.25f)               // 남은 불 1/4: 색(막대)만이 아니라 글과 화면 맥박으로도 알린다(ADR 0026)
            {
                _fireWarned = true;
                ui.ShowNotice("마중불이 얼마 남지 않았다", false, noticeSeconds + 1f);
                if (post != null) post.Pulse();
            }
            if (!died) return false;
            StartCoroutine(SliceFireOut());
            return true;
        }

        IEnumerator SliceFireOut()
        {
            Phase = HousePhase.Cutscene;
            _pullActive = false;
            ui.SetGoal("");
            child.StopWalk();
            SetDangerOff();
            SetFire(false);
            Jolt(shakeOpen, 0.5f, true);
            _hush = hushSeconds;                                        // 불이 꺼졌다: 음악도 끊긴다(ADR 0030)
            yield return new WaitForSeconds(1.2f);                      // 어둠 속에 잠깐 그대로 둔다
            if (peakScares) yield return PeakScare(0);
            yield return SayAndWait(sliceFireOutLine);
            yield return PlayEnding(SliceRule.Decide(false, HouseSession.PullOpened, sliceFailPulls, true));
        }

        void SetupDay1()
        {
            _stage = 1;
            _told.Clear();
            _noticed.Clear();
            _budget.Reset();
            if (_cup != null) _cup.ResetVisual();
            if (_table != null) _table.SetVisualActive(false);       // 두 번째 찻잔은 아직 없다
            player.Bind(_map, _start, Dir4.Up);
            child.Bind(_map, _seat, Dir4.Up);
            child.SetScripted(false);
            child.SetResting(true);
            SetDoor(_doorFront, false);
            SetDoor(_doorBack, false);
            SetFire(true);
            HideWatcher();
            if (cam != null) { cam.FollowTarget(); cam.Snap(); }
        }

        /// <summary>둘째 날 이후의 밤에서 다시 시작한다. 그 밤 앞까지의 결과(둘째 찻잔, 노크 결과)는 HouseSession에서 가져온다.</summary>
        IEnumerator Resume(int stage)
        {
            Phase = HousePhase.Cutscene;
            ui.SetBlack(1f);
            SetLantern(false);
            SetFire(stage < 4);
            if (_table != null) _table.SetVisualActive(true);
            watcher.gameObject.SetActive(false);
            SetAlpha(player, 1f, 0.8f);
            player.Bind(_map, _start, Dir4.Up);
            child.Bind(_map, _seat, Dir4.Up);
            if (ambience != null) ambience.Play();
            _inIntro = false;
            ui.SetHud(true);
            if (stage >= 3) _knocks = new KnockNight(KnockOrder.Length, HouseSession.Blocked, HouseSession.Opened);
            if (stage <= 1 || shortSlice) yield return BeginDay1();     // 한 판짜리에는 밤이 하나뿐이다(예전 네 밤짜리 기록이 남아 있어도)
            else if (stage == 2) yield return BeginDay2();
            else if (stage == 3) yield return BeginDay15();
            else yield return BeginDay3();
        }

        // ───────────────────────── 오프닝 컷신 (글 대신 인물의 움직임으로 보여 준다. E로 건너뛰기) ─────────────────────────
        // 서사 카드는 오봉을 설명하는 첫 장만 남기고, 나머지 세 장이 말하던 것을 장면으로 바꿨다(ADR 0012).
        //   마중불: 아이가 나와 불을 피우고 어두운 길 쪽을 바라보다 들어간다
        //   떠돌던 나: 어둠 속에서 불을 보고 걸어 들어온다
        //   문은 스스로 열지 못한다 / 산 사람은 나를 보지 못한다: 문을 흔들자 아이가 열고, 바로 앞의 나를 보지 못한 채 두리번거린다
        //   불 하나에 한 사람: 내가 들어간 뒤, 불가에 또 하나의 형체가 서고 불이 흔들린다

        IEnumerator Prologue()
        {
            Phase = HousePhase.Prologue;
            _stage = 1;
            _budget.Reset();
            SetFire(false);
            SetLantern(false);
            if (_table != null) _table.SetVisualActive(false);       // 두 번째 찻잔은 아직 없다
            watcher.gameObject.SetActive(false);
            SetDoor(_doorFront, false);
            SetDoor(_doorBack, false);

            Cell inside = _doorFront.Cell + Dir4Util.Delta(Dir4.Up);      // 현관 안쪽 칸
            Cell outside = _doorFront.Cell + Dir4Util.Delta(Dir4.Down);   // 문 바로 바깥 칸
            Cell belowFire = _fire.Cell + Dir4Util.Delta(Dir4.Down);      // 불 앞(대문 쪽)

            player.Bind(_map, _exit, Dir4.Up);                            // 대문 밖 어둠 속에서 시작한다
            SetAlpha(player, 0f, 0.8f);
            child.Bind(_map, _start, Dir4.Down);                          // 아이는 현관 안에서 나온다
            child.SetScripted(true);
            ui.SetHud(false);
            if (cam != null) { cam.Focus(HouseActor.CellToWorld(_fire.Cell) + Vector3.up * openingShotUp, openingPanSmooth); cam.Snap(); }
            if (ambience != null) ambience.Play();

            _inIntro = true;
            yield return ui.IntroCards(introCards, introLineFade, introLineGap);
            _inIntro = false;
            _titleMusic = false;                                          // 타이틀 곡은 여기까지. 컷신은 벌레 소리만으로 간다
            yield return ui.CaptionOnBlack("8월 13일 밤|맞이하는 밤", 1.6f);
            ui.SetLetterbox(true, "E  건너뛰기");
            yield return ui.FadeBlack(0f, 1.0f);
            yield return Wait(0.8f);

            // 1. 아이가 나와 마중불을 피우고, 어두운 길 쪽을 한참 바라본다
            if (!_skip) { SetDoor(_doorFront, true); Play(Clip("door", HouseAudio.Wind)); }
            yield return WalkActorTo(child, _fireSpot, 2f);
            child.LookAtCell(_fire.Cell);
            yield return Wait(0.7f);
            if (!_skip) Play(Clip("ignite", Sfx.Ignite));
            SetFire(true);
            yield return Wait(1.3f);
            child.LookAtCell(_exit);
            yield return Wait(0.6f);
            ShowEmote(child, Emote.Dots, 1.6f);
            yield return Wait(2.2f);
            yield return WalkActorTo(child, inside, 2f);
            if (!_skip) child.ScriptedWalk(_seat, () => { child.Face(Dir4.Up); child.SetResting(true); });   // 화면 밖에서 자리로 간다
            StartCoroutine(CloseDoorWhenFree(_doorFront, 0.3f));
            yield return Wait(1.6f);

            // 2. 어둠 속에서 내가 불을 보고 걸어온다
            for (float t = 0f; t < 1.6f && !_skip; t += Time.deltaTime) { SetAlpha(player, t / 1.6f, 0.8f); yield return null; }
            SetAlpha(player, 1f, 0.8f);
            yield return Wait(1.0f);
            yield return WalkActorTo(player, belowFire, 1.4f);
            yield return Wait(1.4f);

            // 3. 문 앞에 서지만 스스로 열지 못한다. 문을 흔든다
            yield return WalkActorTo(player, outside, 1.8f);
            player.SetFacing(Dir4.Up);
            yield return Wait(0.6f);
            for (int i = 0; i < 2 && !_skip; i++)
            {
                _doorFront.Shake();
                Play(NoiseClip(_doorFront));
                yield return Wait(0.9f);
            }

            // 4. 소리를 들은 아이가 문을 연다. 바로 앞에 선 나를 보지 못하고 두리번거리다 돌아선다
            child.SetScripted(true);
            yield return WalkActorTo(child, inside, 2.6f);
            if (!_skip) { SetDoor(_doorFront, true); Play(Clip("door", HouseAudio.Wind)); }
            child.Face(Dir4.Down);
            yield return Wait(0.7f);
            ShowEmote(child, Emote.Question, 1.5f);
            yield return Wait(0.7f);
            child.Face(Dir4.Left); yield return Wait(0.5f);
            child.Face(Dir4.Right); yield return Wait(0.5f);
            child.Face(Dir4.Down); yield return Wait(0.8f);
            if (!_skip) child.ScriptedWalk(_seat, () => { child.Face(Dir4.Up); child.SetResting(true); });
            yield return Wait(1.0f);

            // 열린 문으로 내가 따라 들어가고, 문이 닫힌다
            yield return WalkActorTo(player, _start, 2.2f);
            StartCoroutine(CloseDoorWhenFree(_doorFront, 0.2f));
            yield return Wait(1.4f);

            // 5. 닫힌 문밖. 불가에 또 하나의 형체가 서고, 불이 흔들린다. 벌레 소리가 끊긴다
            if (!_skip)
            {
                watcher.gameObject.SetActive(true);
                watcher.Bind(_map, _exit, Dir4.Up);
                SetTint(watcher, openingShadeTint);
                for (float t = 0f; t < 1.4f && !_skip; t += Time.deltaTime) { SetAlpha(watcher, t / 1.4f, openingShadeAlpha); yield return null; }
                yield return WalkActorTo(watcher, belowFire, 1.3f);
                if (ambience != null && !_skip) ambience.Stop();
                if (!_skip) Jolt(shakeKnock, 0.5f, true);
                for (int i = 0; i < 3 && !_skip; i++)
                {
                    if (_fire != null) _fire.SetVisualScale(0.5f);
                    yield return Wait(0.12f);
                    if (_fire != null) _fire.SetVisualScale(1f);
                    yield return Wait(0.2f);
                }
                watcher.LookAtCell(_doorFront.Cell);
                yield return Wait(2.0f);
                yield return ui.FadeBlack(1f, 0.5f);
            }

            // 끝 상태(건너뛰었을 때도 같다): 불은 켜져 있고, 아이는 자리에, 나는 현관 안에 있다
            ui.SetBlack(1f);
            ClearTint();
            HideWatcher();
            SetFire(true);
            child.StopWalk();
            child.Bind(_map, _seat, Dir4.Up);
            child.SetScripted(false);
            child.SetResting(true);
            player.Bind(_map, _start, Dir4.Up);
            SetAlpha(player, 1f, 0.8f);
            if (!Occupied(_doorFront.Cell)) SetDoor(_doorFront, false);
            if (cam != null) { cam.FollowTarget(); cam.Snap(); }
            if (ambience != null && !ambience.isPlaying) ambience.Play();
            ui.SetLetterbox(false);
            ui.SetHud(true);
            _skip = false;                                              // 건너뛰기 표시는 오프닝에서만 쓴다(뒤의 머리 위 표시가 막히지 않게)
            HouseSession.Save(1);                                       // 이어서 = 오프닝 없이 첫날 밤부터
            yield return ui.FadeBlack(0f, 0.8f);

            yield return EnterDay1();
        }

        /// <summary>컷신에서 인물을 goal까지 걷게 한다. 길이 잠깐 막히면 기다리고, 건너뛰면(_skip) 바로 멈춘다.</summary>
        IEnumerator WalkActorTo(HouseActor a, Cell goal, float stepsPerSecond)
        {
            float keep = a.StepsPerSecond;
            a.StepsPerSecond = stepsPerSecond;
            Cell next;
            for (float t = 0f; a.Cell != goal && !_skip && t < 25f; t += Time.deltaTime)
            {
                if (!a.IsMoving && _map.TryNextStep(a.Cell, goal, out next) && _map.IsWalkable(next)) a.TryStepTo(next);
                yield return null;
            }
            while (a.IsMoving) yield return null;
            a.StepsPerSecond = keep;
        }

        void ShowEmote(HouseActor over, Emote kind, float seconds)
        {
            if (fx != null && !_skip && over != null) fx.ShowEmote(over.transform, kind, seconds);
        }

        readonly Dictionary<SpriteRenderer, Color> _tintKeep = new Dictionary<SpriteRenderer, Color>();

        /// <summary>인물을 어두운 형체로 보이게 색을 덮는다(원래 색은 ClearTint가 되돌린다).</summary>
        void SetTint(Component root, Color rgb)
        {
            foreach (var r in root.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!_tintKeep.ContainsKey(r)) _tintKeep[r] = r.color;
                r.color = new Color(rgb.r, rgb.g, rgb.b, r.color.a);
            }
        }

        void ClearTint()
        {
            foreach (var kv in _tintKeep)
                if (kv.Key != null) kv.Key.color = new Color(kv.Value.r, kv.Value.g, kv.Value.b, kv.Key.color.a);
            _tintKeep.Clear();
        }

        string Day1Goal() => $"아이에게 내가 돌아왔음을 알리기 ({Mathf.Min(_noticed.Count, noticeNeeded)}/{noticeNeeded})|아이 가까이의 물건에서 E. 들으면 머리 위에 !가 뜬다";

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !_skip; t += Time.deltaTime) yield return null;
        }

        // ───────────────────────── 첫날: 알리기 ─────────────────────────

        void Notice(string id)
        {
            if (Phase != HousePhase.Day1) return;
            if (_noticed.Add(id)) ui.SetGoal(Day1Goal());
        }

        void CheckDay1Done()
        {
            if (Phase == HousePhase.Day1 && _noticed.Count >= noticeNeeded) StartCoroutine(Day1Finale());
        }

        IEnumerator Day1Finale()
        {
            Phase = HousePhase.Cutscene;
            ui.SetGoal("");
            child.SetScripted(true);
            yield return new WaitForSeconds(0.8f);
            child.Face(Dir4.Left);
            if (_table != null) _table.SetVisualActive(true);        // 아이가 찻잔을 하나 더 내놓는다
            Play(Sfx.Cup);
            yield return new WaitForSeconds(0.9f);
            yield return SayAndWait("“…오셨어요?”");
            yield return SayLinesAndWait(monoDay13End);
            yield return new WaitForSeconds(0.8f);
            if (shortSlice) yield return Blackout();                    // 한 판짜리: 같은 밤에 불이 나간다(ADR 0023)
            else yield return BeginDay2();
        }

        IEnumerator BeginDay2()
        {
            Phase = HousePhase.Cutscene;
            HouseSession.Blocked = 0; HouseSession.Opened = 0; HouseSession.PullBlocked = 0; HouseSession.PullOpened = 0;
            HouseSession.Save(2);
            yield return ui.Caption("8월 14일 밤|두드리는 밤", SetupDay2);
            if (eventPictures) { Tap(); ui.ShowCg(1, 2.6f, -1f, 0f, 0.8f); }
            yield return SayLinesAndWait(monoDay14Start);
            ui.HideCg(1.2f);
            Phase = HousePhase.Day2;
            _knocks = new KnockNight(KnockOrder.Length);
            StartCoroutine(KnockLater(knockFirstDelay));
        }

        // ───────────────────────── 둘째 날: 지키기 ─────────────────────────

        void SetupDay2()
        {
            _stage = 2;
            _told.Clear();
            _budget.Reset();
            if (_cup != null) _cup.ResetVisual();
            player.Bind(_map, _start, Dir4.Up);
            child.Bind(_map, _seat, Dir4.Up);
            child.SetScripted(false);
            SetDoor(_doorFront, false);
            SetDoor(_doorBack, false);
            HideWatcher();
            if (cam != null) cam.Snap();
        }

        IEnumerator KnockLater(float delay)
        {
            yield return new WaitForSeconds(delay);
            while (ui.Busy) yield return null;
            if (Phase == HousePhase.Day2) StartKnock();
        }

        void StartKnock()
        {
            var target = Get(KnockOrder[_knocks.Index]);
            if (target == null) return;
            _knockActive = true;
            _knockTarget = target;

            // 그것이 바깥에 서서 아이를 들여다본다(나를 보는 게 아니다: 반전 복선)
            watcher.gameObject.SetActive(true);
            watcher.Bind(_map, OutsideOf(target.Cell), Dir4.Up);
            watcher.TrackActor(child);
            SetAlpha(watcher, 1f, 1f);

            Play(Clip("knock", HouseAudio.Knock));
            Jolt(shakeKnock, 0.35f, false);
            target.Flash(1.4f);
            ui.SetGoal($"두드리는 소리에서 아이를 떼어 놓기 ({_knocks.Index + 1}/{KnockOrder.Length})|아이가 문에 닿기 전에, 오늘 밤 아직 쓰지 않은 물건으로 소리를 내자");
            child.GoTo(target.Cell, () => StartCoroutine(KnockReached(target)));
        }

        IEnumerator KnockReached(HouseProp target)
        {
            if (!_knockActive || Phase != HousePhase.Day2) yield break;
            _knockActive = false;
            child.SetScripted(true);
            Play(Clip("door", HouseAudio.Wind));
            Jolt(shakeOpen, 0.4f, true);
            if (target.Kind == HousePropKind.Door) SetDoor(target, true);
            child.LookAtCell(target.Cell);
            // 아이는 아무것도 보지 못한다. 그것은 바로 앞에서 아이를 들여다보다가 물러난다.
            yield return new WaitForSeconds(1.8f);
            yield return FadeOutActor(watcher, 1.2f);
            if (target.Kind == HousePropKind.Door) StartCoroutine(CloseDoorWhenFree(target, 0.5f));
            child.SetScripted(false);                                   // 열린 횟수는 NextKnock이 센다. 그만큼 사흘째 그것이 빨라진다
            child.ReturnToSeat(0.5f);
            NextKnock(false);
        }

        void KnockDiverted()
        {
            _knockActive = false;
            Play(Clip("door", HouseAudio.Wind));
            StartCoroutine(FadeOutActor(watcher, 1.5f));                 // 두드림이 멎고 형체가 물러난다
            NextKnock(true);
        }

        /// <summary>막았든 열렸든 다음 노크로 넘어간다. 결과는 목표 줄에 짧게 남긴다.</summary>
        void NextKnock(bool held)
        {
            _knocks.Resolve(held);
            string n = $"|막은 횟수 {_knocks.Blocked} · 열린 횟수 {_knocks.Opened}";
            ui.SetGoal(held ? "두드림이 멎었다" + n : "아이가 열어 버렸다" + n);
            if (_knocks.Done) StartCoroutine(Day2End());
            else StartCoroutine(KnockLater(_knocks.GapBeforeNext(knockGap, knockGapShrink, knockGapMin)));
        }

        IEnumerator Day2End()
        {
            Phase = HousePhase.Cutscene;
            ui.SetGoal("");
            HouseSession.Blocked = _knocks.Blocked;
            HouseSession.Opened = _knocks.Opened;
            yield return new WaitForSeconds(2.5f);
            yield return BeginDay15();
        }

        IEnumerator BeginDay15()
        {
            Phase = HousePhase.Cutscene;
            HouseSession.PullBlocked = 0; HouseSession.PullOpened = 0;
            HouseSession.Save(3);
            yield return ui.Caption("8월 15일 밤|차려진 밤", SetupDay15);
            yield return SayLinesAndWait(monoDay15Start);
            Phase = HousePhase.Day15;
            ui.SetGoal(Day15Goal());
        }

        // ───────────────────────── 8월 15일: 차려진 자리 (ADR 0009) ─────────────────────────

        void SetupDay15()
        {
            _stage = 3;
            _told.Clear();
            _changedFound.Clear();
            HouseSession.PullBlocked = 0;
            HouseSession.PullOpened = 0;
            if (_cup != null) _cup.ResetVisual();
            player.Bind(_map, _start, Dir4.Up);
            child.Bind(_map, _seat, Dir4.Up);
            child.SetScripted(false);
            SetDoor(_doorFront, false);
            SetDoor(_doorBack, false);
            HideWatcher();
            if (cam != null) cam.Snap();
        }

        int Day15Need => Mathf.Clamp(day15Needed, 1, day15Changed.Length);
        string Day15Goal() => $"어제와 달라진 것 찾기 ({Mathf.Min(_changedFound.Count, Day15Need)}/{Day15Need})|아이가 무언가를 차려 두었다. 방마다 물건을 살펴보자";

        /// <summary>15일에 달라진 물건(day15Changed)을 조사했으면 센다. 다 찾으면 정전이 온다.</summary>
        void CheckChanged(HouseProp prop)
        {
            if (Phase != HousePhase.Day15 || prop == null) return;
            if (System.Array.IndexOf(day15Changed, prop.Id) < 0 || !_changedFound.Add(prop.Id)) return;
            ui.SetGoal(Day15Goal());
            if (_changedFound.Count == Day15Need) StartCoroutine(Blackout());
        }

        IEnumerator Blackout()
        {
            Phase = HousePhase.Cutscene;
            StopGlimpse();
            while (ui.Busy) yield return null;                          // 마지막 조사 문장을 다 읽은 뒤
            ui.SetGoal("");
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 3; i++)                                 // 전등이 몇 번 깜빡이다 나간다
            {
                ui.SetDim(blackoutDim); yield return new WaitForSeconds(0.08f + 0.05f * i);
                if (i == 2) ShowWatcherBehindPlayer(true);              // 마지막으로 불이 들어온 순간, 바로 뒤에 그것이 서 있다
                ui.SetDim(0f); yield return new WaitForSeconds(0.12f);
                if (i == 2) { if (blackoutFaceScare) Scare(true); yield return new WaitForSeconds(blackoutFaceScare ? 0.18f : 0.32f); ShowWatcherBehindPlayer(false); }   // 뒤에 선 그것이 불이 나가며 사라진다(ADR 0030: 얼굴 번쩍은 끔)
            }
            Play(Clip("breaker", HouseAudio.Static));
            Jolt(shakeOpen, 0.4f, true);
            _powerOff = true;
            ui.SetDim(blackoutDim);
            if (ambience != null) ambience.Stop();
            child.SetScripted(true);                                    // 아이는 그 자리에 멈춰 선다
            child.SetScripted(false);
            yield return new WaitForSeconds(0.8f);
            ShowWatcherAtWindowNear(child.Cell);
            if (eventPictures) ui.ShowCg(1, 2.2f, -1f, 0f, blackoutCgAlpha);   // 글을 읽는 동안 창밖의 형체가 뒤에 천천히, 흐리게 떠오른다
            yield return SayLinesAndWait(monoBlackout);
            ui.HideCg(1.0f);
            _budget.Reset();                                            // 15일에 살펴본 물건도 정전 때는 다시 쓸 수 있다
            if (shortSlice) { HouseSession.PullOpened = 0; HouseSession.PullBlocked = 0; }   // 한 판짜리: 이 정전만으로 결말을 가린다
            if (shortSlice) { ui.ShowMinimap(true); ui.ShowKeyHint(5f, "M", "지도"); }   // 이제 다른 방으로 가야 한다: 지도를 꺼낸다
            _pullTimer = shortSlice ? slicePullFirstDelay : pullFirstDelay;
            _pullActive = false;
            _pullCount = 0;
            Phase = HousePhase.Blackout;
            RefreshGuide();
        }

        const string BlackoutTitle = "아이를 차단기까지 이끌기";
        const string BlackoutPlainGoal = BlackoutTitle + "|다용도실 구석. '아이 부르기'가 뜨는 물건을 이어서 울리자";

        // ───────────────────────── 정전 길 안내 (ADR 0020) ─────────────────────────

        readonly List<Vector3> _trailPoints = new List<Vector3>();
        HouseProp _day1Going;                                           // 첫날: 아이가 지금 걸어가는 물건
        HouseProp _queuedNoise;                                         // 첫날: 아이가 걸어가는 동안 울린 다음 물건(도착하면 이어서 간다)
        readonly List<Cell> _guideCells = new List<Cell>();
        readonly List<HouseProp> _guideProps = new List<HouseProp>();
        HouseProp _guide, _childGoingTo;                 // 지금 가리키는 물건 / 아이가 내 소리를 듣고 걸어가고 있는 물건
        bool _guideReady;
        int _guideTotal;
        float _guideTimer;
        string _guideGoal;

        /// <summary>길 안내와 목표 글을 다음 프레임에 곧바로 다시 정한다(아이를 부르거나, 그것이 아이를 부른 직후).</summary>
        void RefreshGuide() { _guideTimer = 0f; _guideGoal = null; }

        /// <summary>
        /// 정전 중 "지금 울릴 물건"을 정해 빛(HouseBeacon)·미니맵·목표 글로 보여 준다. 어느 물건인지는 Core.SoundChain이 정한다:
        /// 아이의 지금 자리에서 차단기까지 가장 적은 횟수로 이어지는 소리 사슬의 첫 물건이다.
        /// 아이가 방금 울린 물건으로 걸어오는 동안에는 그다음 차례를 옅게 미리 보여 준다(그때는 아직 들리지 않을 수 있다).
        /// </summary>
        void UpdateGuide()
        {
            if (Phase != HousePhase.Blackout || _breaker == null || !blackoutGuide)
            {
                if (_guide != null) { _guide = null; if (beacon != null) beacon.Hide(); }
                _guideTotal = 0;
                if (Phase != HousePhase.Blackout) { _guideGoal = null; _childGoingTo = null; }
                else if (_guideGoal != BlackoutPlainGoal) ui.SetGoal(_guideGoal = BlackoutPlainGoal);   // 길 안내를 끈 정전: 글로만 알린다
                return;
            }
            _guideTimer -= Time.deltaTime;
            if (_guideTimer > 0f) return;
            _guideTimer = guideRefresh;

            _guideCells.Clear();
            _guideProps.Clear();
            int goal = -1;
            foreach (var p in props)
            {
                if (p == null) continue;
                bool sound = p.Kind == HousePropKind.Noise || p.Kind == HousePropKind.Trunk || (p.Kind == HousePropKind.Door && !IsOpen(p));
                if (!sound || SpentTonight(p)) continue;
                if (p == _breaker) goal = _guideProps.Count;
                _guideProps.Add(p);
                _guideCells.Add(p.Cell);
            }

            HouseProp next = null;
            bool ready = true;
            int left = -1;
            bool going = child.State == HouseChild.ChildState.Going && _childGoingTo != null;   // 내 소리를 듣고 걸어오는 중(창으로 가던 길에 돌아선 것도 포함)
            if (child.State != HouseChild.ChildState.Scripted)
            {
                int i = SoundChain.Next(_map, child.Cell, _guideCells, goal, hearingRange, out left);
                if (i >= 0) next = _guideProps[i];
                Cell stand;
                if (going && next == _childGoingTo && next != _breaker && _map.TryNearestNeighbor(next.Cell, child.Cell, out stand, out _))
                {
                    int left2;
                    int j = SoundChain.Next(_map, stand, _guideCells, goal, hearingRange, out left2);
                    if (j >= 0 && _guideProps[j] != next) { next = _guideProps[j]; left = left2; ready = false; }
                }
            }
            _guide = next;
            _guideReady = ready;
            if (beacon != null)
            {
                if (next != null) beacon.Show(HouseActor.CellToWorld(next.Cell), ready);
                else beacon.Hide();
                // 바닥의 길 안내 점: 화살표가 벽 너머를 가리켜 어느 문으로 돌아가야 할지 알 수 없던 문제(12/5 실행)를 푼다
                Cell stand; int steps;
                if (guideTrail && next != null && _map.TryNearestNeighbor(next.Cell, player.Cell, out stand, out steps) && steps > 0)
                {
                    _trailPoints.Clear();
                    foreach (var c in _map.PathTo(player.Cell, stand, guideTrailSteps)) _trailPoints.Add(HouseActor.CellToWorld(c));
                    beacon.ShowTrail(_trailPoints);
                }
                else beacon.HideTrail();
            }

            if (left > _guideTotal) _guideTotal = left;                 // 그것이 아이를 멀리 데려가면 남은 횟수가 다시 늘 수 있다
            string title = BlackoutTitle;
            // ADR 0027: 남은 횟수는 목표 글에 붙이지 않는다(갈 곳은 빛나는 물건과 바닥 점이 알린다. 목표 글은 바뀔 때만 잠깐 뜬다)                // 그것이 아이를 데려가면 늘 수 있으므로 "n/m"이 아니라 남은 횟수로 보인다(12/7)
            string hint;
            if (_pullActive && !going) hint = "그것이 아이를 창으로 부른다. 빛나는 물건을 울리자";
            else if (going && _childGoingTo == _breaker) hint = "아이가 차단기로 오고 있다";
            else if (next == null) hint = "다용도실 구석. 아이 가까이의 물건부터 울리자";
            else if (!ready) hint = "아이가 오는 중이다. 다음 빛나는 물건으로 가자";
            else if (next == _breaker) hint = "아이가 가까이 왔다. 차단기 앞에서 E";
            else hint = "빛나는 물건 앞에서 E. 아이가 소리를 따라온다";
            string text = title + "|" + hint;
            if (text != _guideGoal) ui.SetGoal(_guideGoal = text);
        }

        /// <summary>
        /// 정전 중 줄다리기(ADR 0011): 창밖의 그것이 일정 간격으로 아이를 부르고, 아이는 그 창으로 걸어간다.
        /// 아이가 창에 닿기 전에 아직 쓰지 않은 물건으로 소리를 내면 아이는 그쪽으로 돌아선다.
        /// </summary>
        void UpdatePull()
        {
            if (_pullActive) return;
            _pullTimer -= Time.deltaTime;
            if (_pullTimer > 0f) return;
            // 아이가 내 소리 쪽으로 걸어가는 중에는 부르지 않는다(이미 쓴 물건이 헛되지 않게)
            if (child.State == HouseChild.ChildState.Scripted || child.State == HouseChild.ChildState.Going) { _pullTimer = 1f; return; }
            var target = PickWindow(child.Cell, pullMinSteps);
            if (target == null || !child.GoTo(target.Cell, () => StartCoroutine(PullReached(target)))) { _pullTimer = 1.5f; return; }
            PlaceWatcherAt(target);
            _pullActive = true;
            Play(Clip("knock", HouseAudio.Knock));
            Jolt(shakeKnock, 0.35f, false);
            target.Flash(1.4f);
            _childGoingTo = null;                                       // 이제 아이는 내 소리가 아니라 창으로 간다
            RefreshGuide();
            if (pullStartScare) Scare(false);                           // 창 너머로 그것이 번쩍 보인다(ADR 0030: 기본 끔)
            _pullTarget = target;
        }

        IEnumerator PullReached(HouseProp target)
        {
            if (!_pullActive || Phase != HousePhase.Blackout) yield break;
            _pullActive = false;
            _pullTarget = null;
            child.SetScripted(true);
            Play(Clip("door", HouseAudio.Wind));
            Jolt(shakeOpen, 0.4f, true);
            child.LookAtCell(target.Cell);
            yield return new WaitForSeconds(1.6f);
            if (Phase != HousePhase.Blackout) yield break;
            HouseSession.PullOpened++;                                  // 사흘째 그것이 그만큼 빨라진다
            if (shortSlice && SliceRule.Decide(false, HouseSession.PullOpened, sliceFailPulls) != Ending.None)
            {
                yield return SliceLost();                               // 한 판짜리: 아이가 창을 열어 준다
                yield break;
            }
            if (shortSlice && HouseSession.PullOpened == sliceFailPulls - 1)
            {
                _hush = hushSeconds;                                    // 한 번만 더 닿으면 끝: 음악이 끊기고 심장 소리만 남는다(ADR 0030)
                if (windowScare || peakScares) yield return PeakScare(1);
            }
            if (shortSlice) ui.SetWindowCount(HouseSession.PullOpened, sliceFailPulls);
            if (shortSlice) ui.ShowNotice($"아이가 창에 닿았다  {HouseSession.PullOpened}/{sliceFailPulls}", false, noticeSeconds + 1f);   // 실패까지 남은 횟수가 읽히게(ADR 0025)
            _budget.Reset();                                            // 놀란 아이는 이미 들은 소리에도 다시 돌아본다(막다른 상태가 생기지 않게 한다)
            child.SetScripted(false);
            ShowWatcherAtWindowNear(child.Cell, target);                // 그것은 다른 창으로 옮겨 간다
            RefreshGuide();
            NextPull();
        }

        /// <summary>아이에게서 minSteps 걸음 이상 떨어진 창 가운데 가장 가까운 창. 그런 창이 없으면 가장 먼 창.</summary>
        HouseProp PickWindow(Cell from, int minSteps)
        {
            HouseProp best = null, farthest = null;
            int bestLen = int.MaxValue, farLen = -1;
            foreach (var p in props)
            {
                if (p == null || p.Kind != HousePropKind.Window) continue;
                if (!_map.TryNearestNeighbor(p.Cell, from, out _, out int len)) continue;
                if (len > farLen) { farLen = len; farthest = p; }
                if (len >= minSteps && len < bestLen) { bestLen = len; best = p; }
            }
            return best != null ? best : farthest;
        }

        void PlaceWatcherAt(HouseProp window)
        {
            _watcherWindow = window;
            watcher.gameObject.SetActive(true);
            watcher.Bind(_map, OutsideOf(window.Cell), Dir4.Up);
            watcher.TrackActor(child);
            SetAlpha(watcher, 1f, 1f);
        }

        void NextPull()
        {
            _pullCount++;
            _pullTimer = Mathf.Max(pullGapMin, pullGap - pullGapShrink * _pullCount);
        }

        /// <summary>아이에게 가장 가까운 창 바깥에 그것을 세운다. 그것은 아이를 본다(둘째 날과 같은 복선: 나를 보는 게 아니다).</summary>
        void ShowWatcherAtWindowNear(Cell c, HouseProp except = null)
        {
            HouseProp best = null;
            int bestD = int.MaxValue;
            foreach (var p in props)
            {
                if (p == null || p.Kind != HousePropKind.Window || p == except) continue;
                int d = Cell.Manhattan(p.Cell, c);
                if (d < bestD) { bestD = d; best = p; }
            }
            if (best == null || (best == _watcherWindow && watcher.gameObject.activeSelf)) return;
            _watcherWindow = best;
            watcher.gameObject.SetActive(true);
            watcher.Bind(_map, OutsideOf(best.Cell), Dir4.Up);
            watcher.TrackActor(child);
            SetAlpha(watcher, 1f, 1f);
            best.Flash(0.8f);
        }

        IEnumerator PowerRestored()
        {
            Phase = HousePhase.Cutscene;
            _pullActive = false;
            _pullTarget = null;
            SetDangerOff();
            ui.SetGoal("");
            child.SetScripted(true);
            yield return new WaitForSeconds(0.6f);
            Play(Clip("breaker", HouseAudio.Clatter));
            if (_breaker != null) _breaker.Shake();
            for (int i = 0; i < 2; i++)
            {
                ui.SetDim(0f); yield return new WaitForSeconds(0.1f);
                ui.SetDim(blackoutDim); yield return new WaitForSeconds(0.15f);
            }
            ui.SetDim(0f);
            _powerOff = false;
            if (ambience != null) ambience.Play();
            if (_watcherWindow != null) child.LookAtCell(_watcherWindow.Cell);
            yield return FadeOutActor(watcher, 1.0f);
            _watcherWindow = null;
            yield return SayAndWait("아이가 창 쪽을 돌아본다. 아무도 없다.");
            yield return new WaitForSeconds(1.0f);
            if (!shortSlice) { yield return BeginDay3(); yield break; }
            // 한 판짜리(ADR 0023): 불이 들어오자 불단의 사진이 보인다. 아이를 지켰지만, 지킨 자리는 내 자리가 아니었다
            yield return SayLinesAndWait(monoSliceWon);
            yield return PlayEnding(SliceRule.Decide(true, HouseSession.PullOpened, sliceFailPulls));
        }

        /// <summary>한 판짜리의 실패: 아이가 창밖의 그것(진짜 부모)에게 창을 열어 준다.</summary>
        IEnumerator SliceLost()
        {
            Phase = HousePhase.Cutscene;
            _pullActive = false;
            ui.SetGoal("");
            SetDangerOff();
            _hush = hushSeconds;                                        // 창이 열린다: 음악이 끊긴 채로 글을 읽는다(ADR 0030)
            if (peakScares) yield return PeakScare(2);
            if (eventPictures) ui.ShowCg(1, 1.6f, -1f, 0f, 0.85f);
            yield return SayLinesAndWait(monoSliceLost);
            ui.HideCg(0.8f);
            yield return PlayEnding(Ending.GaveWay);
        }

        IEnumerator BeginDay3()
        {
            Phase = HousePhase.Cutscene;
            HouseSession.Save(4);
            yield return ui.Caption("8월 16일 저녁|보내는 밤", SetupDay3);
            yield return Day3Opening();
        }

        // ───────────────────────── 사흘째: 쫓김 ─────────────────────────

        void SetupDay3()
        {
            _stage = 4;
            ui.SetDim(0f);
            _told.Clear();
            _kicked = 0;
            _clock = null;
            _hold.Hold = photoHoldSeconds;
            _hold.Reset();
            if (_cup != null) _cup.ResetVisual();
            player.Bind(_map, _day3Start, Dir4.Down);
            child.Bind(_map, _seat, Dir4.Up);
            child.SetScripted(true);
            SetDoor(_doorFront, false);
            SetDoor(_doorBack, false);
            SetFire(false);
            HideWatcher();
            if (cam != null) cam.Snap();
        }

        IEnumerator Day3Opening()
        {
            Phase = HousePhase.Cutscene;
            // 아이가 송별불을 피우러 나간다
            Cell inside; int len;
            if (_map.TryNearestNeighbor(_doorFront.Cell, child.Cell, out inside, out len))
                yield return WalkChild(inside);
            SetDoor(_doorFront, true);
            yield return WalkChild(_fireSpot);
            child.Face(Dir4.Right);
            yield return new WaitForSeconds(0.6f);
            Play(Clip("ignite", Sfx.Ignite));
            SetFire(true);
            yield return new WaitForSeconds(0.8f);
            yield return SayLinesAndWait(monoDay16Fire);              // 송별불이 무엇인지, 오늘 무엇을 해야 하는지

            // 문이 열린 사이 그것이 들어온다. 벌레 소리가 끊긴다.
            if (ambience != null) ambience.Stop();
            watcher.gameObject.SetActive(true);
            watcher.Bind(_map, _watcherWait, Dir4.Up);
            Jolt(shakeKnock, 0.6f, true);
            for (float t = 0f; t < 1f; t += Time.deltaTime) { SetAlpha(watcher, t, 1f); yield return null; }
            watcher.TrackPlayer();
            watcher.StepsPerSecond = ChaseRule.Speed(chaseStepsPerSecond, chaseBonusPerOpen, HouseSession.TotalOpened, chaseMaxStepsPerSecond);
            yield return SayLinesAndWait(monoDay16Enter);
            yield return new WaitForSeconds(0.3f);

            child.ScriptedWalk(_seat, () => { child.Face(Dir4.Up); child.SetScripted(false); });
            _stun = 1.5f;
            _clock = new FireClock(fireSeconds);                        // 송별불은 이 밤 내내 줄어든다
            Phase = HousePhase.Day3;
            ui.SetGoal(Day3Goal);
        }

        const string Day3Goal = "불단의 사진 세우기|송별불이 꺼지기 전에. 불단 앞에서 E를 누르고 있는다";

        /// <summary>반전 전에 송별불이 꺼졌다. 결말이 아니라 이 밤을 다시 시작한다(반전은 반드시 보게 한다).</summary>
        IEnumerator FireDiedEarly()
        {
            Phase = HousePhase.Cutscene;
            ui.SetGoal("");
            SetDangerOff();
            watcher.StopWalk();
            SetFire(false);
            Jolt(shakeOpen, 0.5f, true);
            yield return SayAndWait("송별불이 꺼졌다. 인사를 남기지 못했다.");
            yield return ui.FadeBlack(1f, 0.8f);
            RestartNight();
        }

        /// <summary>사흘째(쫓김·문밖): 불이 줄고, 불단 앞에서 E를 누르고 있으면 사진이 세워지고, 그것이 가까우면 심장 소리가 빨라진다.</summary>
        void UpdateNight()
        {
            if (_clock != null)
            {
                bool died = _clock.Tick(Time.deltaTime, true);
                if (_fire != null) _fire.SetVisualScale(Mathf.Lerp(0.3f, 1f, _clock.Fraction));
                ui.SetFireBar(_clock.Fraction, true);
                if (died) { StartCoroutine(FireDiedEarly()); return; }
            }

            // 사진 세우기: 불단을 마주 보고 E를 누르고 있는 동안만 찬다
            bool atPhoto = Phase == HousePhase.Day3 && !player.IsMoving && _altar != null
                           && player.Cell + Dir4Util.Delta(player.Facing) == _altar.Cell;
            var kb = Keyboard.current;
            bool held = atPhoto && kb != null && (kb.eKey.isPressed || kb.spaceKey.isPressed || kb.enterKey.isPressed);
            bool done = _hold.Tick(Time.deltaTime, held);
            float held01 = photoHoldSeconds <= 0f ? 0f : Mathf.Clamp01(_hold.Elapsed / photoHoldSeconds);
            ui.SetHoldBar(held01, held && !done);
            if (cam != null) cam.Zoom(held ? Mathf.Lerp(1f, photoZoom, held01) : 1f, 1.2f);   // 누르고 있는 동안 화면이 사진 쪽으로 다가간다
            if (done) { StartCoroutine(Twist()); return; }

            UpdateDanger();
        }

        void UpdateDanger()
        {
            _dangerCheck -= Time.deltaTime;
            if (_dangerCheck <= 0f)
            {
                _dangerCheck = 0.2f;
                bool chasing = Phase == HousePhase.Day3 && watcher.gameObject.activeSelf;
                _danger = chasing && _map.TryPathLength(watcher.Cell, player.Cell, out int steps)
                    ? Danger.Level(steps, dangerNear, dangerFar) : 0f;
                if (Phase == HousePhase.Blackout && blackoutTension) _danger = BlackoutTension();
            }
            ui.SetDanger(_danger * dangerDimMax);
            if (post != null) post.SetDanger(_danger);
            if (Phase == HousePhase.Day3 && watcher.gameObject.activeSelf && watcher.Cell != _watcherLastCell)
            {
                _watcherLastCell = watcher.Cell;                        // 그것이 한 칸 옮길 때마다 무거운 발소리
                if (sfx != null && _danger > 0.05f) sfx.PlayOneShot(Clip("step", HouseAudio.Step), watcherStepVolume * (0.25f + 0.75f * _danger));
            }
            if (_danger <= 0f) { _beatTimer = 0f; return; }
            _beatTimer -= Time.deltaTime;
            if (_beatTimer > 0f) return;
            _beatTimer = Danger.BeatInterval(_danger, beatSlow, beatFast);
            if (sfx != null) sfx.PlayOneShot(Clip("heartbeat", HouseAudio.Heartbeat), heartbeatVolume * Mathf.Lerp(0.45f, 1f, _danger));
        }

        /// <summary>
        /// 정전 중의 긴장(ADR 0030, 표현만): 그것이 부르는 동안 아이가 창에 가까울수록, 아이가 창에 닿은 횟수가 많을수록,
        /// 남은 불이 적을수록 높다. 판정은 바꾸지 않는다(심장 소리·가장자리 어둠·화면 어둡기에만 쓴다).
        /// </summary>
        float BlackoutTension()
        {
            float pull = 0f;
            if (_pullActive && _pullTarget != null && _map.TryNearestNeighbor(_pullTarget.Cell, child.Cell, out _, out int len))
                pull = Danger.Level(len, pullDangerNear, pullDangerFar);
            float touched = shortSlice ? HouseSession.PullOpened * pullDangerPerTouch : 0f;
            float fire = SliceClockOn && fireDangerFrom > 0f ? Mathf.Clamp01((fireDangerFrom - _clock.Fraction) / fireDangerFrom) * 0.6f : 0f;
            return Mathf.Clamp01(Mathf.Max(pull + touched * (pull > 0f ? 1f : 0.5f), fire));
        }

        void SetDangerOff()
        {
            _danger = 0f;
            ui.SetDanger(0f);
            ui.SetHoldBar(0f, false);
            if (post != null) post.SetDanger(0f);
            if (cam != null) cam.Zoom(1f, 1.5f);
        }

        void UpdateChase()
        {
            if (_stun > 0f) { _stun -= Time.deltaTime; return; }
            if (watcher.IsMoving) return;
            if (Cell.Manhattan(watcher.Cell, player.Cell) == 1) { StartCoroutine(KickOut()); return; }
            if (_map.TryNextStep(watcher.Cell, player.Cell, out var next) && _map.IsWalkable(next))
                watcher.TryStepTo(next);
        }

        IEnumerator KickOut()
        {
            Phase = HousePhase.Cutscene;
            _kicked++;
            _hold.Reset();
            SetDangerOff();
            Play(Clip("door", HouseAudio.Wind));
            Jolt(shakeKick, 0.5f, true);
            ScareArt(2);                                                // 뻗어 오는 손
            yield return ui.FadeBlack(1f, 0.4f);
            player.Bind(_map, _kickout, Dir4.Down);
            StartCoroutine(CloseDoorWhenFree(_doorFront, 0f));
            StartCoroutine(CloseDoorWhenFree(_doorBack, 0f));
            if (cam != null) cam.Snap();
            yield return new WaitForSeconds(0.3f);
            yield return ui.FadeBlack(0f, 0.6f);
            yield return SayAndWait("문밖으로 내쳐졌다.");
            Phase = HousePhase.Outside;
            ui.SetGoal("창문을 두드려 아이 부르기|아이가 문을 열어 주어야 다시 들어갈 수 있다");
        }

        void KnockFromOutside(HouseProp prop)
        {
            Play(Clip("knock", HouseAudio.Knock));
            prop.Flash(1.2f);
            if (child.State == HouseChild.ChildState.Scripted) return;

            // 아이는 더 가까운 문으로 가서 연다
            var door = NearerDoor();
            if (door == null) return;
            child.GoTo(door.Cell, () => { SetDoor(door, true); child.ReturnToSeat(3f); });
        }

        HouseProp NearerDoor()
        {
            int a = int.MaxValue, b = int.MaxValue;
            if (_doorFront != null && _map.TryNearestNeighbor(_doorFront.Cell, child.Cell, out _, out int la)) a = la;
            if (_doorBack != null && _map.TryNearestNeighbor(_doorBack.Cell, child.Cell, out _, out int lb)) b = lb;
            if (a == int.MaxValue && b == int.MaxValue) return null;
            return a <= b ? _doorFront : _doorBack;
        }

        // ───────────────────────── 반전 ─────────────────────────

        IEnumerator Twist()
        {
            Phase = HousePhase.Cutscene;
            _twist = true;
            _stage = 5;
            _told.Clear();
            SetDangerOff();
            ui.SetGoal("");
            watcher.StopWalk();
            _altar.Upright();
            Play(Clip("photo_stand", Sfx.Photo));
            // 반전: 화면이 사진 쪽으로 바짝 다가가고, 집 안의 색이 빠진다. 색은 아이가 나를 위한 등롱을 켤 때 돌아온다.
            if (cam != null) cam.Zoom(twistZoom, 0.6f);
            if (post != null) { post.Pulse(); post.SetDesaturate(true); }
            yield return new WaitForSeconds(0.5f);
            bool closed = false;
            ui.ShowPhoto(watcherFace, watcherAccent, "사진 속 얼굴은, 나를 쫓던 그 사람이었다.", () => closed = true, ui.PortraitWatcher);
            while (!closed) yield return null;
            yield return SayLinesAndWait(monoTwist);                  // 둘째 날의 노크를 되짚고, 불 하나 = 한 사람을 다시 알린다
            if (cam != null) cam.Zoom(1f, 0.5f);
            yield return new WaitForSeconds(0.4f);

            // 그것은 더 쫓지 않는다. 송별불 곁으로 가서 기다린다.
            watcher.StepsPerSecond = 2f;
            watcher.WalkTo(_watcherWait, () => watcher.LookAtCell(_fire.Cell));
            if (!IsOpen(_doorFront)) SetDoor(_doorFront, true);
            if (!IsOpen(_doorBack)) SetDoor(_doorBack, true);           // 뒷마당 창고로 가는 길을 열어 둔다
            if (_clock == null) _clock = new FireClock(fireSeconds);
            _clock.EnsureAtLeast(fireAfterTwistMin);
            Phase = HousePhase.After;
            ui.SetGoal("뒷마당 창고 살펴보기|송별불이 사그라들고 있다");
        }

        void UpdateFire()
        {
            ui.SetFireBar(_clock.Fraction, !_lanternLit);
            bool died = _clock.Tick(Time.deltaTime, !(_lanternLit || _childCalled));   // 아이가 상자로 오기 시작하면 불은 더 줄지 않는다
            if (_fire != null && !_lanternLit) _fire.SetVisualScale(Mathf.Lerp(0.3f, 1f, _clock.Fraction));
            if (!died) return;
            SetFire(false);
            StartCoroutine(PlayEnding(EndingRule.Decide(_twist, _lanternLit, _fireLit, false, false, true)));
        }

        IEnumerator FoundTrunk()
        {
            child.SetScripted(true);
            yield return new WaitForSeconds(0.8f);
            yield return SayAndWait("“…이 집에 살던 분인가.”");
            yield return new WaitForSeconds(0.4f);
            Cell stand; int len;
            if (_map.TryNearestNeighbor(_lantern.Cell, child.Cell, out stand, out len))
                yield return WalkChild(stand);
            child.LookAtCell(_lantern.Cell);
            yield return new WaitForSeconds(0.6f);
            Play(Clip("ignite", Sfx.Ignite));
            SetLantern(true);                                           // 낯선 망자를 위한 불
            if (post != null) post.SetDesaturate(false);                // 색이 돌아온다
            yield return new WaitForSeconds(0.8f);
            yield return FadeOutActor(watcher, 1.6f);                   // 진짜 부모는 송별불을 건넌다
            ui.SetGoal("등롱 불을 따라 대문으로|아이가 켜 준 불이다");
        }

        IEnumerator StepAside()
        {
            Phase = HousePhase.Cutscene;
            ui.SetGoal("");
            yield return new WaitForSeconds(0.5f);
            yield return FadeOutActor(watcher, 1.6f);
            yield return new WaitForSeconds(0.8f);
            yield return PlayEnding(EndingRule.Decide(_twist, _lanternLit, _fireLit, false, true, false));
        }

        // ───────────────────────── 매 프레임 ─────────────────────────

        void Update()
        {
            var kb = Keyboard.current;
            if (Phase == HousePhase.Prologue && !_inIntro && kb != null &&
                (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                _skip = true;

            // 에디터 전용 F9: 지금 화면을 파일로 남긴다(일시 정지 중에도 된다)
            if (editorNightKeys && Application.isEditor && kb != null && kb.f9Key.wasPressedThisFrame) CaptureScreen();

            if (UpdatePause(kb)) return;

            if (editorNightKeys && Application.isEditor && kb != null)
            {
                // F7: 8월 15일 밤에 달라진 것 찾기를 건너뛰고 바로 정전으로(확인·녹화용)
                if (kb.f7Key.wasPressedThisFrame && (Phase == HousePhase.Day15 || (shortSlice && Phase == HousePhase.Day1)) && !ui.Busy) { StartCoroutine(Blackout()); return; }
                int jump = kb.f2Key.wasPressedThisFrame ? 2 : kb.f3Key.wasPressedThisFrame ? 3 : kb.f4Key.wasPressedThisFrame ? 4 : 0;
                if (kb.f6Key.wasPressedThisFrame) _stun = 30f;
                if (jump > 0)
                {
                    HouseSession.StartStage = jump;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    return;
                }
            }

            ui.SetPrompt(PlayerCanAct ? PromptFor(player.Cell + Dir4Util.Delta(player.Facing)) : "");
            UpdateMusic();
            UpdateMinimap();
            UpdateRoomName();
            UpdateSoundHints();
            UpdateGuide();
            UpdateRoomLights();
            UpdateGoalArrow();
            UpdateUnease();
            UpdateGloom();
            ui.SetChapter(Phase == HousePhase.Prologue ? "" : ChapterNames[Mathf.Clamp(_stage, 1, 4)]);
            if (SliceClockOn) ui.SetFireBar(_clock.Fraction, true);     // 한 판짜리: 남은 불을 알리기·정전 내내 보인다
            else if (Phase != HousePhase.Day3 && Phase != HousePhase.Outside && Phase != HousePhase.After) ui.SetFireBar(0f, false);
            if (ui.Busy) return;
            if (SliceClockOn && UpdateSliceFire()) return;
            if (Phase == HousePhase.Day3) { UpdateChase(); if (Phase == HousePhase.Day3) UpdateNight(); }
            else if (Phase == HousePhase.Outside) UpdateNight();
            else if (Phase == HousePhase.Blackout) { UpdatePull(); if (Phase == HousePhase.Blackout) UpdateDanger(); }
            else if (Phase == HousePhase.After) UpdateFire();
        }

        int _shot;

        /// <summary>
        /// 에디터 전용(F9): Game 화면을 프로젝트 폴더의 .scratch/captures/ 에 PNG로 남긴다(과제·제작 기록용 화면).
        /// 빌드에서는 동작하지 않는다.
        /// </summary>
        void CaptureScreen()
        {
            const string dir = ".scratch/captures";
            System.IO.Directory.CreateDirectory(dir);
            string path = dir + "/shot_" + System.DateTime.Now.ToString("MMdd_HHmmss") + "_" + (_shot++) + ".png";
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[Majungbul] 화면을 저장했다: " + path);
        }

        /// <summary>
        /// Esc: 일시 정지를 켜고 끈다. 조작할 수 있는 동안에만 켤 수 있다(대화·선택창·컷신 중에는 Esc가 다른 뜻이거나 쓰이지 않는다).
        /// 정지 중에는 Time.timeScale을 0으로 해서 인물·불·노크가 모두 멈춘다. 정지 중 Q는 게임을 끝낸다.
        /// </summary>
        bool UpdatePause(Keyboard kb)
        {
            if (kb == null) return _paused;
            if (_resumePending) { _resumePending = false; SetPaused(false); return true; }
            if (_paused)
            {
                switch (ui.PauseTick())                                   // 메뉴 입력은 HouseUI가 받고, 정한 일만 여기서 한다
                {
                    case HouseUI.PauseAction.Resume: _resumePending = true; break;   // 한 프레임 뒤에 푼다(정하기 키가 앞 칸 조사로 이어지지 않게)
                    case HouseUI.PauseAction.Save: SaveNow(); break;
                    case HouseUI.PauseAction.RestartNight: Time.timeScale = 1f; RestartNight(); break;
                    case HouseUI.PauseAction.RestartAll: Time.timeScale = 1f; Restart(); break;
                    case HouseUI.PauseAction.Quit: Time.timeScale = 1f; QuitGame(); break;
                }
                return true;
            }
            if (kb.escapeKey.wasPressedThisFrame && PlayerCanAct) { SetPaused(true); return true; }
            return false;
        }

        /// <summary>
        /// 일시 정지 화면의 S: 지금 밤을 남긴다(ADR 0014). 남는 것은 밤의 번호와 앞선 밤의 결과이고, 밤 안에서의 위치·진행은 남지 않는다.
        /// 타이틀의 "이어서"는 그 밤의 처음부터 시작한다.
        /// </summary>
        string HelpRules => shortSlice ? sliceHelpRules : helpRules;

        void SaveNow()
        {
            int night = shortSlice ? 1 : Mathf.Clamp(_stage, 1, 4);
            HouseSession.Save(night);
            ui.SetPauseNote($"저장했다. '이어서'는 {NightNames[night]}의 처음부터 시작한다");
        }

        void SetPaused(bool on)
        {
            _paused = on;
            Time.timeScale = on ? 0f : 1f;
            ui.SetPause(on);
        }

        /// <summary>다른 방에 들어서면 방 이름을 잠깐 띄운다(Core.Rooms). 문틈·벽 칸에서는 바꾸지 않는다.</summary>
        void UpdateRoomName()
        {
            if (!PlayerCanAct) return;
            string name = Rooms.NameAt(player.Cell.X, _map.Height - 1 - player.Cell.Y);
            if (name == null || name == _room) return;
            _room = name;
            ui.ShowRoomName(name);
        }

        /// <summary>소리 나는 물건(소리·문·상자)에 가까이 가면 파동 고리를 보인다. 열린 문은 제외.</summary>
        void UpdateSoundHints()
        {
            bool can = PlayerCanAct;
            foreach (var p in props)
            {
                if (p == null) continue;
                bool sound = (p.Kind == HousePropKind.Noise || p.Kind == HousePropKind.Trunk
                             || (p.Kind == HousePropKind.Door && !IsOpen(p))) && !SpentTonight(p);   // 이미 쓴 물건은 고리가 꺼진다
                // 고리는 아이에게 들리는 물건에만 뜬다(ADR 0016). 아이가 소리를 듣지 않는 구간에서는 가까운 물건에 뜬다
                bool audible = !HearingMatters || Audible(p);
                p.SetHint(can && sound && audible && Cell.Manhattan(p.Cell, player.Cell) <= soundHintRange);
            }
        }

        // ───────────────────────── 조사·소리 ─────────────────────────

        public void Interact(Cell front)
        {
            if (!PlayerCanAct) return;

            if (Phase == HousePhase.After && !_lanternLit && watcher.gameObject.activeSelf && front == watcher.Cell)
            {
                // 첫 항목이 기본값이자 Esc의 결과다. 결말을 확정하는 "비켜선다"는 둘째에 둔다.
                ui.Choose("“그 불은, 내 아이가 켠 거야.”", "그대로 있는다", "비켜선다", pick =>
                {
                    if (pick == 1) StartCoroutine(StepAside());
                }, HouseSpeaker.Watcher);
                return;
            }

            if (!_propAt.TryGetValue(front, out var prop)) return;
            switch (prop.Kind)
            {
                case HousePropKind.Cup:
                    if (Phase == HousePhase.Day1 && !_noticed.Contains("cup") && child.State == HouseChild.ChildState.Idle)
                    {
                        prop.Nudge(player.Facing, cupNudge);
                        Play(Sfx.Cup);
                        child.LookAtCell(prop.Cell);                     // 아이는 컵을 본다. 나를 보지 않는다.
                        Notice("cup");
                        StartCoroutine(FaceUpThenCheck(1.6f));
                        return;
                    }
                    ui.Say(prop.TextFor(_stage));
                    return;

                case HousePropKind.Photo:
                    if (Phase == HousePhase.Day3) return;                 // 누르고 있어야 세워진다(UpdateNight)
                    ui.Say(_twist ? "바로 선 사진. 내 얼굴이 아니다." : prop.TextFor(_stage));
                    return;

                case HousePropKind.Fire:
                    ui.Say(!_fireLit ? "꺼진 불." : _stage >= 4 ? "송별불." : "마중불.");
                    return;

                case HousePropKind.Lantern:
                    ui.Say(_lanternLit ? "등롱에 불이 켜져 있다." : prop.TextFor(_stage));
                    return;

                case HousePropKind.Window:
                    if (Phase == HousePhase.Outside) { KnockFromOutside(prop); return; }
                    Tap();
                    ui.Say(prop.TextFor(_stage));
                    return;

                case HousePropKind.Door:
                    if (IsOpen(prop)) { ui.Say("문이 열려 있다."); return; }
                    if (Phase == HousePhase.Outside) { KnockFromOutside(prop); return; }
                    MakeNoise(prop);
                    return;

                case HousePropKind.Trunk:
                    if (Phase == HousePhase.After && !_photoFound)
                    {
                        _photoFound = true;
                        ui.SayLines(new[]
                        {
                            "상자 안에 사진 한 장과 낡은 등롱이 있다.",
                            "어른 하나와 아이 하나. 어른의 얼굴만 지워져 있다.",
                            "……이 집은 원래, 내 집이었다."
                        }, () => CallChildToTrunk(prop));
                        return;
                    }
                    if (Phase == HousePhase.After) { CallChildToTrunk(prop); return; }
                    MakeNoise(prop);
                    return;

                case HousePropKind.Noise:
                    MakeNoise(prop);
                    return;

                default:
                    Tap();
                    if (prop.Id == "mirror" && _stage >= 3 && !HouseSession.MirrorScared)
                    {
                        HouseSession.MirrorScared = true;                // 한 판에 한 번
                        Scare(true);                                    // 거울 속에서 그것이 이쪽을 본다
                    }
                    ui.Say(prop.TextFor(_stage));
                    CheckChanged(prop);
                    return;
            }
        }

        /// <summary>
        /// 반전 후 상자를 조사하면 상자가 크게 울리고, 아이는 거리와 상관없이 그 소리를 따라 상자까지 온다(ADR 0006 쉬움 조정).
        /// 아이가 오기 시작하면 송별불은 더 줄지 않는다.
        /// </summary>
        void CallChildToTrunk(HouseProp trunk)
        {
            if (_childCalled) { ui.Say("아이가 이쪽으로 오고 있다."); return; }
            Play(NoiseClip(trunk));
            trunk.Shake();
            child.SetScripted(false);
            child.StepsPerSecond = 3f;
            if (!child.GoTo(trunk.Cell, () => OnChildArrived(trunk))) return;
            _childCalled = true;
            ui.SetGoal("아이를 기다리기|아이가 소리를 따라 상자 쪽으로 오고 있다");
        }

        // ───────────────────────── 미니맵 ─────────────────────────

        // 미니맵 색(UI 한 벌과 같은 먹색·미색 계열, ADR 0017): 벽은 미색 선, 바닥은 어두운 남색, 마당은 더 어둡게
        static readonly Color MiniWall = new Color(0.62f, 0.58f, 0.52f), MiniFloor = new Color(0.16f, 0.07f, 0.07f),
            MiniYard = new Color(0.05f, 0.03f, 0.03f), MiniFurniture = new Color(0.30f, 0.14f, 0.12f),
            MiniDoor = new Color(0.84f, 0.51f, 0.24f), MiniWindow = new Color(0.62f, 0.6f, 0.6f),
            MiniPlayer = new Color(0.85f, 0.93f, 1f), MiniChild = new Color(1f, 0.72f, 0.35f), MiniGoal = new Color(0.95f, 0.32f, 0.24f),
            MiniFinal = new Color(0.80f, 0.69f, 0.48f, 0.9f);

        Color MiniColor(Cell c)
        {
            char t = _map.TileAt(c);
            if (t == '#' || t == ' ') return MiniWall;
            if (t == 'w') return MiniWindow;
            if (t == 'D' || t == 'E') return MiniDoor;
            if (t == 'O') return new Color(0.95f, 0.55f, 0.2f);
            if (t == 'S' || blockingChars.IndexOf(t) >= 0) return MiniFurniture;
            return t == ',' || "GVXY".IndexOf(t) >= 0 ? MiniYard : MiniFloor;
        }

        void UpdateMinimap()
        {
            if (Phase == HousePhase.Ending) { for (int i = 0; i < 4; i++) ui.SetMinimapDot(i, false, default(Cell), Color.clear); return; }
            ui.SetMinimapDot(0, true, player.Cell, MiniPlayer);
            ui.SetMinimapDot(1, child.gameObject.activeSelf, child.Cell, MiniChild);
            Cell goal;
            ui.SetMinimapDot(2, TryObjective(out goal), goal, MiniGoal, true);   // 쫓아오는 그것은 표시하지 않는다
            // 정전: 깜빡이는 점은 "지금 울릴 물건"이고, 마지막 목적지인 차단기는 따로 옅은 금색 점으로 남긴다(ADR 0020)
            bool final = Phase == HousePhase.Blackout && _breaker != null && _guide != null && _guide != _breaker;
            ui.SetMinimapDot(3, final, final ? _breaker.Cell : default(Cell), MiniFinal);
        }

        /// <summary>지금 가야 할 곳. 첫날(탐색)과 문밖에서는 표시하지 않는다.</summary>
        bool TryObjective(out Cell c)
        {
            c = default(Cell);
            switch (Phase)
            {
                case HousePhase.Day1:
                    c = child.Cell; return true;                          // 첫날의 목표는 아이다
                case HousePhase.Day2:
                    if (_knockActive && _knockTarget != null) { c = _knockTarget.Cell; return true; }
                    return false;
                case HousePhase.Blackout:
                    if (_breaker == null) return false;
                    c = (_guide != null ? _guide : _breaker).Cell; return true;   // 지금 울릴 물건(없으면 차단기)
                case HousePhase.Day3:
                    if (_altar == null) return false;
                    c = _altar.Cell; return true;
                case HousePhase.After:
                    if (_lanternLit) { c = _exit; return true; }
                    if (!_childCalled && _trunk != null) { c = _trunk.Cell; return true; }
                    return false;
            }
            return false;
        }

        string PromptFor(Cell front)
        {
            if (Phase == HousePhase.After && !_lanternLit && watcher.gameObject.activeSelf && front == watcher.Cell) return "E  다가가기";
            if (!_propAt.TryGetValue(front, out var p)) return "";
            switch (p.Kind)
            {
                case HousePropKind.Noise: return NoisePrompt(p, "E  소리 내기");
                case HousePropKind.Trunk: return Phase == HousePhase.After ? "E  열어 보기" : NoisePrompt(p, "E  소리 내기");
                case HousePropKind.Door: return IsOpen(p) ? "" : Phase == HousePhase.Outside ? "E  두드리기" : NoisePrompt(p, "E  문 흔들기");
                case HousePropKind.Window: return Phase == HousePhase.Outside ? "E  두드리기" : "E  살펴보기";
                case HousePropKind.Cup: return Phase == HousePhase.Day1 && !_noticed.Contains("cup") ? "E  찻잔 밀기" : "E  살펴보기";
                case HousePropKind.Photo: return Phase == HousePhase.Day3 ? "E  꾹 눌러 사진 세우기" : "E  살펴보기";
                default: return "E  살펴보기";
            }
        }

        /// <summary>
        /// 소리 나는 물건 앞의 안내 글(ADR 0020). 아이를 소리로 움직여야 하는 구간에서는 지금 누르면 아이에게 들리는지를 글로 구분한다:
        /// 들리면 "아이 부르기", 멀어서 안 들리면 plain 뒤에 "(아이에게 안 들림)". 판정은 MakeNoise와 같다.
        /// </summary>
        string NoisePrompt(HouseProp p, string plain)
        {
            if (SpentTonight(p)) return "이미 쓴 물건";                   // E로 할 일이 없다: 키 모양을 붙이지 않는다(ADR 0026)
            if (!HearingMatters || child.State == HouseChild.ChildState.Scripted) return plain;
            if (Phase == HousePhase.Day2 && _knockActive && p == _knockTarget) return plain;   // 그것이 두드리는 곳으로는 아이를 돌릴 수 없다
            return Audible(p) ? "E  아이 부르기 )))" : plain + " (아이에게 안 들림)";   // " )))" = 소리 표시를 붙이라는 뜻(HouseUI.SetPrompt)
        }

        int[,] _hearDist;
        Cell _hearFrom;
        float _hearAt = -1f;

        /// <summary>
        /// 아이의 지금 자리에서 이 물건 소리가 들리는가(화면 표시용). child.CanHear와 같은 판정이지만,
        /// 아이 자리에서 모든 칸까지의 걸음 수를 한 번만 구해 두고 여러 물건에 쓴다(아이가 칸을 옮기거나 0.25초가 지나면 다시 구한다).
        /// </summary>
        bool Audible(HouseProp p)
        {
            if (_hearDist == null || _hearFrom != child.Cell || Time.time - _hearAt > 0.25f)
            {
                _hearFrom = child.Cell;
                _hearDist = _map.DistancesFrom(_hearFrom);
                _hearAt = Time.time;
            }
            Cell stand;
            return SoundChain.Hears(_map, _hearDist, _hearFrom, p.Cell, hearingRange, out stand);
        }

        IEnumerator FaceUpThenCheck(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (child.State == HouseChild.ChildState.Idle) child.Face(Dir4.Up);
            CheckDay1Done();
        }

        /// <summary>소리를 낸다. 처음 한 번은 조사 문장도 보여 준다. 아이가 들을 수 있으면 그 물건 쪽으로 온다.</summary>
        void MakeNoise(HouseProp prop)
        {
            Play(NoiseClip(prop));
            prop.Shake();
            string key = prop.Id + "@" + _stage;
            // 한 판짜리: 정전 중이거나 아이가 이 소리를 듣는 경우에는 조사 문장 창을 띄우지 않는다.
            // 창이 뜨면 아이가 일어나는 순간과 머리 위 "!"가 가려지고, E로 닫아야 해서 흐름이 끊긴다(ADR 0025)
            bool heard = HearingMatters && child.State != HouseChild.ChildState.Scripted && ChildListens(prop) && !SpentTonight(prop);
            bool quiet = shortSlice && (Phase == HousePhase.Blackout || heard);
            if (!quiet && !_told.Contains(key)) { _told.Add(key); ui.Say(prop.TextFor(_stage)); }
            CheckChanged(prop);

            // 첫날: 아이가 앞의 소리 쪽으로 걸어가는 중에 다른 물건을 울리면, 예전에는 아이가 방향을 바꿔 앞의 물건이 세어지지 않았다
            // (제작자: "하나 누르고 바로 다음 거 누르면 씹힌다", 12/13). 이제 앞의 물건에 먼저 들르고 그다음에 이 물건으로 간다.
            if (Phase == HousePhase.Day1 && child.State == HouseChild.ChildState.Going && _day1Going != null && _day1Going != prop && !SpentTonight(prop))
            {
                _queuedNoise = prop;
                // 알림 글은 띄우지 않는다(12/14 제작자: "아이가 나중에 온다는 글이 마음에 안 든다"). 소리 고리 연출만 보인다
                if (fx != null && noiseFeedback != NoiseFeedback.None)
                    fx.Play(noiseFeedback, HouseActor.CellToWorld(prop.Cell), child.transform, false);
                return;
            }

            // 아이가 이 소리를 듣고 오는가. 결과를 연출에만 알려 준다(연출이 규칙을 바꾸지 않는다).
            // 한 밤에 한 번(ADR 0011): 아이가 실제로 돌아본 물건만 쓴 것으로 치고, 쓴 물건에는 다시 오지 않는다.
            // 지금 두드리고 있는 창·문 자체를 흔드는 것으로는 아이를 돌려세울 수 없다.
            bool isKnockTarget = Phase == HousePhase.Day2 && _knockActive && prop == _knockTarget;
            bool spent = SpentTonight(prop);
            bool listens = ChildListens(prop);
            bool coming = listens && !spent && !isKnockTarget
                          && child.GoTo(prop.Cell, () => OnChildArrived(prop));
            if (coming && BudgetApplies) _budget.Spend(prop.Id);
            if (coming)
            {
                ShowEmote(child, Emote.Alert, alertSeconds);              // 아이가 들었다
                _childGoingTo = prop;
                if (Phase == HousePhase.Day1) _day1Going = prop;        // 첫날 줄 세우기용(길 안내가 _childGoingTo를 지우므로 따로 둔다)
                RefreshGuide();
            }
            // 눌렀을 때의 결과를 한 줄로 알린다(ADR 0020). 아이가 화면 밖에 있으면 "!"가 보이지 않기 때문이다
            if (HearingMatters && child.State != HouseChild.ChildState.Scripted)
            {
                if (coming) ui.ShowNotice("아이가 소리를 들었다", true, noticeSeconds);
                else if (isKnockTarget) ui.ShowNotice("그것이 두드리는 곳이다. 다른 물건을 쓰자", false, noticeSeconds);
                else if (spent) ui.ShowNotice("오늘 밤 이미 쓴 물건이다", false, noticeSeconds);
                else if (!listens) ui.ShowNotice("아이에게 들리지 않았다. 너무 멀다", false, noticeSeconds);
                else ui.ShowNotice("아이가 이쪽으로 올 길이 없다", false, noticeSeconds);   // 들었지만 길이 막힘. 아무 반응 없이 넘어가지 않게
            }
            if (fx != null && noiseFeedback != NoiseFeedback.None)
                fx.Play(noiseFeedback, HouseActor.CellToWorld(prop.Cell), child.transform, coming);
        }

        /// <summary>한 밤에 한 번 규칙이 적용되는 구간: 첫날, 둘째 날. 정전에는 적용하지 않는다(ADR 0016. 같은 물건을 다시 써도 된다).</summary>
        bool BudgetApplies => noiseOncePerNight &&
            (Phase == HousePhase.Day1 || Phase == HousePhase.Day2);
        bool SpentTonight(HouseProp prop) => BudgetApplies && prop != null && _budget.IsSpent(prop.Id);

        /// <summary>아이를 소리로 움직여야 하는 구간(소리 고리를 "들리는 물건"에만 띄운다).</summary>
        bool HearingMatters => Phase == HousePhase.Day1 || Phase == HousePhase.Day2 || Phase == HousePhase.Blackout;

        bool ChildListens(HouseProp prop)
        {
            if (child.State == HouseChild.ChildState.Scripted || _childCalled) return false;   // 상자로 오는 중에는 다른 소리에 끌리지 않는다
            if (Phase != HousePhase.Day1 && Phase != HousePhase.Day2 && Phase != HousePhase.Day15 && Phase != HousePhase.Blackout
                && Phase != HousePhase.Day3 && Phase != HousePhase.After) return false;
            return child.CanHear(prop.Cell, hearingRange);
        }

        void OnChildArrived(HouseProp prop)
        {
            switch (Phase)
            {
                case HousePhase.Day1:
                    Notice(prop.Id);
                    _day1Going = null;
                    if (prop.Kind == HousePropKind.Door) PeekDoor(prop);
                    if (_queuedNoise != null)                           // 걸어오는 동안 울린 다음 물건으로 이어서 간다
                    {
                        var next = _queuedNoise;
                        _queuedNoise = null;
                        if (!SpentTonight(next) && ChildListens(next) && child.GoTo(next.Cell, () => OnChildArrived(next)))
                        {
                            if (BudgetApplies) _budget.Spend(next.Id);
                            ShowEmote(child, Emote.Alert, alertSeconds);
                            _day1Going = next;
                            return;
                        }
                        ui.ShowNotice("다음 소리는 아이에게 들리지 않았다", false, noticeSeconds);
                    }
                    child.ReturnToSeat(2f, CheckDay1Done);
                    return;

                case HousePhase.Day2:
                    if (prop.Kind == HousePropKind.Door) PeekDoor(prop);
                    if (_knockActive) KnockDiverted();                  // 노크 대신 내 소리 쪽으로 왔다
                    child.ReturnToSeat(2f);
                    return;

                case HousePhase.Blackout:
                    _childGoingTo = null;
                    RefreshGuide();
                    if (_pullActive)                                    // 창으로 가던 아이를 돌려세웠다
                    {
                        _pullActive = false;
                        HouseSession.PullBlocked++;
                        NextPull();
                    }
                    if (prop == _breaker) { StartCoroutine(PowerRestored()); return; }
                    if (prop.Kind == HousePropKind.Door) PeekDoor(prop);
                    ShowWatcherAtWindowNear(child.Cell);                // 그것은 창을 옮겨 가며 아이를 본다
                    if (blackoutChildWait > 0f) child.ReturnToSeat(blackoutChildWait);   // 0이면 어둠 속에서 그 자리에 서 있다(다음 소리를 기다린다)
                    return;

                case HousePhase.After:
                    if (prop.Kind == HousePropKind.Door) { SetDoor(prop, true); return; }   // 열어 둔 채 서 있다
                    if (prop.Kind == HousePropKind.Trunk) { StartCoroutine(FoundTrunk()); return; }
                    child.ReturnToSeat(15f);                            // 다음 소리를 낼 시간을 준다
                    return;

                default:
                    if (prop.Kind == HousePropKind.Door) PeekDoor(prop);
                    child.ReturnToSeat(2f);
                    return;
            }
        }

        /// <summary>아이가 문을 열어 밖을 보고, 잠시 뒤 닫는다.</summary>
        void PeekDoor(HouseProp door)
        {
            SetDoor(door, true);
            Play(Clip("door", HouseAudio.Wind));
            StartCoroutine(CloseDoorWhenFree(door, 2f));
        }

        public void OnPlayerStepped(Cell c)
        {
            if (Phase == HousePhase.Outside && IsDoorCell(c))
            {
                Phase = HousePhase.Day3;                                 // 다시 집 안으로
                _stun = stunAfterReturn;
                ui.SetGoal(Day3Goal);
                if (IsOpen(_doorBack)) StartCoroutine(CloseDoorWhenFree(_doorBack, 2f));
                if (!IsOpen(_doorFront)) SetDoor(_doorFront, true);      // 송별불로 가는 문은 열려 있어야 한다
                return;
            }
            if (c != _exit) return;
            if (Phase == HousePhase.After)
            {
                var e = EndingRule.Decide(_twist, _lanternLit, _fireLit, true, false, false);
                if (e != Ending.None) StartCoroutine(PlayEnding(e));
                return;
            }
            if (Phase == HousePhase.Day3 || Phase == HousePhase.Outside) ui.Say("인사도 없이 갈 수는 없다.");
        }

        // ───────────────────────── 결말 (한 화면 문구) ─────────────────────────

        IEnumerator PlayEnding(Ending e)
        {
            if (Phase == HousePhase.Ending || e == Ending.None) yield break;
            Phase = HousePhase.Ending;
            child.StopWalk();
            watcher.StopWalk();
            ui.SetGoal("");
            if (e == Ending.Farewell || e == Ending.StolenFire)
                for (float t = 0f; t < 1.2f; t += Time.deltaTime) { SetAlpha(player, 1f - t / 1.2f, 0.8f); yield return null; }
            else yield return new WaitForSeconds(0.6f);
            SetDangerOff();
            ui.SetFireBar(0f, false);
            yield return ui.FadeBlack(1f, 1.2f);
            HouseSession.Seen.Add(e);
            string note = NightReport() + $"\n본 결말 {HouseSession.Seen.Count}/{(shortSlice ? 3 : 4)}";
            switch (e)
            {
                case Ending.Farewell: ui.ShowEnding("배웅", "이듬해 오봉, 그 집 현관에는 불이 둘 켜졌다.", note, 0); break;
                case Ending.StolenFire: ui.ShowEnding("빼앗은 불", shortSlice ? sliceEndStolen : "불은 하나였다.", note, 1); break;
                case Ending.GaveWay: ui.ShowEnding("남은 자리", shortSlice ? sliceEndGaveWay : "내년에도 불은 켜진다. 나를 위한 불은 아니다.", note, 2); break;
                case Ending.FireOut: ui.ShowEnding("꺼진 불", shortSlice ? sliceEndFireOut : "불이 꺼진 뒤, 그 집 현관에는 기다리는 이가 둘이 되었다.", note, 3); break;
            }
        }

        static readonly string[] CountWords = { "", "한", "두", "세", "네", "다섯", "여섯", "일곱", "여덟", "아홉", "열" };
        static string Times(int n) => (n >= 1 && n < CountWords.Length ? CountWords[n] : n.ToString()) + " 번";

        /// <summary>
        /// 결말 화면에 붙는 한 판의 기록(ADR 0011). 둘째 날에 내가 막은 노크는, 반전 뒤에 보면 아이의 진짜 부모를 돌려보낸 횟수다.
        /// </summary>
        /// <summary>
        /// 게임을 끝낸다. Unity 편집기의 Play 모드에서는 Application.Quit()이 아무 일도 하지 않아 "게임 끝내기"가 고장으로 보였다(12/13 제작자 확인).
        /// 편집기에서는 Play를 멈추고, 빌드에서는 프로그램을 닫는다.
        /// </summary>
        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        string NightReport()
        {
            int blocked = HouseSession.TotalBlocked, total = HouseSession.TotalBlocked + HouseSession.TotalOpened;
            if (total <= 0) return "";
            string head = shortSlice ? $"그 사람은 창밖에서 아이를 {Times(total)} 불렀다. " : $"그 사람은 문을 {Times(total)} 두드렸다. ";
            if (total == 1)                                              // "한 번 모두"처럼 어색해지지 않게(12/13 빌드 실행)
                return head + (blocked >= 1 ? "나는 그 한 번, 아이를 돌려세웠다." : shortSlice ? "아이는 그 부름을 따라 창으로 갔다." : "아이는 문을 열어 주었다.");
            if (blocked <= 0) return head + (shortSlice ? $"아이는 {Times(total)} 모두 창으로 갔다." : $"아이는 {Times(total)} 모두 문을 열어 주었다.");
            if (blocked >= total) return head + $"나는 {Times(total)} 모두, 아이를 돌려세웠다.";
            return head + $"나는 그중 {Times(blocked)}, 아이를 돌려세웠다.";
        }

        // ───────────────────────── 도우미 ─────────────────────────

        IEnumerator WalkChild(Cell goal)
        {
            bool done = false;
            child.ScriptedWalk(goal, () => done = true);
            while (!done) yield return null;
        }

        IEnumerator SayLinesAndWait(string[] lines)
        {
            if (lines == null || lines.Length == 0) yield break;
            bool closed = false;
            ui.SayLines(lines, () => closed = true);
            while (!closed) yield return null;
        }

        IEnumerator SayAndWait(string text)
        {
            bool closed = false;
            ui.Say(text, () => closed = true);
            while (!closed) yield return null;
        }

        void SetDoor(HouseProp door, bool open)
        {
            if (door == null) return;
            _doorOpen[door] = open;
            _map.SetBlocked(door.Cell, !open);
            door.SetVisualActive(!open);
            ui.SetMinimapCell(door.Cell, open ? MiniFloor : MiniDoor);
        }

        bool IsOpen(HouseProp door) => door != null && _doorOpen.TryGetValue(door, out var o) && o;

        bool IsDoorCell(Cell c) => (_doorFront != null && c == _doorFront.Cell) || (_doorBack != null && c == _doorBack.Cell);

        /// <summary>문 칸에 아무도 서 있지 않을 때 닫는다(서 있는 칸을 막으면 지도가 어긋난다).</summary>
        IEnumerator CloseDoorWhenFree(HouseProp door, float delay)
        {
            if (door == null) yield break;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            while (Occupied(door.Cell)) yield return null;
            SetDoor(door, false);
        }

        bool Occupied(Cell c) =>
            player.Cell == c || child.Cell == c || (watcher.gameObject.activeSelf && watcher.Cell == c);

        /// <summary>창·문 바로 바깥(마당 쪽) 칸.</summary>
        Cell OutsideOf(Cell c)
        {
            for (int i = 0; i < 4; i++)
            {
                var n = c + Dir4Util.Delta((Dir4)i);
                if (_map.TileAt(n) == ',' && _map.IsWalkable(n)) return n;
            }
            return _watcherWait;
        }

        void HideWatcher()
        {
            if (!watcher.gameObject.activeSelf) return;
            watcher.Leave();
            watcher.gameObject.SetActive(false);
        }

        IEnumerator FadeOutActor(HouseActor a, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime) { SetAlpha(a, 1f - t / duration, 1f); yield return null; }
            a.Leave();
            a.gameObject.SetActive(false);
        }

        void SetFire(bool lit)
        {
            _fireLit = lit;
            if (_fire == null) return;
            _fire.SetVisualActive(lit);
            _fire.SetLight(lit);
            if (lit) _fire.SetVisualScale(1f);
        }

        void SetLantern(bool lit)
        {
            _lanternLit = lit;
            if (_lantern == null) return;
            _lantern.SetVisualActive(lit);
            _lantern.SetLight(lit);
        }

        static void SetAlpha(Component root, float a, float max)
        {
            foreach (var r in root.GetComponentsInChildren<SpriteRenderer>())
            {
                var c = r.color; c.a = a * max; r.color = c;
            }
        }

        void Play(AudioClip clip)
        {
            if (sfx != null && clip != null) sfx.PlayOneShot(clip);
        }

        /// <summary>소리 나지 않는 물건을 살펴볼 때의 작은 "툭". 아이는 이 소리를 듣지 못한다(규칙과 무관한 손맛).</summary>
        void Tap()
        {
            if (sfx != null) sfx.PlayOneShot(Clip("tap", HouseAudio.Tap), tapVolume);
        }

        /// <summary>화면을 흔들고(amplitude 칸, seconds 초), pulse면 색 번짐을 한 번 준다.</summary>
        void Jolt(float amplitude, float seconds, bool pulse)
        {
            if (cam != null) cam.Shake(amplitude, seconds);
            if (pulse && post != null) post.Pulse();
        }

        // ───────────────────────── 소리 파일 대체·배경 음악 ─────────────────────────

        /// <summary>id에 맞는 소리 파일이 있으면 그 소리를, 없으면 fallback(코드로 만든 소리)을 쓴다.</summary>
        AudioClip Clip(string id, AudioClip fallback)
        {
            var c = sounds != null ? sounds.Get(id) : null;
            return c != null ? c : fallback;
        }

        /// <summary>
        /// 소리 물건의 소리. 종류 이름의 파일(clatter·ring·static·chime·water·knock) → 없으면 종류별 코드 생성 소리.
        /// 소품 id와 같은 이름의 파일이 있으면 그 물건만 그 소리를 쓴다(지금 계획에는 없다. docs/audio-plan.md 4절).
        /// </summary>
        AudioClip NoiseClip(HouseProp prop)
        {
            var byKind = Clip(prop.Noise.ToString().ToLowerInvariant(), HouseAudio.For(prop.Noise));
            return Clip(prop.Id, byKind);
        }

        /// <summary>
        /// 지금 단계에 틀 곡의 id(ADR 0014). 곡 파일이 없으면 조용하다. 컷신 중에는 하던 곡을 그대로 둔다.
        ///   bgm_title 타이틀 메뉴와 첫 서사 카드 / bgm_game 집 안(첫날~15일) / 쫓기는 동안은 곡 없이 심장 소리만
        ///   bgm_child 반전 뒤 아이가 상자 쪽으로 따라올 때 / bgm_end 등롱이 켜져 송별불 곁을 떠날 때와 결말
        /// </summary>
        string MusicIdFor()
        {
            switch (Phase)
            {
                case HousePhase.Prologue: return _titleMusic ? "bgm_title" : null;
                case HousePhase.Blackout: return musicDuringBlackout ? blackoutMusicId : null;
                case HousePhase.Day3:
                case HousePhase.Outside: return musicDuringChase ? "bgm_game" : null;
                case HousePhase.After: return _lanternLit ? "bgm_end" : _childCalled ? "bgm_child" : null;
                case HousePhase.Ending: return "bgm_end";
                case HousePhase.Cutscene: return _musicWanted;
                default: return houseMusicId;
            }
        }

        void UpdateMusic()
        {
            if (music == null) return;
            if (Phase != HousePhase.Cutscene) _musicWanted = MusicIdFor();
            float step = musicVolume * Time.unscaledDeltaTime / Mathf.Max(0.05f, musicFade);
            if (_hush > 0f)                                             // 조용한 순간(ADR 0030): 곡을 빠르게 줄이고 그동안 키우지 않는다
            {
                _hush -= Time.unscaledDeltaTime;
                music.volume = Mathf.MoveTowards(music.volume, 0f, step * 4f);
                return;
            }
            if (_musicWanted != _musicPlaying)
            {
                // 하던 곡을 줄인 뒤 바꾼다
                music.volume = Mathf.MoveTowards(music.volume, 0f, step);
                if (music.isPlaying && music.volume > 0f) return;
                music.Stop();
                _musicPlaying = _musicWanted;
                var clip = Clip(_musicPlaying, null);
                if (clip == null && _musicPlaying != null && (_musicPlaying == houseMusicId || _musicPlaying == blackoutMusicId))
                    clip = Clip("bgm_game", null);                      // 새 곡 파일이 아직 없으면 예전 집 안 곡(ADR 0030)
                music.clip = clip;
                music.loop = true;
                if (clip != null) music.Play();
                return;
            }
            if (music.clip != null) music.volume = Mathf.MoveTowards(music.volume, musicVolume, step);
        }
    }
}

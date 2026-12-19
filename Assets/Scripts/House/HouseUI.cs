using System;
using System.Collections;
using Majungbul.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Majungbul.House
{
    /// <summary>
    /// 쯔꾸르식 아래쪽 메시지 창, 두 갈래 선택창, 검은 화면 자막, 결말 화면, 목표 한 줄.
    /// Canvas는 실행 시 코드로 만든다. 대화·선택창은 Busy로 조작을 막는다. 시간 정지(timeScale 0)는 일시 정지(Esc)에만 쓰고, 이 화면의 연출은 unscaled 시간을 쓴다.
    /// 창을 연 키 입력은 닫기·확정에 재사용하지 않는다(키를 한 번 뗀 뒤부터 받는다).
    /// </summary>
    /// <summary>대사 창에 상반신을 띄울 사람. Auto는 문장 모양으로 고른다(HouseUI.Say).</summary>
    public enum HouseSpeaker { Auto, None, Player, Child, Watcher }

    public class HouseUI : MonoBehaviour
    {
        static readonly Color Ink = new Color(0.91f, 0.88f, 0.82f);           // 뼈색(ADR 0024)
        static readonly Color Dim = new Color(0.91f, 0.88f, 0.82f, 0.5f);
        static readonly Color Select = new Color(1f, 0.96f, 0.90f);           // 고른 항목 글자(빨간 막대 위의 흰 글자. ADR 0024)

        Font _font, _uiFont;

        /// <summary>글자를 픽셀 글꼴로 바꾼다(없으면 그대로). size가 0이면 uiFontSize. 11의 배수로 쓴다.</summary>
        Text Px(Text t, int size = 0)
        {
            if (_uiFont == null || t == null) return t;
            t.font = _uiFont;
            t.fontSize = size > 0 ? size : uiFontSize;
            return t;
        }
        [Header("글꼴·상반신 그림 (씬 빌더가 연결. 비어 있으면 OS 글꼴, 그림 없음)")]
        [SerializeField] Font fontAsset;
        [SerializeField] bool usePixelFont = false;     // 켜면 메뉴·안내에 픽셀 글꼴을 쓴다(ADR 0024의 모습). 12/13: 글꼴 둘이 섞여 어수선해 끔(ADR 0028)
        [SerializeField] Font uiFontAsset;              // 픽셀 글꼴(Galmuri11). 메뉴·목표·안내·이름처럼 "시스템이 말하는 글자"에 쓴다. 이야기 글(대사·독백)은 fontAsset(ADR 0024)
        [SerializeField] int uiFontSize = 22;           // 픽셀 글꼴 크기. 글꼴이 11픽셀 격자로 그려져 있어 11의 배수일 때 선이 고르다
        [SerializeField] Sprite portraitPlayer;
        [SerializeField] Sprite portraitChild;
        [SerializeField] Sprite portraitWatcher;
        [SerializeField] float portraitSize = 150f;      // 대사 창 왼쪽 상반신의 한 변(화면 기준 픽셀)
        Image _portrait, _choicePortrait, _photoPic;

        public Sprite PortraitWatcher => portraitWatcher;
        GameObject _msgBox, _choiceBox, _ending, _photo;
        Image _photoFace, _photoBody;
        GameObject _miniHolder;
        RawImage _mini;
        Texture2D _miniTex;
        readonly Image[] _dots = new Image[4];
        const float MiniScale = 5f;            // 지도 한 칸 = 화면 5px(1280×720 기준)
        GameObject _title, _pause;
        Image _titleBack;
        Text _pauseNote;
        string _fullText;
        float _typed;
        int _tickAt;
        AudioSource _uiSource;
        AudioClip _uiMove, _uiConfirm, _uiType;
        [SerializeField] float typeCharsPerSecond = 42f;   // 대사가 찍히는 빠르기(1초에 글자 수). 0이면 한 번에 다 보인다
        [SerializeField] int typeTickEvery = 3;            // 몇 글자마다 틱 소리를 낼지
        [SerializeField] float typeTickVolume = 0.22f;
        [SerializeField] float uiVolume = 0.6f;            // 메뉴 소리(옮기기·정하기·글자) 전체의 크기
        [SerializeField] float titleDrift = 0.06f;         // 타이틀 그림이 1분 동안 커지는 비율
        RectTransform _barTop, _barBottom;
        Text _barHint;
        bool _barOn;
        float _barK;
        [SerializeField] float letterboxHeight = 64f;   // 컷신 띠의 높이(1280×720 기준 픽셀)
        Text _titleName, _titleHint;
        Text[] _titleItems;
        [SerializeField] Font titleFontAsset;           // 제목·결말 이름에 쓰는 글꼴(씬 빌더가 Assets/Fonts/EastSeaDokdo-Regular.ttf를 연결. 없으면 UI 글꼴)
        [SerializeField] int titleFontSize = 118;
        [SerializeField] int endingTitleFontSize = 52;
        [SerializeField] Sprite windowSkin;             // 창틀 그림(9조각. 씬 빌더가 Assets/Art/UI/window.png를 연결. 없으면 단색 창)
        [SerializeField] Sprite keycapSkin;             // 키 모양(Assets/Art/UI/keycap.png)
        [Header("UI 한 벌 (씬 빌더가 Assets/Art/UI의 그림을 연결. 비어 있으면 단색 도형으로 나온다. tools/art/draw_ui.py)")]
        [SerializeField] Sprite bannerSkin;             // 양 끝이 흐려지는 띠(방 이름, 앞 칸 안내)
        [SerializeField] Sprite bannerLeftSkin;         // 왼쪽에 붉은 막대가 있는 띠(목표 창)
        [SerializeField] Sprite selectSkin;             // 메뉴에서 고른 항목 뒤의 막대
        [SerializeField] Sprite gaugeFrameSkin;
        [SerializeField] Sprite gaugeFillSkin;
        [SerializeField] Sprite cursorSprite;           // 메뉴 커서(마름모)
        [SerializeField] Sprite pipOnSprite;
        [SerializeField] Sprite pipOffSprite;
        [SerializeField] Sprite fireIcon;
        [SerializeField] Sprite arrowSprite;            // 화면 밖 목표를 가리키는 화살
        [SerializeField] Sprite moreSprite;             // 대사가 다 찍힌 뒤의 ▼
        [SerializeField] Sprite dividerSprite;          // 가름선
        [SerializeField] Sprite shadeSprite;            // 타이틀 왼쪽 그늘
        static readonly Color GoldText = new Color(0.84f, 0.29f, 0.20f);     // 불씨 빨강(이름·작은 제목·진행 수). ADR 0024에서 금색 → 빨강. 이름은 예전 그대로 둔다
        [SerializeField] Sprite titleLogo;              // 타이틀 로고 그림(tools/art/draw_logo.py). 있으면 제목 글자 대신 보인다(ADR 0021)
        [SerializeField] Sprite[] scareArt = new Sprite[0];    // 화면 가득 뜨는 그림(0 얼굴, 1 창밖의 형체, 2 뻗는 손). 없으면 얼굴은 대사 창 그림으로 대신한다
        [SerializeField] Sprite[] endingArt = new Sprite[0];   // 결말 그림(배웅·빼앗은 불·남은 자리·꺼진 불 순서. 없으면 검은 바탕)
        Image _endArt;
        [SerializeField] Sprite frameSkin;              // 선만 있는 틀(미니맵)
        const float MiniPad = 12f;                      // 미니맵 그림과 틀 사이
        GameObject _miniRoot, _roomBox, _pauseWin, _helpWin;
        CanvasGroup _roomGroup, _endGroup, _titleGroup;
        RectTransform _goalRoot;
        Vector2 _roomHome;
        Graphic _goalArrow;
        Image[] _pips;
        Image _msgMore, _fireFill, _choiceSel, _choiceCursor, _titleSel, _titleCursor, _pauseSel, _pauseCursor, _captionRule;
        Text _captionSub;
        Text[] _pauseItems;
        GameObject[] _pops;
        float[] _popT;
        float _titleSelY = 24f, _endShown = 1f;
        int _pauseIndex, _pauseAsk = -1;
        static Sprite s_skin;
        Transform _root;
        Image _flash, _scare, _cg;
        Coroutine _cgRoutine;
        bool _cgHidMini;
        GameObject _promptKey;
        // 남은 불을 보이는 초(ADR 0027)
        [SerializeField] float candleFull = 88f;        // 불이 가득일 때 초의 높이(화면 단위)
        [SerializeField] float candleMin = 16f;         // 불이 다 됐을 때 남는 높이
        [SerializeField] float goalShowSeconds = 4.5f;  // 할 일이 바뀐 뒤 위쪽 가운데에 떠 있는 시간(초)
        // 키 안내(오른쪽 아래, ADR 0029 6행): 키 모양 + 하는 일. 처음 필요한 순간에 잠깐 떴다가 사라진다
        const int KeyHintSlots = 3;
        Text _lastKeyText;
        CanvasGroup _keyHintGroup;
        RectTransform[] _keyHintCaps;
        Text[] _keyHintKeys, _keyHintUses;
        float _keyHintLeft, _keyHintShown;
        // 남은 불을 화면 아래 가장자리의 선으로 보인다(12/13 20시, 제작자가 시안 A로 바꿈). 끄면 왼쪽 아래의 초(ADR 0027)
        [SerializeField] bool fireLine = true;
        GameObject _emberRoot;
        RectTransform _emberFill, _emberTip;
        Image _emberFlame, _emberFillImage;
        Texture2D _glowTex;
        GameObject _candleRoot;
        RectTransform _candleWax, _candleGlow;
        RectTransform[] _goalRules;
        Image _candleFlame;
        Image[] _windowPips;
        Text _pauseGoal, _pauseGoalHint, _promptWave;
        float _fireFraction = 1f, _goalLeft;
        string _goalKey = "";
        bool _promptWaveOn;

        /// <summary>
        /// 실패까지의 진행(아이가 창에 닿은 횟수)을 불 막대 옆에 글로 남긴다(ADR 0026). 알림은 몇 초 뒤 사라지므로
        /// 놓쳐도 지금 상태를 읽을 수 있게 한다. 0번이면 아무것도 보이지 않는다.
        /// </summary>
        public void SetWindowCount(int reached, int failAt)
        {
            if (_windowPips == null) return;
            for (int i = 0; i < _windowPips.Length; i++)                     // 초 아래의 마름모: 닿은 만큼 붉게 찬다. 0번이면 보이지 않는다
            {
                bool on = reached > 0 && i < failAt;
                _windowPips[i].enabled = on;
                if (!on) continue;
                _windowPips[i].sprite = i < reached ? pipOnSprite : pipOffSprite;
                _windowPips[i].color = i < reached ? Accent : new Color(Ink.r, Ink.g, Ink.b, 0.5f);
            }
        }
        Text _endAltHint;
        float _hintLeft;
        Text _pauseChapter;
        readonly Text[] _helpLines = new Text[6];
        readonly Image[] _helpDots = new Image[6];
        readonly Image[] _legendSwatches = new Image[8];
        readonly Text[] _legendTexts = new Text[8];

        /// <summary>도움말 아래쪽의 지도 색 설명(최대 8칸). colors와 names는 같은 길이.</summary>
        public void SetMinimapLegend(Color[] colors, string[] names)
        {
            for (int i = 0; i < _legendSwatches.Length; i++)
            {
                bool on = colors != null && names != null && i < colors.Length && i < names.Length;
                if (_legendSwatches[i] == null) continue;
                _legendSwatches[i].gameObject.SetActive(on);
                _legendTexts[i].text = on ? names[i] : "";
                if (on) _legendSwatches[i].color = new Color(colors[i].r, colors[i].g, colors[i].b, 1f);
            }
        }
        float _flashA, _flashFade = 1f, _scareLeft;
        const string AccentHex = "#D64A33";                                  // Accent와 같은 색(글 안에서 색을 나눌 때)
        static readonly Color Accent = new Color(0.84f, 0.29f, 0.20f);       // 불씨 빨강(강조는 이 색 하나. ADR 0024)
        GameObject _goalBox, _promptBox;
        CanvasGroup _goalGroup;
        Text _goalHint, _pipText, _nameText, _msgArrow;
        string _goalTitle = "";
        bool _hudOn = true, _arrowOn;
        bool _clean;                    // 녹화용(HouseTrailerRecorder의 F11): 글·지도·불씨 선·대사 창을 화면에서만 감춘다. 진행·입력은 그대로다
        float _goalShown, _goalFlash;
        Vector2 _arrowDir;
        [SerializeField] Sprite titleArt;               // 타이틀 배경 그림(씬 빌더가 Assets/Art/UI/title.png를 연결. 없으면 검은 바탕)
        Text _promptText, _msgText, _goalText, _captionText, _choiceQuote, _endTitle, _endLine, _endNote;
        Image[] _dangerEdges;
        RectTransform _fireBar, _holdBar;
        GameObject _fireBarRoot, _holdBarRoot;
        GameObject _intro;
        Text _roomText, _noteText;
        GameObject _noteBox;
        CanvasGroup _noteGroup;
        Vector2 _noteHome;
        Coroutine _noteRoutine;
        Coroutine _roomRoutine;
        Text _introText, _introHint;
        Text[] _choiceItems = new Text[2];
        Image _black;
        Image _dim;                    // 정전 때 장면만 어둡게(글·창은 그 위에 그린다)

        bool _armed;
        int _choice;
        Action _onClose;
        Action<int> _onPick;
        int _closedFrame = -1;

        public bool MessageOpen => _msgBox != null && _msgBox.activeSelf;
        public bool ChoiceOpen => _choiceBox != null && _choiceBox.activeSelf;
        /// <summary>창이 열려 있거나 이번 프레임에 닫혔으면 true(닫는 키가 조사로 이어지지 않게).</summary>
        public bool Busy => MessageOpen || ChoiceOpen || Time.frameCount == _closedFrame;

        void Awake()
        {
            _uiFont = usePixelFont ? uiFontAsset : null;                    // ADR 0028: 글꼴을 본문 글꼴 하나로 통일한다
            _font = fontAsset;
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Arial" }, 32);
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
            ApplyPixelFont();
        }

        /// <summary>시스템 글자(방 이름·알림·앞 칸 안내·이름·선택지·메뉴)를 픽셀 글꼴로 바꾼다(ADR 0024). 대사·독백·도움말 문장은 본문 글꼴 그대로.</summary>
        void ApplyPixelFont()
        {
            Px(_roomText); Px(_noteText); Px(_promptText); Px(_nameText);
            foreach (var t in _choiceItems) Px(t);
            foreach (var t in _titleItems) Px(t);
            foreach (var t in _pauseItems) Px(t);
        }

        void Build()
        {
            s_skin = windowSkin;
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;
            _root = root;

            // 정전용 어둠. 가장 먼저 만들어 목표 줄·안내·메시지 창보다 아래에 그려지게 한다.
            var dimGo = Node(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _dim = dimGo.AddComponent<Image>();
            _dim.color = new Color(0f, 0f, 0.02f, 0f);
            _dim.raycastTarget = false;

            // 그것이 가까울 때 화면 가장자리를 어둡게 한다(ADR 0011). 가운데는 비우고 네 변만 칠한다.
            _dangerEdges = new Image[4];
            Vector2[] eMin = { new Vector2(0, 0), new Vector2(0, 0.86f), new Vector2(0, 0), new Vector2(0.9f, 0) };
            Vector2[] eMax = { new Vector2(1, 0.14f), new Vector2(1, 1), new Vector2(0.1f, 1), new Vector2(1, 1) };
            for (int i = 0; i < 4; i++)
            {
                _dangerEdges[i] = Node(root, eMin[i], eMax[i], Vector2.zero, Vector2.zero).AddComponent<Image>();
                _dangerEdges[i].color = new Color(0.16f, 0f, 0.01f, 0f);
                _dangerEdges[i].raycastTarget = false;
            }

            // 컷신용 위아래 검은 띠. 켜면 미끄러져 들어오고 끄면 나간다. 아래 띠 오른쪽에 안내 글(건너뛰기)을 둔다.
            _barTop = (RectTransform)Node(root, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero).transform;
            _barTop.gameObject.AddComponent<Image>().color = Color.black;
            _barBottom = (RectTransform)Node(root, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, Vector2.zero).transform;
            _barBottom.gameObject.AddComponent<Image>().color = Color.black;
            _barHint = Label(_barBottom, "", 14, TextAnchor.MiddleRight, Dim, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-28, 0));

            // 송별불 남은 시간(목표 창 아래)과 누르고 있기 진행(앞 칸 안내 위)
            if (fireLine) BuildEmberLine(root); else BuildCandle(root);     // 남은 불: 아래 가장자리의 불씨 선(기본) 또는 왼쪽 아래의 초
            BuildKeyHint(root);                                               // 남은 불: 왼쪽 아래의 초(ADR 0027). 막대는 쓰지 않는다
            _holdBar = Gauge(root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-100, 74), new Vector2(100, 94), new Color(0.93f, 0.90f, 0.80f), null, null, out _holdBarRoot);

            // 목표(ADR 0027): 늘 떠 있지 않는다. 할 일이 바뀐 순간에만 위쪽 가운데에 자막처럼 떴다가 사라진다. 다시 보려면 일시 정지 창
            var goalRoot = Node(root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            _goalRoot = (RectTransform)goalRoot.transform;
            _goalGroup = goalRoot.AddComponent<CanvasGroup>();
            _goalGroup.alpha = 0f;
            _goalBox = Node(goalRoot.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-500, -92), new Vector2(500, -52));   // 알림과 같은 자리(둘은 함께 뜨지 않는다. ADR 0029). 12/13 20시: 30만큼 위로
            _pips = new Image[0];
            _goalText = Label(_goalBox.transform, "", 23, TextAnchor.MiddleCenter, Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _goalText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _goalRules = new RectTransform[2];                               // 글 양옆의 짧은 붉은 선
            for (int i = 0; i < 2; i++)
            {
                var rule = Node(_goalBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-19, 0), new Vector2(19, 1)).AddComponent<Image>();
                rule.color = new Color(Accent.r, Accent.g, Accent.b, 0.9f);
                rule.raycastTarget = false;
                _goalRules[i] = (RectTransform)rule.transform;
            }
            _goalHint = Label(goalRoot.transform, "", 15, TextAnchor.UpperCenter, new Color(Ink.r, Ink.g, Ink.b, 0.62f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-500, -124), new Vector2(500, -98));
            // 목표가 화면 밖일 때 그쪽을 가리키는 화살
            if (arrowSprite != null) _goalArrow = Icon(root, arrowSprite, new Vector2(0.5f, 0.5f), Vector2.zero);
            else _goalArrow = Label(root, "▲", 30, TextAnchor.MiddleCenter, Accent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24, -24), new Vector2(24, 24));
            _goalArrow.enabled = false;
            // 방 이름(들어설 때 잠깐 뜨는 띠, 위쪽 가운데)
            // ADR 0029: 위쪽 가운데에는 한 번에 글 하나만 둔다. 방 이름은 왼쪽 위로 옮기고 띠를 뺀다
            _roomBox = Node(root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -58), new Vector2(328, -22));
            _roomHome = ((RectTransform)_roomBox.transform).anchoredPosition;
            _roomGroup = _roomBox.AddComponent<CanvasGroup>();
            _roomGroup.alpha = 0f;
            _roomText = Label(_roomBox.transform, "", 18, TextAnchor.MiddleLeft, new Color(Ink.r, Ink.g, Ink.b, 0.75f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // 알림 한 줄(방 이름 띠 아래): 소리를 냈을 때 아이가 들었는지 같은 결과를 잠깐 알려 준다(ADR 0020)
            _noteBox = Skinned(root, bannerSkin, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -93), new Vector2(200, -51)).gameObject;
            _noteBox.GetComponent<Image>().enabled = false;                 // ADR 0029: 띠 없이 글자만(목표 글과 같은 모습)
            _noteHome = ((RectTransform)_noteBox.transform).anchoredPosition;
            _noteGroup = _noteBox.AddComponent<CanvasGroup>();
            _noteGroup.alpha = 0f;
            _noteText = Label(_noteBox.transform, "", 17, TextAnchor.MiddleCenter, Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _noteText.horizontalOverflow = HorizontalWrapMode.Overflow;
            // 조작 안내는 화면에 늘 띄우지 않는다. 도움말(타이틀·일시 정지)에 있다(제작자 지적, 12/1)

            // 사진 클로즈업(반전 장면). 회색 박스 단계라 액자·인물을 사각형으로 그린다.
            _photo = Node(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-130, -110), new Vector2(130, 230));
            _photo.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.07f, 1f);
            var paper = Node(_photo.transform, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18));
            paper.AddComponent<Image>().color = new Color(0.78f, 0.74f, 0.66f, 1f);
            var shoulders = Node(paper.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-70, 0), new Vector2(70, 110));
            _photoBody = shoulders.AddComponent<Image>();
            var face = Node(paper.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-45, 115), new Vector2(45, 215));
            _photoFace = face.AddComponent<Image>();
            var pic = Node(paper.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);   // 사진 그림(있을 때만 보인다)
            _photoPic = pic.AddComponent<Image>();
            _photoPic.preserveAspect = true;
            _photoPic.raycastTarget = false;
            pic.SetActive(false);
            _photo.SetActive(false);

            // 미니맵(오른쪽 위): 어두운 바탕 → 지도 그림 → 틀. 크기는 BuildMinimap에서 정한다. 검은 화면·결말보다 먼저 만들어 그 아래에 그려지게 한다.
            _miniRoot = Node(root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(-20, -20));
            var miniBack = Node(_miniRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
            miniBack.color = new Color(0.05f, 0.035f, 0.04f, 0.82f);
            miniBack.raycastTarget = false;
            _miniHolder = Node(_miniRoot.transform, Vector2.zero, Vector2.one, new Vector2(MiniPad, MiniPad), new Vector2(-MiniPad, -MiniPad));
            _mini = _miniHolder.AddComponent<RawImage>();
            _mini.color = new Color(1f, 1f, 1f, 0.95f);
            _mini.raycastTarget = false;
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i] = Node(_miniHolder.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).AddComponent<Image>();
                _dots[i].raycastTarget = false;
                _dots[i].gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
                _dots[i].gameObject.SetActive(false);
            }
            Skinned(_miniRoot.transform, frameSkin, Vector2.zero, Vector2.one, new Vector2(-6, -6), new Vector2(6, 6), false);   // 금색 가는 선 틀
            _miniRoot.SetActive(false);

            // 앞 칸 안내(E로 할 수 있는 일): 아래 가운데의 띠. 너비는 글 길이에 맞춘다(SetPrompt)
            _promptBox = Skinned(root, bannerSkin, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 22), new Vector2(150, 70)).gameObject;
            _promptKey = Keycap(_promptBox.transform, new Vector2(0, 0.5f), new Vector2(72, 0), "E");
            _promptText = Label(_promptBox.transform, "", 18, TextAnchor.MiddleLeft, Ink, Vector2.zero, Vector2.one, new Vector2(98, 0), new Vector2(-12, 0));
            _promptWave = Label(_promptBox.transform, ")))", 18, TextAnchor.MiddleLeft, Accent, Vector2.zero, Vector2.one, new Vector2(98, 0), new Vector2(40, 0));
            _promptWave.horizontalOverflow = HorizontalWrapMode.Overflow;
            _promptWave.enabled = false;
            _promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _promptBox.SetActive(false);

            // 메시지 창
            _msgBox = Panel(root, new Vector2(0.08f, 0), new Vector2(0.92f, 0), new Vector2(0, 24), new Vector2(0, 178));
            _msgText = Label(_msgBox.transform, "", 24, TextAnchor.UpperLeft, Ink, Vector2.zero, Vector2.one, new Vector2(30, 20), new Vector2(-30, -24));
            _msgText.lineSpacing = 1.15f;
            _msgArrow = Label(_msgBox.transform, "▼", 16, TextAnchor.LowerRight, Accent, Vector2.zero, Vector2.one, new Vector2(0, 14), new Vector2(-20, 0));
            if (moreSprite != null)
            {
                _msgArrow.text = "";
                _msgMore = Icon(_msgBox.transform, moreSprite, new Vector2(1, 0), new Vector2(-34, 24));
            }
            // 말하는 이의 이름: 창 안 첫 줄에 강조색 작은 글씨로(이름이 없으면 대사가 그 자리까지 올라온다)
            _nameText = Label(_msgBox.transform, "", 17, TextAnchor.UpperLeft, GoldText, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -44), new Vector2(-30, -18));
            _portrait = Portrait(_msgBox.transform);
            _msgBox.SetActive(false);

            // 선택창: 고른 항목 뒤에 막대가 깔리고 왼쪽에 커서가 선다
            _choiceBox = Panel(root, new Vector2(0.08f, 0), new Vector2(0.92f, 0), new Vector2(0, 24), new Vector2(0, 196));
            _choiceQuote = Label(_choiceBox.transform, "", 24, TextAnchor.UpperLeft, Ink, Vector2.zero, Vector2.one, new Vector2(30, 20), new Vector2(-30, -24));
            _choiceSel = Skinned(_choiceBox.transform, selectSkin, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            if (selectSkin == null) _choiceSel.color = new Color(Accent.r, Accent.g, Accent.b, 0.25f);
            _choiceCursor = Icon(_choiceBox.transform, cursorSprite, Vector2.zero, Vector2.zero);
            for (int i = 0; i < 2; i++)
                _choiceItems[i] = Label(_choiceBox.transform, "", 23, TextAnchor.MiddleLeft, Ink,
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(72, 66 - i * 40), new Vector2(-28, 102 - i * 40));
            _choicePortrait = Portrait(_choiceBox.transform, true);    // 선택 항목이 왼쪽에 있어 오른쪽에 둔다
            _choiceBox.SetActive(false);

            // 검은 화면 + 자막
            var blackGo = Node(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _black = blackGo.AddComponent<Image>();
            _black.color = new Color(0, 0, 0, 0);
            _black.raycastTarget = false;
            // 날짜 카드: 붓글씨 제목 / 가름선 / 작은 부제
            _captionText = Label(blackGo.transform, "", 34, TextAnchor.MiddleCenter, new Color(Ink.r, Ink.g, Ink.b, 0f),
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 4), new Vector2(0, 124));
            _captionText.fontSize = 54;                                    // 본문 글꼴 그대로 크게(제목 글꼴은 타이틀에서만 쓴다, ADR 0021)
            _captionRule = Icon(blackGo.transform, dividerSprite, new Vector2(0.5f, 0.5f), new Vector2(0, -6));
            _captionRule.color = new Color(1f, 1f, 1f, 0f);
            _captionSub = Label(blackGo.transform, "", 18, TextAnchor.MiddleCenter, new Color(GoldText.r, GoldText.g, GoldText.b, 0f),
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -58), new Vector2(0, -24));

            // 시작 전 서사 카드(검은 화면 위, 줄 단위로 나타남)
            _intro = Node(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _introText = Label(_intro.transform, "", 24, TextAnchor.MiddleLeft, Ink,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-440, -200), new Vector2(440, 200));
            _introHint = Label(_intro.transform, "", 14, TextAnchor.LowerRight, Dim,
                Vector2.zero, Vector2.one, new Vector2(0, 28), new Vector2(-36, 0));
            _intro.SetActive(false);

            // 타이틀(검은 화면 위): 배경 그림, 왼쪽 그늘 위에 제목·가름선·메뉴(처음부터·이어서·도움말)
            _title = Node(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _titleBack = Node(_title.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
            _title.AddComponent<Image>().color = Color.black;              // 그림 뒤의 검은 바탕(그림이 커질 때 가장자리가 비지 않게)
            _titleBack.color = titleArt != null ? Color.white : Color.black;
            _titleBack.sprite = titleArt;
            var shade = Node(_title.transform, new Vector2(0, 0), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero).AddComponent<Image>();
            shade.raycastTarget = false;
            if (shadeSprite != null) { shade.sprite = shadeSprite; shade.color = new Color(1f, 1f, 1f, titleArt != null ? 0.7f : 0f); }
            else shade.color = new Color(0f, 0f, 0f, titleArt != null ? 0.12f : 0f);
            var titleUi = Node(_title.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);   // 글과 메뉴는 그림보다 조금 늦게 나타난다
            _titleGroup = titleUi.AddComponent<CanvasGroup>();
            _titleName = Label(titleUi.transform, "", 76, TextAnchor.MiddleLeft, Ink, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(96, 110), new Vector2(0, 240));
            if (titleFontAsset != null)                                    // 제목 글꼴(붓글씨)이 있으면 제목에만 쓴다
            {
                _titleName.font = titleFontAsset;
                _titleName.fontSize = titleFontSize;
                _titleName.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            if (titleLogo != null)                                         // 로고 그림이 있으면 글자와 가름선 대신 그림을 쓴다(그림에 가는 선이 들어 있다)
            {
                var logo = Node(titleUi.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(88, 84),
                    new Vector2(88 + titleLogo.rect.width, 84 + titleLogo.rect.height)).AddComponent<Image>();
                logo.sprite = titleLogo;
                logo.raycastTarget = false;
                _titleName.enabled = false;
            }
            else Icon(titleUi.transform, dividerSprite, new Vector2(0, 0.5f), new Vector2(236, 88));
            _titleSel = Skinned(titleUi.transform, selectSkin, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(96, 24), new Vector2(436, 64));
            if (selectSkin == null) _titleSel.color = new Color(Accent.r, Accent.g, Accent.b, 0.25f);
            _titleCursor = Icon(titleUi.transform, cursorSprite, new Vector2(0, 0.5f), new Vector2(74, 44));
            _titleItems = new Text[3];
            for (int i = 0; i < _titleItems.Length; i++)
                _titleItems[i] = Label(titleUi.transform, "", 25, TextAnchor.MiddleLeft, Ink,
                    new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(124, 24 - i * 48), new Vector2(0, 64 - i * 48));   // 그림 왼쪽 아래의 형체(화면 y 440 아래)와 겹치지 않는 높이
            Keycap(titleUi.transform, new Vector2(0, 0), new Vector2(113, 53), "E");
            _titleHint = Label(titleUi.transform, "", 15, TextAnchor.MiddleLeft, Dim, new Vector2(0, 0), new Vector2(0.6f, 0), new Vector2(138, 36), new Vector2(0, 70));
            _title.SetActive(false);

            // 결말: 붓글씨 이름 / 가름선 / 한 줄 / 그 밤의 기록. 검은 바탕째로 서서히 나타난다
            _ending = Node(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _ending.AddComponent<Image>().color = Color.black;
            _endGroup = _ending.AddComponent<CanvasGroup>();
            _endArt = Node(_ending.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();   // 결말 그림(글이 읽히도록 어둡게 깐다)
            _endArt.raycastTarget = false;
            _endArt.color = new Color(0.9f, 0.9f, 0.92f, 1f);
            _endArt.enabled = false;
            var endShade = Node(_ending.transform, new Vector2(0, 0), new Vector2(0.55f, 1), Vector2.zero, Vector2.zero).AddComponent<Image>();   // 글이 놓이는 왼쪽을 어둡게
            endShade.raycastTarget = false;
            endShade.sprite = shadeSprite;
            endShade.color = shadeSprite != null ? new Color(1f, 1f, 1f, 0.75f) : new Color(0f, 0f, 0f, 0f);
            // 글은 왼쪽에 모은다(결말 그림은 오른쪽에 집과 인물이 있고 왼쪽이 어둡다)
            _endTitle = Label(_ending.transform, "", 44, TextAnchor.MiddleLeft, Ink, new Vector2(0, 0.5f), new Vector2(0.6f, 0.5f), new Vector2(96, 120), new Vector2(0, 220));
            _endTitle.fontSize = endingTitleFontSize;
            Icon(_ending.transform, dividerSprite, new Vector2(0, 0.5f), new Vector2(236, 104));
            // ADR 0028: 결말 글을 한 문장에서 여러 줄로 늘렸다. 제목을 위로 올리고 글 자리를 넓힌다(19포인트, 여덟 줄 안팎)
            _endLine = Label(_ending.transform, "", 19, TextAnchor.UpperLeft, Ink, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(98, -170), new Vector2(0, 84));
            _endLine.lineSpacing = 1.2f;
            _endLine.verticalOverflow = VerticalWrapMode.Overflow;
            _endNote = Label(_ending.transform, "", 15, TextAnchor.UpperLeft, Dim, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(98, -270), new Vector2(0, -190));
            _endNote.lineSpacing = 1.25f;
            // 결말의 안내도 다른 화면과 같은 키 모양으로(ADR 0026). 한 판짜리에서는 "처음부터"를 보이지 않는다(SetCompactMenus)
            Keycap(_ending.transform, new Vector2(0, 0), new Vector2(113, 56), "R");
            Label(_ending.transform, "다시 하기", 15, TextAnchor.MiddleLeft, Dim, new Vector2(0, 0), new Vector2(0, 0), new Vector2(139, 40), new Vector2(300, 72));
            _endAltHint = Label(_ending.transform, "Shift+R  처음부터", 15, TextAnchor.MiddleLeft, new Color(Dim.r, Dim.g, Dim.b, 0.35f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(250, 40), new Vector2(520, 72));
            _ending.SetActive(false);

            // 일시 정지(맨 위): 화면을 어둡게 하고 가운데 창에 메뉴를 띄운다. 입력은 PauseTick이 받는다
            _pause = Node(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _pause.AddComponent<Image>().color = new Color(0f, 0f, 0.01f, 0.86f);   // 뒤의 게임 화면이 비쳐 어수선하지 않게 더 어둡게(ADR 0028)
            _pauseGoal = Label(_pause.transform, "", 18, TextAnchor.MiddleCenter, new Color(Ink.r, Ink.g, Ink.b, 0.8f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-500, -84), new Vector2(500, -48));
            _pauseGoalHint = Label(_pause.transform, "", 15, TextAnchor.UpperCenter, new Color(Ink.r, Ink.g, Ink.b, 0.6f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-500, -116), new Vector2(500, -90));
            _pauseWin = Panel(_pause.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220, -240), new Vector2(220, 240));
            var pauseTitle = Px(Label(_pauseWin.transform, "잠시 멈춤", 24, TextAnchor.MiddleCenter, new Color(Ink.r, Ink.g, Ink.b, 0.85f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -96), new Vector2(0, -22)), 33);
            _pauseChapter = Label(_pauseWin.transform, "", 14, TextAnchor.MiddleCenter, new Color(GoldText.r, GoldText.g, GoldText.b, 0.8f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 62), new Vector2(0, 86));   // 지금 밤(창 아래쪽)
            Icon(_pauseWin.transform, dividerSprite, new Vector2(0.5f, 1), new Vector2(0, -104));
            _pauseSel = Skinned(_pauseWin.transform, selectSkin, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
            if (selectSkin == null) _pauseSel.color = new Color(Accent.r, Accent.g, Accent.b, 0.25f);
            _pauseCursor = Icon(_pauseWin.transform, cursorSprite, new Vector2(0, 1), Vector2.zero);
            _pauseItems = new Text[PauseLabels.Length];
            for (int i = 0; i < _pauseItems.Length; i++)
                _pauseItems[i] = Label(_pauseWin.transform, PauseLabels[i], 23, TextAnchor.MiddleLeft, Ink,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -166 - i * 44), new Vector2(-30, -130 - i * 44));
            _pauseNote = Label(_pauseWin.transform, "", 15, TextAnchor.MiddleCenter, Accent, new Vector2(0, 0), new Vector2(1, 0), new Vector2(24, 20), new Vector2(-24, 60));
            _pause.SetActive(false);

            // 도움말 창(타이틀과 일시 정지가 함께 쓴다): 키 모양과 설명 줄, 아래에 규칙 몇 줄
            // ADR 0021: 왼쪽에 조작, 오른쪽에 이 집의 규칙(한 줄에 하나씩). 가운데 가는 선으로 나눈다
            _helpWin = Panel(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-450, -310), new Vector2(450, 310));   // 12/13: 아래에 지도 색 설명을 넣으려고 높이를 500 → 620
            // 창 뒤를 어둡게 덮는다(타이틀에서 열면 로고·메뉴가 창에 비쳐 보였다. 12/4 Unity에서 확인)
            var helpShade = Node(_helpWin.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-2000, -2000), new Vector2(2000, 2000)).AddComponent<Image>();
            helpShade.color = new Color(0f, 0f, 0.01f, 0.8f);
            helpShade.raycastTarget = false;
            helpShade.transform.SetAsFirstSibling();
            Px(Label(_helpWin.transform, Spaced("도움말"), 26, TextAnchor.MiddleCenter, Ink, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -72), new Vector2(0, -26)), 33);
            Icon(_helpWin.transform, dividerSprite, new Vector2(0.5f, 1), new Vector2(0, -84));
            Px(Label(_helpWin.transform, Spaced("조작"), 15, TextAnchor.MiddleLeft, GoldText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -134), new Vector2(340, -108)), 22);
            string[] keys = { "방향키", "Shift", "E", "M", "Esc" };
            string[] uses = { "움직이기 (W A S D)", "달리기", "살펴보기 · 정하기 · 꾹 누르기", "지도 켜고 끄기", "잠시 멈춤 · 저장" };
            for (int i = 0; i < keys.Length; i++)
            {
                Keycap(_helpWin.transform, new Vector2(0, 1), new Vector2(104, -168 - i * 46), keys[i]);
                Label(_helpWin.transform, uses[i], 17, TextAnchor.MiddleLeft, Ink, new Vector2(0, 1), new Vector2(0, 1), new Vector2(158, -186 - i * 46), new Vector2(390, -150 - i * 46));
            }
            var helpRule = Node(_helpWin.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(404, -404), new Vector2(405, -112)).AddComponent<Image>();
            helpRule.color = new Color(GoldText.r, GoldText.g, GoldText.b, 0.28f);
            helpRule.raycastTarget = false;
            Px(Label(_helpWin.transform, Spaced("이 집의 규칙"), 15, TextAnchor.MiddleLeft, GoldText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(440, -134), new Vector2(860, -108)), 22);
            for (int i = 0; i < _helpLines.Length; i++)
            {
                _helpDots[i] = Icon(_helpWin.transform, cursorSprite, new Vector2(0, 1), new Vector2(448, -164 - i * 44), 0.7f);
                _helpLines[i] = Label(_helpWin.transform, "", 16, TextAnchor.UpperLeft, new Color(Ink.r, Ink.g, Ink.b, 0.86f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(468, -194 - i * 44), new Vector2(860, -152 - i * 44));
                _helpLines[i].lineSpacing = 1.15f;
            }
            // 지도(M) 색 설명: 칸 하나 + 뜻. 색과 글은 HouseFlow가 SetMinimapLegend로 넣는다(미니맵 색과 한곳에서 맞춘다)
            var legendRule = Node(_helpWin.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(64, -432), new Vector2(-64, -431)).AddComponent<Image>();
            legendRule.color = new Color(GoldText.r, GoldText.g, GoldText.b, 0.28f);
            legendRule.raycastTarget = false;
            Px(Label(_helpWin.transform, Spaced("지도 (M)"), 15, TextAnchor.MiddleLeft, GoldText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -472), new Vector2(400, -446)), 22);
            for (int i = 0; i < _legendSwatches.Length; i++)
            {
                float x = 64 + (i % 4) * 196, y = -508 - (i / 4) * 38;
                var sw = Node(_helpWin.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 7), new Vector2(x + 14, y + 7)).AddComponent<Image>();
                sw.raycastTarget = false;
                _legendSwatches[i] = sw;
                _legendTexts[i] = Label(_helpWin.transform, "", 15, TextAnchor.MiddleLeft, new Color(Ink.r, Ink.g, Ink.b, 0.86f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + 24, y - 14), new Vector2(x + 190, y + 14));
                sw.gameObject.SetActive(false);
            }
            Keycap(_helpWin.transform, new Vector2(1, 0), new Vector2(-142, 38), "E");
            Label(_helpWin.transform, "돌아가기", 15, TextAnchor.MiddleLeft, Dim, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-118, 22), new Vector2(-24, 54));
            _helpWin.SetActive(false);

            // 열릴 때 세로로 펼쳐지는 창들
            _pops = new[] { _msgBox, _choiceBox, _promptBox, _pauseWin, _helpWin };
            _popT = new float[_pops.Length];
            RefreshPause();
        }

        static readonly string[] PauseLabels = { "계속하기", "저장하기", "이 밤부터 다시", "처음부터", "도움말", "게임 끝내기" };
        static readonly string[] PauseAsk = { "", "", "한 번 더 누르면 이 밤의 처음으로 돌아간다", "한 번 더 누르면 타이틀로 돌아간다", "", "한 번 더 누르면 게임을 끝낸다" };

        /// <summary>일시 정지 메뉴에서 정한 일. HouseFlow가 받아 실행한다.</summary>
        public enum PauseAction { None, Resume, Save, RestartNight, RestartAll, Quit }

        // 줄인 메뉴(ADR 0025): 밤이 하나뿐인 한 판짜리에서는 이어서·저장하기·처음부터가 뜻이 없어 뺀다.
        // _pauseMap[k] = 화면의 k번째 줄에 놓이는 항목 번호(PauseLabels 기준)
        bool _compact;
        int[] _pauseMap = { 0, 1, 2, 3, 4, 5 };

        /// <summary>메뉴를 줄인다. 타이틀은 "시작하기 · 도움말", 일시 정지는 "계속하기 · 다시 하기 · 도움말 · 게임 끝내기".</summary>
        public void SetCompactMenus(bool on)
        {
            _compact = on;
            if (_endAltHint != null) _endAltHint.text = on ? "" : "Shift+R  처음부터";
            if (_pauseChapter != null) _pauseChapter.enabled = !on;      // 밤이 하나뿐이면 날짜 줄은 뜻이 없다(ADR 0028)
            _pauseMap = on ? new[] { 0, 2, 4, 5 } : new[] { 0, 1, 2, 3, 4, 5 };
            if (_pauseItems == null) return;
            for (int k = 0; k < _pauseItems.Length; k++)
                _pauseItems[k].text = k < _pauseMap.Length ? PauseLabel(_pauseMap[k]) : "";
            var win = (RectTransform)_pauseWin.transform;                // 줄 수에 맞춰 창 높이를 줄인다(위아래로 44씩)
            float half = on ? 196f : 240f;
            win.offsetMin = new Vector2(win.offsetMin.x, -half);
            win.offsetMax = new Vector2(win.offsetMax.x, half);
        }

        string PauseLabel(int item) => _compact && item == 2 ? "다시 하기" : PauseLabels[item];
        string PauseAskText(int item) => _compact && item == 2 ? "한 번 더 누르면 처음부터 다시 한다" : PauseAsk[item];

        /// <summary>
        /// 일시 정지 메뉴의 입력을 한 프레임 처리한다(일시 정지 중 HouseFlow가 매 프레임 부른다).
        /// ↑↓로 고르고 E/Space/Enter로 정한다. Esc는 계속하기. 되돌릴 수 없는 항목(다시 하기·끝내기)은 한 번 더 눌러야 실행된다.
        /// 도움말은 창을 열었다 닫을 뿐 메뉴에 머문다.
        /// </summary>
        public PauseAction PauseTick()
        {
            var kb = Keyboard.current;
            if (kb == null || _pause == null || !_pause.activeSelf) return PauseAction.None;
            bool confirm = kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            bool esc = kb.escapeKey.wasPressedThisFrame;
            if (_helpWin.activeSelf)
            {
                if (confirm || esc) { _helpWin.SetActive(false); _pauseWin.SetActive(true); PlayUi(_uiMove, 0.7f); }
                return PauseAction.None;
            }
            if (esc) return PauseAction.Resume;
            int move = (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ? 1 : 0)
                     - (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame ? 1 : 0);
            if (move != 0)
            {
                _pauseIndex = (_pauseIndex + move + _pauseMap.Length) % _pauseMap.Length;
                _pauseAsk = -1;
                _pauseNote.text = "";
                PlayUi(_uiMove, 0.7f);
                RefreshPause();
            }
            if (!confirm) return PauseAction.None;
            PlayUi(_uiConfirm, 0.9f);
            int item = _pauseMap[_pauseIndex];                          // 화면의 줄 → 항목 번호
            switch (item)
            {
                case 0: return PauseAction.Resume;
                case 1: return PauseAction.Save;
                case 4: _pauseWin.SetActive(false); _helpWin.SetActive(true); return PauseAction.None;
                default:
                    if (_pauseAsk != item)
                    {
                        _pauseAsk = item;
                        _pauseNote.text = PauseAskText(item);
                        return PauseAction.None;
                    }
                    return item == 2 ? PauseAction.RestartNight : item == 3 ? PauseAction.RestartAll : PauseAction.Quit;
            }
        }

        void RefreshPause()
        {
            for (int i = 0; i < _pauseItems.Length; i++) _pauseItems[i].color = i == _pauseIndex ? Ink : Dim;
            float y = -167 - _pauseIndex * 44;
            var rt = (RectTransform)_pauseSel.transform;
            rt.offsetMin = new Vector2(52, y);
            rt.offsetMax = new Vector2(392, y + 38);
            ((RectTransform)_pauseCursor.transform).anchoredPosition = new Vector2(34, y + 19);
        }

        /// <summary>제목용: 글자 사이를 한 칸씩 띄운다(원래 있던 띄어쓰기는 두 칸으로). "마중불" → "마 중 불".</summary>
        static string Spaced(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(text[i]);
            }
            return sb.ToString();
        }

        /// <summary>도움말 창 아래쪽의 규칙 몇 줄.</summary>
        public void SetHelp(string rules)
        {
            var lines = (rules ?? "").Split('\n');                        // 한 줄에 규칙 하나(최대 6줄)
            for (int i = 0; i < _helpLines.Length; i++)
            {
                bool on = i < lines.Length && lines[i].Trim() != "";
                if (_helpLines[i] != null) _helpLines[i].text = on ? lines[i].Trim() : "";
                if (_helpDots[i] != null) _helpDots[i].enabled = on && cursorSprite != null;
            }
            // 두 줄로 넘어가는 규칙이 다음 규칙과 겹쳤다(12/14 Unity 확인). 줄마다 실제 높이만큼 내려 놓는다
            float y = -152f;
            for (int i = 0; i < _helpLines.Length; i++)
            {
                if (_helpLines[i] == null || _helpLines[i].text == "") continue;
                var rt = (RectTransform)_helpLines[i].transform;
                float h = Mathf.Max(24f, _helpLines[i].preferredHeight);
                rt.offsetMax = new Vector2(860f, y);
                rt.offsetMin = new Vector2(468f, y - h);
                if (_helpDots[i] != null) ((RectTransform)_helpDots[i].transform).anchoredPosition = new Vector2(448f, y - 12f);
                y -= h + 12f;
            }
        }

        // ───────────────────────── 공개 API ─────────────────────────

        /// <summary>
        /// 목표 창의 내용. "제목|도움말" 꼴이면 '|' 뒤를 작은 글씨로 보이고, 제목 끝의 "(n/m)"은 ●○ 진행 표시로 바꿔 보인다.
        /// 빈 문자열이면 창이 사라진다. 제목이 바뀌면 창이 밀려 들어오고 제목이 잠깐 강조색이 된다.
        /// </summary>
        public void SetGoal(string goal)
        {
            goal = goal ?? "";
            string title = goal, hint = "";
            int bar = goal.IndexOf('|');
            if (bar >= 0) { title = goal.Substring(0, bar); hint = goal.Substring(bar + 1); }
            string pips = "";
            int pipDone = 0, pipTotal = 0;
            int open = title.LastIndexOf('('), slash = title.LastIndexOf('/');
            if (title.EndsWith(")") && open >= 0 && slash > open
                && int.TryParse(title.Substring(open + 1, slash - open - 1), out int done)
                && int.TryParse(title.Substring(slash + 1, title.Length - slash - 2), out int total) && total > 0 && total <= 12)
            {
                done = Mathf.Clamp(done, 0, total);
                pipDone = done; pipTotal = total;
                pips = new string('●', done) + new string('○', total - done);
                title = title.Substring(0, open).TrimEnd();
            }
            bool titleChanged = title != _goalTitle;                         // 진행 수만 바뀐 경우에는 도움말 줄 없이 한 줄만 다시 뜬다(ADR 0029)
            string key = title + "#" + pipDone + "/" + pipTotal;
            bool changed = key != _goalKey && title != "";
            _goalKey = key;
            if (changed)
            {
                _goalLeft = goalShowSeconds;                            // 할 일이나 진행 수가 바뀌면 다시 잠깐 보인다
                _goalHint.enabled = titleChanged;
                if (_goalShown > 0.5f) _goalShown = 0.35f;
                PlayUi(_uiMove, 0.6f);
            }
            _goalTitle = title;
            if (title == "") return;                                    // 글은 남겨 두고 창만 사라지게 한다(Update)
            // 진행 수("1/3")와 가운뎃점 뒤의 말은 불씨 빨강으로 나눈다
            string shown = title;
            int dot = shown.IndexOf(" · ");
            if (dot >= 0) shown = shown.Substring(0, dot) + "   <color=" + AccentHex + ">" + shown.Substring(dot + 3) + "</color>";
            if (pipTotal > 0) shown += "   <color=" + AccentHex + ">" + pipDone + "/" + pipTotal + "</color>";
            _goalText.text = shown;
            _goalHint.text = hint;
            float halfW = _goalText.preferredWidth * 0.5f;
            if (_goalRules != null)
            {
                _goalRules[0].anchoredPosition = new Vector2(-halfW - 40f, 0f);
                _goalRules[1].anchoredPosition = new Vector2(halfW + 40f, 0f);
            }
            if (_pauseGoal != null)                                          // 일시 정지 창 위에도 같은 글을 둔다(사라진 뒤 다시 볼 곳)
            {
                _pauseGoal.text = pipTotal > 0 ? title + "  " + pipDone + "/" + pipTotal : title.Replace(" · ", "  ");
                _pauseGoalHint.text = hint;
            }
            bool pipArt = false;                                             // ADR 0022: 점 대신 "1/3" 글자로 보인다
            for (int i = 0; i < _pips.Length; i++)
            {
                bool on = pipArt && i < pipTotal;
                _pips[i].enabled = on;
                if (!on) continue;
                _pips[i].sprite = i < pipDone ? pipOnSprite : pipOffSprite;
                ((RectTransform)_pips[i].transform).anchoredPosition = new Vector2(430 - (pipTotal - 1 - i) * 18, -20);
            }
        }

        /// <summary>지금 밤의 날짜와 이름. 일시 정지 창의 제목 아래에 보인다.</summary>
        public void SetChapter(string text)
        {
            if (_pauseChapter != null && _pauseChapter.text != (text ?? "")) _pauseChapter.text = text ?? "";   // HUD에는 띄우지 않는다(ADR 0021)
        }

        /// <summary>목표가 화면 밖에 있을 때 가리키는 화살표. dir은 화면 가운데에서 목표 쪽(가로·세로 비율을 맞춘 값).</summary>
        public void SetGoalArrow(bool show, Vector2 dir)
        {
            _arrowOn = show && dir.sqrMagnitude > 1e-6f;
            if (_arrowOn) _arrowDir = dir.normalized;
        }

        /// <summary>화면 전체를 흰빛으로 한순간 덮었다가 seconds초에 걸쳐 걷는다(번개처럼). 모든 UI 위에 그린다.</summary>
        public void Flash(float alpha, float seconds)
        {
            if (_flash == null)
            {
                _flash = Node(_root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
                _flash.raycastTarget = false;
            }
            _flash.transform.SetAsLastSibling();
            _flashA = Mathf.Max(_flashA, alpha);
            _flashFade = Mathf.Max(0.05f, seconds);
        }

        /// <summary>
        /// 화면 가득 seconds초 동안 그림 한 장을 번쩍 보인다(놀람). art는 scareArt의 순서(0 얼굴, 1 창밖의 형체, 2 뻗는 손).
        /// 그 그림이 없으면 대사 창의 상반신 그림을 크게 보이고, 그것도 없으면 아무것도 하지 않는다.
        /// </summary>
        public void ScareFace(float seconds, int art = 0)
        {
            var picture = art >= 0 && art < scareArt.Length ? scareArt[art] : null;
            if (picture == null && portraitWatcher == null) return;
            if (_scare == null)
            {
                _scare = Node(_root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
                _scare.raycastTarget = false;
            }
            var rt = (RectTransform)_scare.transform;
            if (picture != null)                                         // 화면 전체를 덮는다
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                _scare.sprite = picture;
                _scare.preserveAspect = false;
                _scare.color = Color.white;
                _scareGrow = 0.3f;
            }
            else                                                         // 도트 상반신을 가운데에 크게
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.offsetMin = new Vector2(-420, -420); rt.offsetMax = new Vector2(420, 420);
                _scare.sprite = portraitWatcher;
                _scare.preserveAspect = true;
                _scare.color = new Color(0.75f, 0.7f, 0.72f, 1f);
                _scareGrow = 0.6f;
            }
            _scare.transform.SetAsLastSibling();
            _scare.enabled = true;
            _scareLeft = seconds;
        }
        float _scareGrow = 0.6f;

        /// <summary>
        /// 그림 한 장을 천천히 띄웠다가 지운다(컷인). 대사 창보다 아래, 장면과 HUD보다 위에 그려서 글을 읽는 동안 뒤에 떠 있게 할 수 있다.
        /// hold가 0보다 작으면 HideCg를 부를 때까지 떠 있다. 그림이 없으면 아무것도 하지 않는다.
        /// </summary>
        public void ShowCg(int art, float fadeIn, float hold, float fadeOut, float alpha = 0.92f)
        {
            var picture = art >= 0 && art < scareArt.Length ? scareArt[art] : null;
            if (picture == null) return;
            if (_cg == null)
            {
                _cg = Node(_root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();
                _cg.raycastTarget = false;
                _cg.color = new Color(1f, 1f, 1f, 0f);
            }
            _cg.sprite = picture;
            // 대사 창 바로 아래에 둔다. 이미 대사 창보다 뒤(위)에 있을 때만 옮긴다: 앞에 있는 것을 대사 창 자리로 옮기면
            // 대사 창이 한 칸 당겨져 그림이 대사 창을 덮었다(12/13 실행, 두 번째 그림에서 대사 창이 흐리게 보임)
            if (_cg.transform.GetSiblingIndex() > _msgBox.transform.GetSiblingIndex())
                _cg.transform.SetSiblingIndex(_msgBox.transform.GetSiblingIndex());
            if (_miniRoot != null && _miniRoot.activeSelf) { _miniRoot.SetActive(false); _cgHidMini = true; }   // 그림 위에 지도가 뜨지 않게
            if (_cgRoutine != null) StopCoroutine(_cgRoutine);
            _cgRoutine = StartCoroutine(CgRoutine(fadeIn, hold, fadeOut, alpha));
        }

        /// <summary>떠 있는 컷인을 seconds초에 걸쳐 지운다.</summary>
        public void HideCg(float seconds = 0.8f)
        {
            if (_cg == null || _cg.color.a <= 0f) return;
            if (_cgRoutine != null) StopCoroutine(_cgRoutine);
            _cgRoutine = StartCoroutine(CgRoutine(0f, 0f, seconds, _cg.color.a));
        }

        IEnumerator CgRoutine(float fadeIn, float hold, float fadeOut, float alpha)
        {
            float from = _cg.color.a;
            for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
            {
                float k = t / fadeIn;
                _cg.color = new Color(1f, 1f, 1f, Mathf.Lerp(from, alpha, k));
                _cg.transform.localScale = Vector3.one * (1.06f - 0.03f * k);      // 아주 천천히 다가온다
                yield return null;
            }
            if (fadeIn > 0f) _cg.color = new Color(1f, 1f, 1f, alpha);
            if (hold < 0f) { _cgRoutine = null; yield break; }                     // HideCg를 기다린다
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            float top = _cg.color.a;
            for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
            {
                _cg.color = new Color(1f, 1f, 1f, Mathf.Lerp(top, 0f, t / fadeOut));
                yield return null;
            }
            _cg.color = new Color(1f, 1f, 1f, 0f);
            _cgRoutine = null;
            if (_cgHidMini) { _cgHidMini = false; if (_miniRoot != null) _miniRoot.SetActive(true); }
        }

        void UpdateScare()
        {
            float dt = Time.unscaledDeltaTime;
            if (_flash != null)
            {
                _flashA = Mathf.MoveTowards(_flashA, 0f, dt / _flashFade);
                _flash.color = new Color(0.92f, 0.95f, 1f, _flashA);
                _flash.enabled = _flashA > 0.001f;
            }
            if (_scare != null && _scare.enabled)
            {
                _scareLeft -= dt;
                _scare.transform.localScale = Vector3.one * (1.08f + _scareGrow * Mathf.Max(0f, _scareLeft));   // 다가오듯 커졌다가
                if (_scareLeft <= 0f) _scare.enabled = false;
            }
        }

        void UpdateHud()
        {
            float dt = Time.unscaledDeltaTime;
            bool hudFree = _hudOn && !_clean && !_title.activeSelf && !_pause.activeSelf;
            bool noticeOn = _noteRoutine != null;                           // 알림이 떠 있는 동안 목표 글은 기다린다(같은 자리에 글 하나만)
            if (hudFree && !noticeOn && !MessageOpen && !ChoiceOpen) _goalLeft = Mathf.Max(0f, _goalLeft - dt);   // 대사·일시 정지·알림 중에는 시간을 세지 않는다
            bool show = hudFree && !noticeOn && _goalTitle != "" && _goalLeft > 0f;
            _goalShown = Mathf.MoveTowards(_goalShown, show ? 1f : 0f, dt / (show ? 0.35f : noticeOn ? 0.12f : 0.8f));
            if (_pause.activeSelf) _goalShown = 0f;                         // 일시 정지 화면 위쪽에 같은 글이 따로 있으므로 겹치지 않게 바로 지운다(12/13 실행)
            _goalGroup.alpha = _goalShown;
            _goalRoot.anchoredPosition = new Vector2(0f, 8f * (1f - _goalShown) * (1f - _goalShown));   // 살짝 내려앉으며 나타난다
            UpdateCandle();
            UpdateEmberLine();
            if (_keyHintGroup != null)
            {
                bool free = hudFree && !MessageOpen && !ChoiceOpen;         // 대사 창이 오른쪽 아래를 덮으므로 그동안은 숨기고 시간도 세지 않는다
                if (free) _keyHintLeft = Mathf.Max(0f, _keyHintLeft - dt);
                _keyHintShown = Mathf.MoveTowards(_keyHintShown, free && _keyHintLeft > 0f ? 1f : 0f, dt / 0.4f);
                _keyHintGroup.alpha = _keyHintShown;
            }
            if (_promptWave != null && _promptWaveOn)                        // "아이 부르기" 옆의 소리 표시: ) → )) → )))
                _promptWave.text = new string(')', 1 + (int)(Time.unscaledTime * 3.5f) % 3);

            bool arrow = _arrowOn && _hudOn && !_clean && !MessageOpen && !ChoiceOpen;
            _goalArrow.enabled = arrow;
            if (arrow)
            {
                var rt = (RectTransform)_goalArrow.transform;
                float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
                rt.anchoredPosition = new Vector2(_arrowDir.x * 540f, _arrowDir.y * 300f);   // 화면 가장자리 안쪽의 타원 위
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_arrowDir.y, _arrowDir.x) * Mathf.Rad2Deg - 90f);
                rt.localScale = Vector3.one * pulse;
            }
            if (_msgArrow != null) _msgArrow.enabled = !Typing && Mathf.Sin(Time.unscaledTime * 7f) > -0.3f;   // 다 찍힌 뒤에만 깜빡인다
            if (_msgMore != null)                                                                              // 그림 ▼는 위아래로 까딱인다
            {
                _msgMore.enabled = !Typing;
                ((RectTransform)_msgMore.transform).anchoredPosition = new Vector2(-34f, 24f + 3f * Mathf.Sin(Time.unscaledTime * 6f));
            }
            if (_choiceCursor != null && ChoiceOpen)
            {
                var crt = (RectTransform)_choiceCursor.transform;
                crt.anchoredPosition = new Vector2(36f + 3f * Mathf.Sin(Time.unscaledTime * 5f), crt.anchoredPosition.y);
            }
            if (_pause.activeSelf)
            {
                var prt = (RectTransform)_pauseCursor.transform;
                prt.anchoredPosition = new Vector2(34f + 3f * Mathf.Sin(Time.unscaledTime * 5f), prt.anchoredPosition.y);
            }
            if (_ending.activeSelf && _endShown < 1f)                     // 결말 화면은 1.5초에 걸쳐 나타난다
            {
                _endShown = Mathf.Min(1f, _endShown + dt / 1.5f);
                _endGroup.alpha = _endShown;
            }
            for (int i = 0; i < _pops.Length; i++)                        // 창이 열릴 때 세로로 펼쳐진다(0.12초)
            {
                if (!_pops[i].activeInHierarchy) { _popT[i] = 0f; continue; }
                if (_popT[i] >= 1f) continue;
                _popT[i] = Mathf.Min(1f, _popT[i] + dt / 0.12f);
                _pops[i].transform.localScale = new Vector3(1f, 0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, _popT[i]), 1f);
            }
        }

        /// <summary>컷신용 위아래 띠를 켜고 끈다. hint는 아래 띠 오른쪽에 보일 글.</summary>
        public void SetLetterbox(bool on, string hint = "")
        {
            _barOn = on;
            if (_barHint != null) _barHint.text = on && !_clean ? (hint ?? "") : "";
        }

        /// <summary>목표 줄·조작 안내·미니맵을 숨기거나 다시 보인다(컷신 중에는 숨긴다).</summary>
        /// <summary>미니맵을 켜거나 끈다(M 키와 같은 일). 지도가 아직 만들어지지 않았으면 아무것도 하지 않는다.</summary>
        public void ShowMinimap(bool on)
        {
            if (_miniRoot == null || _miniTex == null) return;
            if (on && _cg != null && _cg.color.a > 0.01f) { _cgHidMini = true; return; }   // 그림이 떠 있으면 그림이 사라질 때 켠다
            if (!on) _cgHidMini = false;
            _miniRoot.SetActive(on);
        }

        public void SetHud(bool on)
        {
            _hudOn = on;
            if (_miniRoot != null) _miniRoot.transform.localScale = on && !_clean ? Vector3.one : Vector3.zero;
        }

        /// <summary>
        /// 녹화용(트레일러): HUD 글·미니맵·불씨 선·키 안내·대사 창·컷신 띠를 화면에서만 감춘다(크기 0). 게임 진행과 입력은 바뀌지 않는다.
        /// 화면 가득 뜨는 그림(ShowCg·ScareFace)과 암전·번쩍임은 그대로 보인다.
        /// </summary>
        public bool CleanHud => _clean;
        public void SetCleanHud(bool on)
        {
            _clean = on;
            if (on && _barHint != null) _barHint.text = "";
            if (on) SetPrompt("");
            ApplyClean();
        }

        void ApplyClean()
        {
            var s = _clean ? Vector3.zero : Vector3.one;
            if (_emberRoot != null) _emberRoot.transform.localScale = s;
            if (_candleRoot != null) _candleRoot.transform.localScale = s;
            if (_promptBox != null) _promptBox.transform.localScale = s;
            if (_msgBox != null) _msgBox.transform.localScale = s;
            if (_keyHintGroup != null) _keyHintGroup.transform.localScale = s;
            if (_barTop != null) { _barTop.localScale = s; _barBottom.localScale = s; }
            if (_miniRoot != null) _miniRoot.transform.localScale = _hudOn && !_clean ? Vector3.one : Vector3.zero;
        }

        void LateUpdate()
        {
            if (_clean) ApplyClean();                                       // 다른 연출이 크기를 되돌려도 감춘 채로 둔다
        }

        void UpdateLetterbox()
        {
            if (_barTop == null) return;
            _barK = Mathf.MoveTowards(_barK, _barOn ? 1f : 0f, Time.unscaledDeltaTime / 0.6f);
            float h = letterboxHeight * (1f - (1f - _barK) * (1f - _barK));
            _barTop.offsetMin = new Vector2(0f, -h);
            _barBottom.offsetMax = new Vector2(0f, h);
        }

        public void SetPause(bool on)
        {
            if (_pause == null) return;
            _pause.SetActive(on);
            _pauseWin.SetActive(true);
            _helpWin.SetActive(false);
            _pauseIndex = 0;
            _pauseAsk = -1;
            _pauseNote.text = "";
            RefreshPause();
        }

        /// <summary>일시 정지 창 아래쪽의 한 줄(저장 결과 등).</summary>
        public void SetPauseNote(string text)
        {
            if (_pauseNote != null) _pauseNote.text = text ?? "";
        }

        /// <summary>타이틀에서 고른 항목. 0 = 처음부터, 1 = 이어서.</summary>
        public int TitleChoice { get; private set; }

        /// <summary>
        /// 타이틀 화면과 메뉴(처음부터·이어서·도움말). ↑↓로 고르고 E/Space/Enter로 정한다. Esc는 게임을 끝낸다(빌드에서만 동작).
        /// 이어 할 기록이 없으면(canContinue = false) "이어서"는 흐리게 보이고 고를 수 없다. 도움말은 창을 열었다 닫을 뿐 메뉴에 머문다.
        /// 고른 결과는 TitleChoice에 남는다.
        /// </summary>
        public IEnumerator TitleMenu(string name, bool canContinue, string continueLabel, string help)
        {
            string[] all = { _compact ? "시작하기" : "처음부터", string.IsNullOrEmpty(continueLabel) ? "이어서" : continueLabel, "도움말" };
            int[] map = _compact ? new[] { 0, 2 } : new[] { 0, 1, 2 };   // 화면의 줄 → 항목 번호(0 처음부터, 1 이어서, 2 도움말)
            var items = new string[map.Length];
            for (int k = 0; k < map.Length; k++) items[k] = all[map[k]];
            for (int k = map.Length; k < _titleItems.Length; k++) _titleItems[k].text = "";
            SetBlack(1f);
            _titleName.text = Spaced(name);
            _titleHint.text = "정하기";
            if (!string.IsNullOrEmpty(help)) SetHelp(help);
            _helpWin.SetActive(false);
            _titleGroup.alpha = 0f;
            _titleSelY = 24f;
            _title.SetActive(true);
            int sel = 0;
            float shown = 0f;
            yield return null;
            while (true)
            {
                // 배경 그림: 1.5초에 걸쳐 밝아지고, 아주 천천히 커진다(멈춘 그림처럼 보이지 않게)
                shown += Time.unscaledDeltaTime;
                if (titleArt != null)
                {
                    float light = Mathf.Clamp01(shown / 1.5f);
                    _titleBack.color = new Color(light, light, light, 1f);
                    _titleBack.transform.localScale = Vector3.one * (1f + titleDrift * Mathf.Clamp01(shown / 60f));
                }
                _titleGroup.alpha = Mathf.Clamp01((shown - 0.6f) / 0.9f);       // 글과 메뉴는 그림보다 조금 늦게 나타난다
                for (int i = 0; i < items.Length; i++)
                {
                    bool off = map[i] == 1 && !canContinue;
                    _titleItems[i].text = items[i];
                    _titleItems[i].color = off ? new Color(Dim.r, Dim.g, Dim.b, 0.35f) : i == sel ? Ink : Dim;
                }
                // 고른 항목 뒤의 막대는 다음 항목으로 미끄러져 가고, 커서는 좌우로 까딱인다
                _titleSelY = Mathf.Lerp(_titleSelY, 24f - sel * 48f, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
                var selRt = (RectTransform)_titleSel.transform;
                selRt.offsetMin = new Vector2(96f, _titleSelY);
                selRt.offsetMax = new Vector2(436f, _titleSelY + 40f);
                ((RectTransform)_titleCursor.transform).anchoredPosition = new Vector2(74f + 3f * Mathf.Sin(Time.unscaledTime * 5f), _titleSelY + 20f);
                var kb = Keyboard.current;
                if (kb != null)
                {
                    bool confirm = kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
                    if (_helpWin.activeSelf)
                    {
                        if (confirm || kb.escapeKey.wasPressedThisFrame) { _helpWin.SetActive(false); PlayUi(_uiMove, 0.7f); }
                    }
                    else
                    {
                        int move = (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ? 1 : 0)
                                 - (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame ? 1 : 0);
                        if (move != 0)
                        {
                            sel = (sel + move + items.Length) % items.Length;
                            if (map[sel] == 1 && !canContinue) sel = (sel + move + items.Length) % items.Length;
                            PlayUi(_uiMove, 0.7f);
                        }
                        if (confirm)
                        {
                            PlayUi(_uiConfirm, 0.9f);
                            if (map[sel] == 2) _helpWin.SetActive(true);
                            else break;
                        }
                    }
                }
                yield return null;
            }
            TitleChoice = map[sel];
            _title.SetActive(false);
            yield return null;                                         // 같은 키 입력이 다음 화면을 넘기지 않게 한 프레임 쉰다
        }

        /// <summary>송별불 남은 시간 막대(0~1). show가 false면 숨긴다.</summary>
        public void SetFireBar(float fraction, bool show)
        {
            var fireRoot = _emberRoot != null ? _emberRoot : _candleRoot;
            if (fireRoot == null) return;
            if (fireRoot.activeSelf != show) fireRoot.SetActive(show);
            _fireFraction = Mathf.Clamp01(fraction);
        }

        void BuildKeyHint(Transform root)
        {
            var go = Node(root, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-560, 28), new Vector2(-28, 64));
            _keyHintGroup = go.AddComponent<CanvasGroup>();
            _keyHintGroup.alpha = 0f;
            _keyHintCaps = new RectTransform[KeyHintSlots];
            _keyHintKeys = new Text[KeyHintSlots];
            _keyHintUses = new Text[KeyHintSlots];
            for (int i = 0; i < KeyHintSlots; i++)
            {
                var cap = Keycap(go.transform, new Vector2(1, 0.5f), Vector2.zero, "");
                _keyHintCaps[i] = (RectTransform)cap.transform;
                _keyHintKeys[i] = _lastKeyText;
                _keyHintUses[i] = Label(go.transform, "", 15, TextAnchor.MiddleLeft, new Color(Ink.r, Ink.g, Ink.b, 0.8f),
                    new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-100, -14), new Vector2(0, 14));
                _keyHintUses[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                cap.SetActive(false);
            }
        }

        /// <summary>
        /// 키 안내를 오른쪽 아래에 seconds초 보인다. pairs = 키, 하는 일, 키, 하는 일 … (최대 3쌍). 예: ShowKeyHint(6, "방향키", "이동", "Shift", "달리기").
        /// 위쪽 가운데의 알림·목표 글과 섞이지 않게 자리를 따로 둔다(제작자 요청, 12/13).
        /// </summary>
        public void ShowKeyHint(float seconds, params string[] pairs)
        {
            if (_keyHintGroup == null || pairs == null) return;
            int n = Mathf.Min(KeyHintSlots, pairs.Length / 2);
            float x = 0f;                                                    // 오른쪽 끝에서 왼쪽으로 채워 나간다
            for (int i = KeyHintSlots - 1; i >= 0; i--)
            {
                bool on = i < n;
                _keyHintCaps[i].gameObject.SetActive(on);
                _keyHintUses[i].text = on ? pairs[i * 2 + 1] : "";
                if (!on) continue;
                _keyHintKeys[i].text = pairs[i * 2];
                float useW = _keyHintUses[i].preferredWidth;
                var useRt = (RectTransform)_keyHintUses[i].transform;
                useRt.offsetMax = new Vector2(-x, 14f);
                useRt.offsetMin = new Vector2(-x - useW, -14f);
                x += useW + 8f;
                float capW = Mathf.Max(28f, _keyHintKeys[i].preferredWidth + 16f);
                _keyHintCaps[i].sizeDelta = new Vector2(capW, 30f);
                _keyHintCaps[i].anchoredPosition = new Vector2(-x - capW * 0.5f, 0f);
                x += capW + 24f;
            }
            _keyHintLeft = seconds;
        }

        /// <summary>
        /// 왼쪽 아래의 초(ADR 0027). 그림 파일 없이 사각형과 기존 불 아이콘으로 만든다: 받침, 몸통(오른쪽 그늘·녹은 윗면·촛농), 불꽃, 둘레의 빛.
        /// 몸통 높이가 남은 불이다(SetFireBar). 초 아래의 마름모 셋은 아이가 창에 닿은 횟수다(SetWindowCount).
        /// </summary>
        /// <summary>가운데가 밝고 가장자리로 사라지는 둥근 빛 그림. 실행 중에 한 번 만든다(에셋 아님).</summary>
        Texture2D GlowTexture()
        {
            if (_glowTex != null) return _glowTex;
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) / 15.5f;
                    float k = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, k * k));
                }
            tex.Apply();
            _glowTex = tex;
            return tex;
        }

        /// <summary>
        /// 남은 불 = 화면 맨 아래 가장자리의 불씨 선. 왼쪽 끝에서 시작해 남은 만큼만 이어지고, 타 들어가는 끝에 작은 불꽃이 있다.
        /// 다 탄 자리에는 아주 옅은 선만 남는다. 선 왼쪽 위의 마름모 셋은 아이가 창에 닿은 횟수다(SetWindowCount).
        /// </summary>
        void BuildEmberLine(Transform root)
        {
            _emberRoot = Node(root, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 40));
            var rest = Node(_emberRoot.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 3), new Vector2(0, 4)).AddComponent<Image>();   // 다 탄 자리
            rest.color = new Color(Ink.r, Ink.g, Ink.b, 0.10f); rest.raycastTarget = false;
            _emberFillImage = Node(_emberRoot.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 3), new Vector2(0, 6)).AddComponent<Image>();   // 남은 불(두께 3)
            _emberFillImage.color = new Color(0.81f, 0.23f, 0.16f); _emberFillImage.raycastTarget = false;
            _emberFill = (RectTransform)_emberFillImage.transform;
            var hot = Node(_emberFill, new Vector2(0, 1), Vector2.one, new Vector2(0, -1), Vector2.zero).AddComponent<Image>();   // 윗줄만 밝게
            hot.color = new Color(0.94f, 0.47f, 0.31f); hot.raycastTarget = false;
            var haze = Node(_emberFill, new Vector2(0, 1), Vector2.one, Vector2.zero, new Vector2(0, 3)).AddComponent<Image>();   // 선 위의 옅은 불빛
            haze.color = new Color(0.94f, 0.47f, 0.31f, 0.16f); haze.raycastTarget = false;
            var tip = Node(_emberRoot.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, Vector2.zero);   // 타 들어가는 끝
            _emberTip = (RectTransform)tip.transform;
            var glow = Node(tip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, -8), new Vector2(30, 30)).AddComponent<RawImage>();
            glow.texture = GlowTexture();
            glow.color = new Color(1f, 0.5f, 0.28f, 0.5f);
            glow.raycastTarget = false;
            _emberFlame = Icon(tip.transform, fireIcon, new Vector2(0.5f, 0.5f), new Vector2(0, 15));
            _windowPips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                _windowPips[i] = Icon(_emberRoot.transform, pipOffSprite, Vector2.zero, new Vector2(30 + i * 16, 20), 0.75f);
                _windowPips[i].transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _windowPips[i].enabled = false;
            }
            _emberRoot.SetActive(false);
        }

        void UpdateEmberLine()
        {
            if (_emberRoot == null || !_emberRoot.activeSelf) return;
            float f = Mathf.Clamp01(_fireFraction);
            _emberFill.anchorMax = new Vector2(f, 0f);                       // 선의 길이 = 남은 불
            _emberTip.anchorMin = new Vector2(f, 0f);
            _emberTip.anchorMax = new Vector2(f, 0f);
            float t = Time.unscaledTime;
            bool low = f < 0.25f;                                            // 1/4 아래: 불꽃이 크게 흔들리고 선이 깜빡인다
            float flick = 1f + (low ? 0.16f : 0.06f) * Mathf.Sin(t * (low ? 19f : 11f)) + 0.03f * Mathf.Sin(t * 27f);
            if (_emberFlame != null) _emberFlame.transform.localScale = new Vector3(1f, flick, 1f);
            if (_emberFillImage != null)
                _emberFillImage.color = new Color(0.81f, 0.23f, 0.16f, low ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 6f)) : 1f);
        }

        void BuildCandle(Transform root)
        {
            _candleRoot = Node(root, Vector2.zero, Vector2.zero, new Vector2(20, 14), new Vector2(120, 200));
            var tex = GlowTexture();
            var glow = Node(_candleRoot.transform, Vector2.zero, Vector2.zero, new Vector2(-44, 0), new Vector2(116, 160)).AddComponent<RawImage>();
            glow.texture = tex;
            glow.color = new Color(1f, 0.5f, 0.28f, 0.3f);
            glow.raycastTarget = false;
            _candleGlow = (RectTransform)glow.transform;
            Box(_candleRoot.transform, new Vector2(18, 26), new Vector2(54, 31), new Color(0.36f, 0.27f, 0.20f));   // 받침
            Box(_candleRoot.transform, new Vector2(18, 30), new Vector2(54, 31), new Color(0.55f, 0.42f, 0.31f));
            var wax = Box(_candleRoot.transform, new Vector2(24, 31), new Vector2(48, 31 + candleFull), new Color(0.87f, 0.83f, 0.77f));
            _candleWax = (RectTransform)wax.transform;
            var shade = Node(wax.transform, new Vector2(0.667f, 0), Vector2.one, Vector2.zero, Vector2.zero).AddComponent<Image>();   // 오른쪽 그늘
            shade.color = new Color(0.69f, 0.63f, 0.57f); shade.raycastTarget = false;
            var top = Node(wax.transform, new Vector2(0, 1), Vector2.one, new Vector2(0, -4), Vector2.zero).AddComponent<Image>();    // 녹은 윗면
            top.color = new Color(0.96f, 0.93f, 0.86f); top.raycastTarget = false;
            var drip = Node(wax.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -13), new Vector2(6, -4)).AddComponent<Image>();   // 촛농
            drip.color = new Color(0.96f, 0.93f, 0.86f); drip.raycastTarget = false;
            _candleFlame = Icon(wax.transform, fireIcon, new Vector2(0.5f, 1), new Vector2(0, 18), 2f);
            _windowPips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                _windowPips[i] = Icon(_candleRoot.transform, pipOffSprite, Vector2.zero, new Vector2(36 + (i - 1) * 15, 12), 0.75f);
                _windowPips[i].transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _windowPips[i].enabled = false;
            }
            _candleRoot.SetActive(false);
        }

        static Image Box(Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var img = Node(parent, Vector2.zero, Vector2.zero, min, max).AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        void UpdateCandle()
        {
            if (_candleRoot == null || !_candleRoot.activeSelf) return;
            float h = Mathf.Lerp(candleMin, candleFull, _fireFraction);
            _candleWax.offsetMax = new Vector2(48f, 31f + h);
            float t = Time.unscaledTime;
            bool low = _fireFraction < 0.25f;                                // 1/4 아래: 불꽃이 크게 흔들리고 꺼질 듯 깜빡인다
            float flick = 1f + (low ? 0.16f : 0.06f) * Mathf.Sin(t * (low ? 19f : 11f)) + 0.03f * Mathf.Sin(t * 27f);
            if (_candleFlame != null)
            {
                _candleFlame.transform.localScale = new Vector3(1f, flick, 1f);
                _candleFlame.color = new Color(1f, 1f, 1f, low ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 6f)) : 1f);
            }
            if (_candleGlow != null)
            {
                float cy = 31f + h + 20f;                                    // 빛의 가운데 = 불꽃
                float r = 80f * (0.75f + 0.25f * _fireFraction) * (1f + 0.04f * Mathf.Sin(t * 9f));
                _candleGlow.offsetMin = new Vector2(36f - r, cy - r);
                _candleGlow.offsetMax = new Vector2(36f + r, cy + r);
            }
        }

        /// <summary>E를 누르고 있는 동안의 진행 막대(0~1).</summary>
        public void SetHoldBar(float fraction, bool show) => SetBar(_holdBarRoot, _holdBar, fraction, show);

        static void SetBar(GameObject root, RectTransform fill, float fraction, bool show)
        {
            if (root == null) return;
            if (root.activeSelf != show) root.SetActive(show);
            if (show) fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        /// <summary>화면 가장자리 어둡기(0 = 없음). 그것이 가까울수록 크게 준다.</summary>
        public void SetDanger(float alpha)
        {
            if (_dangerEdges == null) return;
            float pulse = alpha <= 0f ? 0f : alpha * (0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f));
            foreach (var e in _dangerEdges) { var c = e.color; c.a = pulse; e.color = c; }
        }

        /// <summary>방 이름을 0.3초 나타냈다가 1초 보이고 0.6초에 걸쳐 지운다.</summary>
        public void ShowRoomName(string name)
        {
            if (_roomRoutine != null) StopCoroutine(_roomRoutine);
            _roomRoutine = StartCoroutine(RoomNameRoutine(name));
        }

        IEnumerator RoomNameRoutine(string name)
        {
            string shown = name ?? "";
            if (shown.Length <= 4 && shown.IndexOf(' ') < 0)             // 짧은 이름은 글자 사이를 띄운다("거 실")
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < shown.Length; i++) { if (i > 0) sb.Append(' '); sb.Append(shown[i]); }
                shown = sb.ToString();
            }
            _roomText.text = shown;
            var rt = (RectTransform)_roomBox.transform;
            for (float t = 0f; t < 2.1f; t += Time.unscaledDeltaTime)
            {
                float a = t < 0.3f ? t / 0.3f : t < 1.5f ? 1f : 1f - (t - 1.5f) / 0.6f;
                _roomGroup.alpha = _hudOn && !_clean ? a : 0f;
                rt.anchoredPosition = _roomHome + new Vector2(0f, 10f * (1f - Mathf.Clamp01(t / 0.3f)));   // 위에서 살짝 내려온다
                yield return null;
            }
            _roomGroup.alpha = 0f;
        }

        /// <summary>
        /// 알림 한 줄을 위쪽 가운데에 seconds초 보인다. good이면 강조색(아이가 들었다), 아니면 옅은 글씨(들리지 않았다).
        /// 대사 창과 달리 진행을 멈추지 않는다.
        /// </summary>
        public void ShowNotice(string text, bool good, float seconds = 1.8f)
        {
            if (_noteBox == null || string.IsNullOrEmpty(text)) return;
            if (_noteRoutine != null) StopCoroutine(_noteRoutine);
            _noteRoutine = StartCoroutine(NoticeRoutine(text, good, seconds));
        }

        IEnumerator NoticeRoutine(string text, bool good, float seconds)
        {
            _noteText.text = text;
            _noteText.color = good ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.7f);   // ADR 0029: 좋은 소식에도 빨강을 쓰지 않는다(빨강은 경고와 선택에만)
            var rt = (RectTransform)_noteBox.transform;
            float half = Mathf.Max(150f, _noteText.preferredWidth * 0.5f + 90f);   // 글 길이에 맞춘 띠(양 끝은 흐려지는 부분)
            rt.offsetMin = new Vector2(-half, rt.offsetMin.y);
            rt.offsetMax = new Vector2(half, rt.offsetMax.y);
            float total = 0.2f + seconds + 0.5f;
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                float a = t < 0.2f ? t / 0.2f : t < 0.2f + seconds ? 1f : 1f - (t - 0.2f - seconds) / 0.5f;
                _noteGroup.alpha = _hudOn && !_clean ? a : 0f;
                rt.anchoredPosition = _noteHome + new Vector2(0f, 8f * (1f - Mathf.Clamp01(t / 0.2f)));
                yield return null;
            }
            _noteGroup.alpha = 0f;
            _noteRoutine = null;
        }

        /// <summary>지도 한 칸을 한 픽셀로 그린 미니맵을 만든다(오른쪽 위). M으로 켜고 끈다.</summary>
        public void BuildMinimap(GridMap map, Func<Cell, Color> colorFor)
        {
            _miniTex = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false);
            _miniTex.filterMode = FilterMode.Point;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    _miniTex.SetPixel(x, y, colorFor(new Cell(x, y)));
            _miniTex.Apply();
            _mini.texture = _miniTex;
            var rt = (RectTransform)_miniRoot.transform;
            rt.offsetMin = new Vector2(-20 - map.Width * MiniScale - MiniPad * 2f, -20 - map.Height * MiniScale - MiniPad * 2f);
            rt.offsetMax = new Vector2(-20, -20);
            _miniRoot.SetActive(true);
        }

        public void SetMinimapCell(Cell c, Color color)
        {
            if (_miniTex == null) return;
            _miniTex.SetPixel(c.X, c.Y, color);
            _miniTex.Apply();
        }

        /// <summary>미니맵 점. 0 주인공, 1 아이, 2 목표(깜빡임), 3 마지막 목적지(정전 때의 차단기).</summary>
        public void SetMinimapDot(int index, bool show, Cell c, Color color, bool blink = false)
        {
            if (_miniTex == null || index < 0 || index >= _dots.Length) return;
            var dot = _dots[index];
            dot.gameObject.SetActive(show);
            if (!show) return;
            if (blink) color.a *= 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));
            dot.color = color;
            var center = new Vector2((c.X + 0.5f) * MiniScale, (c.Y + 0.5f) * MiniScale);
            float r = index == 2 ? 5f : 4f;
            var drt = (RectTransform)dot.transform;
            drt.offsetMin = center - new Vector2(r, r);
            drt.offsetMax = center + new Vector2(r, r);
        }

        public void SetPrompt(string text)
        {
            if (_promptText == null) return;
            text = (MessageOpen || ChoiceOpen || !_hudOn || _clean) ? "" : (text ?? "");
            bool key = text.StartsWith("E ");                                  // E로 할 일이 없는 안내(이미 쓴 물건)는 키 모양 없이 흐리게 보인다(ADR 0026)
            if (key) text = text.Substring(1).TrimStart();                     // "E  살펴보기" → 키 모양 + "살펴보기"
            bool wave = text.EndsWith(" )))");                                 // 아이에게 들리는 물건: 글 뒤에 소리 표시를 붙인다(ADR 0027)
            if (wave) text = text.Substring(0, text.Length - 4);
            if (_promptText.text != text || wave != _promptWaveOn)
            {
                _promptWaveOn = wave;
                _promptText.text = text;
                float left = key ? 98f : 62f;
                if (_promptKey != null) _promptKey.SetActive(key);
                _promptText.color = key ? Ink : Dim;
                ((RectTransform)_promptText.transform).offsetMin = new Vector2(left, 0f);
                float textW = _promptText.preferredWidth;
                if (_promptWave != null)
                {
                    _promptWave.enabled = wave;
                    ((RectTransform)_promptWave.transform).offsetMin = new Vector2(left + textW + 10f, 0f);
                }
                float half = (left + textW + (wave ? 46f : 0f) + 62f) * 0.5f;      // 왼쪽 흐림 + 키 모양 + 글 (+ 소리 표시) + 오른쪽 흐림
                var box = (RectTransform)_promptBox.transform;
                box.offsetMin = new Vector2(-half, box.offsetMin.y);
                box.offsetMax = new Vector2(half, box.offsetMax.y);
            }
            if (_promptBox.activeSelf != (text != "")) _promptBox.SetActive(text != "");
        }

        /// <summary>
        /// 문장을 대사 창에 띄운다. who가 Auto이면 큰따옴표(“)로 시작하는 문장은 아이의 말, 그 밖은 주인공의 독백으로 보고 상반신 그림을 고른다.
        /// </summary>
        public void Say(string text, Action onClose = null, HouseSpeaker who = HouseSpeaker.Auto)
        {
            if (string.IsNullOrEmpty(text)) { onClose?.Invoke(); return; }
            if (who == HouseSpeaker.Auto) who = text.StartsWith("“") ? HouseSpeaker.Child : HouseSpeaker.Player;
            SetPortrait(_portrait, _msgText, who, 28f);
            string speaker = who == HouseSpeaker.Player ? "나" : who == HouseSpeaker.Child ? "아이" : who == HouseSpeaker.Watcher ? "그 사람" : "";
            _nameText.text = speaker;
            var msgRt = (RectTransform)_msgText.transform;                 // 이름이 있으면 대사를 한 줄 내린다
            msgRt.offsetMax = new Vector2(msgRt.offsetMax.x, speaker != "" ? -50f : -24f);
            var nameRt = (RectTransform)_nameText.transform;               // 상반신 그림만큼 밀린 대사와 왼쪽을 맞춘다
            nameRt.offsetMin = new Vector2(msgRt.offsetMin.x, nameRt.offsetMin.y);
            _fullText = text;
            _typed = typeCharsPerSecond > 0f ? 0f : text.Length;
            _tickAt = 0;
            ShowTyped();
            _onClose = onClose;
            _armed = false;
            _msgBox.SetActive(true);
        }

        /// <summary>
        /// 지금까지 찍힌 글자만 보이게 한다. 아직 안 찍힌 글자는 투명하게 넣어 두어 줄바꿈 위치가 처음부터 고정된다.
        /// </summary>
        void ShowTyped()
        {
            int n = Mathf.Clamp(Mathf.FloorToInt(_typed), 0, _fullText.Length);
            _msgText.text = n >= _fullText.Length ? _fullText
                : _fullText.Substring(0, n) + "<color=#00000000>" + _fullText.Substring(n) + "</color>";
        }

        bool Typing => _fullText != null && _typed < _fullText.Length;

        void UpdateTyping()
        {
            if (!MessageOpen || !Typing) return;
            _typed = Mathf.Min(_fullText.Length, _typed + typeCharsPerSecond * Time.unscaledDeltaTime);
            int n = Mathf.FloorToInt(_typed);
            if (n >= _tickAt + typeTickEvery)
            {
                _tickAt = n;
                PlayUi(_uiType, typeTickVolume);
            }
            ShowTyped();
        }

        /// <summary>메뉴·글자 소리를 낼 곳과 소리를 정한다(HouseFlow가 시작할 때 부른다). 없는 소리는 나지 않는다.</summary>
        public void SetSounds(AudioSource source, AudioClip move, AudioClip confirm, AudioClip type)
        {
            _uiSource = source; _uiMove = move; _uiConfirm = confirm; _uiType = type;
        }

        void PlayUi(AudioClip clip, float volume)
        {
            if (_uiSource != null && clip != null) _uiSource.PlayOneShot(clip, volume * uiVolume);
        }

        /// <summary>여러 줄을 차례로 보여 준다(E로 넘김).</summary>
        public void SayLines(string[] lines, Action onClose = null) => SayFrom(lines, 0, onClose);

        void SayFrom(string[] lines, int i, Action onClose)
        {
            if (lines == null || i >= lines.Length) { onClose?.Invoke(); return; }
            Say(lines[i], () => SayFrom(lines, i + 1, onClose));
        }

        /// <summary>사진 클로즈업과 문장을 함께 보여 주고, 닫으면 사진도 닫는다.</summary>
        public void ShowPhoto(Color faceColor, Color bodyColor, string text, Action onClose = null, Sprite picture = null)
        {
            _photoFace.color = faceColor;
            _photoBody.color = bodyColor;
            if (_photoPic != null)
            {
                _photoPic.sprite = picture;
                _photoPic.gameObject.SetActive(picture != null);       // 그림이 있으면 도형 얼굴 위를 덮는다
            }
            _photo.SetActive(true);
            Say(text, () => { _photo.SetActive(false); onClose?.Invoke(); });
        }

        public void Choose(string quote, string a, string b, Action<int> onPick, HouseSpeaker who = HouseSpeaker.None)
        {
            SetPortrait(_choicePortrait, _choiceQuote, who, 28f);
            _choiceQuote.text = quote;
            _choiceItems[0].text = a;
            _choiceItems[1].text = b;
            _choice = 0;                                   // 기본값은 거절 쪽
            _onPick = onPick;
            _armed = false;
            RefreshChoice();
            _choiceBox.SetActive(true);
        }

        /// <summary>장면만 어둡게 한다(0 = 원래 밝기). 글과 창은 가리지 않는다.</summary>
        public void SetDim(float alpha)
        {
            var c = _dim.color; c.a = alpha; _dim.color = c;
        }

        public IEnumerator FadeDim(float to, float duration)
        {
            float from = _dim.color.a;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetDim(Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            SetDim(to);
        }

        public void SetBlack(float alpha)
        {
            var c = _black.color; c.a = alpha; _black.color = c;
        }

        public IEnumerator FadeBlack(float to, float duration)
        {
            float from = _black.color.a;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetBlack(Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            SetBlack(to);
        }

        /// <summary>검게 → 자막 → (가려진 동안 mid) → 밝게. 전체 약 2.2초.</summary>
        /// <summary>날짜 카드. "제목|부제" 꼴이면 '|' 뒤를 가름선 아래 작은 글씨로 보인다.</summary>
        void SetCaption(string text)
        {
            text = text ?? "";
            int bar = text.IndexOf('|');
            _captionText.text = bar >= 0 ? text.Substring(0, bar) : text;
            _captionSub.text = bar >= 0 ? text.Substring(bar + 1) : "";
        }

        public IEnumerator Caption(string text, Action mid)
        {
            SetCaption(text);
            yield return FadeBlack(1f, 0.5f);
            yield return FadeCaption(1f, 0.5f);
            mid?.Invoke();
            yield return new WaitForSecondsRealtime(1.4f);
            yield return FadeCaption(0f, 0.4f);
            yield return FadeBlack(0f, 0.5f);
        }

        /// <summary>
        /// 시작 전 서사 카드. 카드 한 장 = 한 화면, 카드 안의 줄('\n' 구분)은 lineFade초씩 차례로 나타나고 줄 사이 lineGap초 쉰다.
        /// 나타나는 중 E/Space/Enter → 그 카드 전체를 바로 보임. 다 보인 뒤 E → 다음 카드. Esc → 서사 전체 건너뛰기.
        /// 키 입력은 wasPressedThisFrame만 쓰고 단계가 바뀔 때 한 프레임 넘기므로, 한 번 누른 키가 두 단계를 넘기지 않는다.
        /// </summary>
        public IEnumerator IntroCards(string[] cards, float lineFade, float lineGap)
        {
            SetBlack(1f);
            if (cards == null || cards.Length == 0) yield break;
            _intro.SetActive(true);
            bool skip = false;
            foreach (var card in cards)
            {
                if (string.IsNullOrEmpty(card)) continue;
                var lines = card.Replace("\r", "").Split('\n');
                _introHint.text = "Esc  건너뛰기";
                float shown = 0f, gap = 0f;
                while (shown < lines.Length)
                {
                    if (IntroEsc()) { skip = true; break; }
                    if (IntroConfirm()) shown = lines.Length;
                    else if (gap > 0f) gap -= Time.unscaledDeltaTime;
                    else
                    {
                        float before = Mathf.Floor(shown);
                        shown += Time.unscaledDeltaTime / Mathf.Max(0.05f, lineFade);
                        if (Mathf.Floor(shown) > before) { shown = Mathf.Floor(shown); gap = lineGap; }
                    }
                    RenderIntro(lines, shown, 1f);
                    yield return null;
                }
                if (skip) break;
                RenderIntro(lines, lines.Length, 1f);
                _introHint.text = "E  다음        Esc  건너뛰기";
                yield return null;
                while (!IntroConfirm())
                {
                    if (IntroEsc()) { skip = true; break; }
                    yield return null;
                }
                if (skip) break;
                _introHint.text = "";
                for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { RenderIntro(lines, lines.Length, 1f - t / 0.4f); yield return null; }
                _introText.text = "";
                yield return new WaitForSecondsRealtime(0.3f);
            }
            _introText.text = "";
            _introHint.text = "";
            _intro.SetActive(false);
        }

        static bool IntroConfirm()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        }

        static bool IntroEsc()
        {
            var kb = Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
        }

        // 아직 안 나온 줄도 투명 글자로 넣어 두어 카드 높이가 처음부터 고정되게 한다(줄이 나올 때 글이 위아래로 밀리지 않음).
        void RenderIntro(string[] lines, float shown, float cardAlpha)
        {
            var sb = new System.Text.StringBuilder();
            string rgb = Hex2(Ink.r) + Hex2(Ink.g) + Hex2(Ink.b);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) sb.Append("\n\n");
                float a = Mathf.Clamp01(shown - i) * cardAlpha;
                sb.Append("<color=#").Append(rgb).Append(Hex2(a)).Append('>').Append(lines[i]).Append("</color>");
            }
            _introText.text = sb.ToString();
        }

        static string Hex2(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 255f).ToString("X2");

        /// <summary>이미 검은 화면에서 시작하는 자막(오프닝용).</summary>
        public IEnumerator CaptionOnBlack(string text, float hold)
        {
            SetBlack(1f);
            SetCaption(text);
            yield return FadeCaption(1f, 0.4f);
            yield return new WaitForSecondsRealtime(hold);
            yield return FadeCaption(0f, 0.4f);
        }

        /// <summary>결말 화면. art는 endingArt의 순서(0 배웅, 1 빼앗은 불, 2 남은 자리, 3 꺼진 불). 그림이 없으면 검은 바탕이다.</summary>
        public void ShowEnding(string title, string line, string note = "", int art = -1)
        {
            var picture = art >= 0 && art < endingArt.Length ? endingArt[art] : null;
            _endArt.sprite = picture;
            _endArt.enabled = picture != null;
            _endNote.text = note ?? "";
            _msgBox.SetActive(false);
            _choiceBox.SetActive(false);
            SetGoal("");
            _endTitle.text = Spaced(title);
            _endLine.text = line;
            _endShown = 0f;
            _endGroup.alpha = 0f;
            _ending.SetActive(true);
        }

        // ───────────────────────── 입력 ─────────────────────────

        void Update()
        {
            var kb = Keyboard.current;
            UpdateLetterbox();
            UpdateTyping();
            UpdateHud();
            UpdateScare();
            if (kb != null && kb.mKey.wasPressedThisFrame && _miniTex != null && !_pause.activeSelf) _miniRoot.SetActive(!_miniRoot.activeSelf);
            if (!MessageOpen && !ChoiceOpen) return;
            if (kb == null) return;

            bool confirmHeld = kb.eKey.isPressed || kb.spaceKey.isPressed || kb.enterKey.isPressed;
            bool confirm = kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            if (!_armed) { if (!confirmHeld) _armed = true; return; }

            if (MessageOpen)
            {
                if (!confirm) return;
                if (Typing) { _typed = _fullText.Length; ShowTyped(); return; }   // 찍히는 중에 누르면 한 번에 다 보인다
                PlayUi(_uiMove, 0.5f);
                _msgBox.SetActive(false);
                _closedFrame = Time.frameCount;
                var cb = _onClose; _onClose = null;
                cb?.Invoke();
                return;
            }

            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) { if (_choice != 0) PlayUi(_uiMove, 0.7f); _choice = 0; RefreshChoice(); }
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) { if (_choice != 1) PlayUi(_uiMove, 0.7f); _choice = 1; RefreshChoice(); }
            if (kb.escapeKey.wasPressedThisFrame) { _choice = 0; confirm = true; }   // Esc = 거절
            if (!confirm) return;

            PlayUi(_uiConfirm, 0.9f);
            _choiceBox.SetActive(false);
            _closedFrame = Time.frameCount;
            var pick = _onPick; _onPick = null;
            pick?.Invoke(_choice);
        }

        void RefreshChoice()
        {
            for (int i = 0; i < 2; i++) _choiceItems[i].color = i == _choice ? Ink : Dim;
            float y = 66 - _choice * 40;
            var rt = (RectTransform)_choiceSel.transform;
            rt.offsetMin = new Vector2(52, y - 1);
            rt.offsetMax = new Vector2(492, y + 37);
            ((RectTransform)_choiceCursor.transform).anchoredPosition = new Vector2(36, y + 18);
        }

        IEnumerator FadeCaption(float to, float duration)
        {
            float from = _captionText.color.a;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                CaptionAlpha(Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            CaptionAlpha(to);
        }

        void CaptionAlpha(float a)
        {
            var c = _captionText.color; c.a = a; _captionText.color = c;
            c = _captionSub.color; c.a = a; _captionSub.color = c;
            _captionRule.color = new Color(1f, 1f, 1f, a);
        }

        // ───────────────────────── 헬퍼 ─────────────────────────

        /// <summary>
        /// 틀 안에서 왼쪽부터 차는 막대. 채워지는 부분의 RectTransform을 돌려준다(anchorMax.x로 길이를 바꾼다).
        /// icon이 있으면 왼쪽에 놓고 막대를 그만큼 밀어 둔다.
        /// </summary>
        RectTransform Gauge(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color fillColor, Sprite fillSprite, Sprite icon, out GameObject root)
        {
            root = Node(parent, aMin, aMax, oMin, oMax);
            float left = 0f;
            if (icon != null) { Icon(root.transform, icon, new Vector2(0, 0.5f), new Vector2(8, 0)); left = 24f; }   // 아이콘 왼쪽 끝 = 상자 왼쪽 끝
            var frame = Skinned(root.transform, gaugeFrameSkin, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(left, -9), new Vector2(0, 9));
            var inner = Node(frame.transform, Vector2.zero, Vector2.one, new Vector2(2, 6), new Vector2(-2, -6));   // 틀 그림의 어두운 속(높이 6)에 맞춘다
            var fillGo = Node(inner.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = fillGo.AddComponent<Image>();
            fill.sprite = fillSprite;
            if (fillSprite != null) fill.type = Image.Type.Simple;       // 높이 6에 그대로 늘린다(9조각으로 두면 위아래 가장자리가 눌린다)
            fill.color = fillSprite != null ? Color.white : fillColor;
            fill.raycastTarget = false;
            root.SetActive(false);
            return (RectTransform)fillGo.transform;
        }

        /// <summary>9조각 그림을 쓰는 상자. 그림이 없으면 반투명 검정(fillCenter가 false면 아무것도 그리지 않는다).</summary>
        static Image Skinned(Transform parent, Sprite skin, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool fillCenter = true)
        {
            var img = Node(parent, aMin, aMax, oMin, oMax).AddComponent<Image>();
            img.raycastTarget = false;
            if (skin != null)
            {
                img.sprite = skin;
                img.type = Image.Type.Sliced;
                img.fillCenter = fillCenter;
                img.color = Color.white;
            }
            else img.color = fillCenter ? new Color(0.03f, 0.03f, 0.05f, 0.85f) : new Color(0f, 0f, 0f, 0f);
            return img;
        }

        /// <summary>그림 한 장을 원래 크기로 놓는다(UI 그림은 화면 픽셀과 1:1). pos는 anchor에서 그림 가운데까지. 그림이 없으면 보이지 않는다.</summary>
        static Image Icon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, float scale = 1f)
        {
            var img = Node(parent, anchor, anchor, Vector2.zero, Vector2.zero).AddComponent<Image>();
            img.raycastTarget = false;
            img.sprite = sprite;
            var rt = (RectTransform)img.transform;
            rt.sizeDelta = sprite != null ? new Vector2(sprite.rect.width, sprite.rect.height) * scale : new Vector2(16f, 16f);
            rt.anchoredPosition = pos;
            if (sprite == null) img.enabled = false;
            return img;
        }

        /// <summary>키 모양 칸(글자 수에 맞춰 넓어진다). pos는 anchor에서 칸 가운데까지.</summary>
        GameObject Keycap(Transform parent, Vector2 anchor, Vector2 pos, string key)
        {
            var img = Skinned(parent, keycapSkin, anchor, anchor, Vector2.zero, Vector2.zero);
            var rt = (RectTransform)img.transform;
            rt.sizeDelta = new Vector2(Mathf.Max(28f, 16f + key.Length * 11f), 30f);
            rt.anchoredPosition = pos;
            _lastKeyText = Label(img.transform, key, 15, TextAnchor.MiddleCenter, Ink, Vector2.zero, Vector2.one, new Vector2(0, 4), Vector2.zero, false);
            return img.gameObject;
        }

        static GameObject Node(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = oMin; rt.offsetMax = oMax;
            return go;
        }

        /// <summary>대사 창 왼쪽 아래에 놓는 상반신 그림 자리. 창 위로 조금 올라온다.</summary>
        Image Portrait(Transform box, bool right = false)
        {
            var go = right
                ? Node(box, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14 - portraitSize, 6), new Vector2(-14, 6 + portraitSize))
                : Node(box, Vector2.zero, Vector2.zero, new Vector2(14, 6), new Vector2(14 + portraitSize, 6 + portraitSize));
            var img = go.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        /// <summary>말하는 이의 상반신을 보이고, 글이 그림과 겹치지 않게 글의 왼쪽 여백을 옮긴다. 그림이 없으면 이전과 같다.</summary>
        void SetPortrait(Image slot, Text text, HouseSpeaker who, float textLeft)
        {
            if (slot == null) return;
            Sprite s = who == HouseSpeaker.Player ? portraitPlayer
                     : who == HouseSpeaker.Child ? portraitChild
                     : who == HouseSpeaker.Watcher ? portraitWatcher : null;
            slot.sprite = s;
            slot.gameObject.SetActive(s != null);
            if (slot != _portrait) return;                               // 오른쪽에 놓는 그림은 글을 밀지 않는다
            var rt = (RectTransform)text.transform;
            rt.offsetMin = new Vector2(s != null ? 14 + portraitSize + 18 : textLeft, rt.offsetMin.y);
        }

        const float SkinMargin = 16f;   // 창 그림 바깥의 그림자 여백(픽셀). 창의 보이는 면이 지정한 네모와 맞도록 그림을 이만큼 넓혀 깐다

        static GameObject Panel(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = Node(parent, aMin, aMax, oMin, oMax);
            if (s_skin != null)                                          // 창 그림(9조각, 그림자 포함)
            {
                var skin = Node(go.transform, Vector2.zero, Vector2.one, new Vector2(-SkinMargin, -SkinMargin), new Vector2(SkinMargin, SkinMargin)).AddComponent<Image>();
                skin.raycastTarget = false;
                skin.sprite = s_skin;
                skin.type = Image.Type.Sliced;
                return go;
            }
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = new Color(0.03f, 0.03f, 0.05f, 0.88f);
            go.AddComponent<Outline>().effectColor = new Color(0.85f, 0.82f, 0.75f, 0.6f);
            return go;
        }

        Text Label(Transform parent, string text, int size, TextAnchor align, Color color,
                   Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool shadow = true)
        {
            var go = Node(parent, aMin, aMax, oMin, oMax);
            var t = go.AddComponent<Text>();
            if (shadow)                                                  // 글자 아래 그림자(어느 바탕에서도 읽히게)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
                sh.effectDistance = new Vector2(1f, -2f);
            }
            t.font = _font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}

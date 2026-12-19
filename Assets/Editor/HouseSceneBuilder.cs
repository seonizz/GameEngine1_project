using System.Collections.Generic;
using System.IO;
using System.Linq;
using Majungbul.Core;
using Majungbul.House;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴 Majungbul ▸ Build House Prototype
/// 문자 지도(ADR 0006)로 집·마당·창고 회색 박스를 만들고 참조를 연결해 Assets/Scenes/House.unity로 저장한다.
/// 다시 실행하면 씬을 새로 만든다. 조사 문장은 아래 Props 표에서 고친다(단계: 첫날 / 둘째 날 / 사흘째 / 반전 후, 그리고 이름 붙인 d15: 8월 15일).
/// </summary>
public static class HouseSceneBuilder
{
    const string ScenePath = "Assets/Scenes/House.unity";
    // 화면에 보이는 세로 칸 수. 타일 32px 기준 640×360(가로 20칸)의 정수배가 1280×720(2배)·1920×1080(3배)이다(docs/art-plan.md 2절).
    const float ViewCellsHigh = 11.25f;
    const string TemplatePath = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
    const string ArtDir = "Assets/Prototype/Art";
    // 그림·소리 파일이 있으면 그것을 쓰고, 없으면 도형·코드 생성 소리를 그대로 쓴다(docs/art-plan.md 7절, docs/audio-plan.md 7절).
    const string ArtPropsDir = "Assets/Art/Props";      // <소품 id>.png (문은 door.png, 창은 window.png로도 찾는다)
    const string ArtActorsDir = "Assets/Art/Actors";    // player|child|watcher _down|_left|_right|_up .png (_down이 있어야 쓴다), 걷기 _w1·_w2, 아이 앉기 child_sit
    const string ArtTilesDir = "Assets/Art/Tiles";      // floor_tatami|floor_wood|floor_corridor|floor_sill_h|floor_sill_v|floor_tile|floor_entrance|grass|wall_top|wall_front|wall_edge_l|r|t|floor_shade .png
    const string ArtUiDir = "Assets/Art/UI";                 // title.png (타이틀 배경 640×360)
    const string ArtFxDir = "Assets/Art/Fx";                 // emote_alert|emote_question|emote_dots .png (머리 위 표시)
    const string ArtPortraitsDir = "Assets/Art/Portraits";   // player|child|watcher .png (대사 창 상반신)
    const string TitleFontPath = "Assets/Fonts/Diphylleia-Regular.ttf";      // 제목용 글꼴(ADR 0019). 없으면 예전 붓글씨 글꼴을 찾는다
    const string OldTitleFontPath = "Assets/Fonts/EastSeaDokdo-Regular.ttf";
    const string BodyFontPath = "Assets/Fonts/GowunBatang-Regular.ttf";      // 본문 글꼴(ADR 0019). 없으면 Galmuri11   // 있으면 제목·결말 이름 글꼴로 쓴다(docs/research/assets.md)
    const string FontPath = "Assets/Fonts/Galmuri11.ttf";    // 픽셀 글꼴. 메뉴·목표·안내에 쓴다(ADR 0024, docs/research/assets.md)
    const int ArtPixelsPerUnit = 32;
    const float GlobalLight = 0.12f;                         // 전등이 꺼진 곳의 밝기(ADR 0015에서 0.12, ADR 0020에서 0.3: 너무 어두워 가구가 보이지 않았다, ADR 0030에서 0.17 → 0.12: 덜 무섭다는 피드백. 벽·바닥 그림은 ADR 0031에서 밝기 차이를 키웠다)
    const float PlayerLightRadius = 4.8f;                    // 주인공 둘레를 비추는 빛의 반지름(칸). ADR 0020에서 3.6 → 6.5, ADR 0030에서 5.2 → 4.8
    const float PlayerLightInner = 2.2f;                     // 이 반지름 안은 고르게 밝다
    const float PlayerLightIntensity = 0.85f;                // ADR 0030에서 0.9 → 0.85
    static readonly string[] AudioDirs = { "Assets/Audio/Sfx", "Assets/Audio/Ambience", "Assets/Audio/Music" };
    static readonly string[] AudioExts = { ".wav", ".ogg", ".mp3" };
    static readonly string[] FacingNames = { "down", "left", "right", "up" };   // Dir4 순서
    const string LitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
    const string UnlitMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

    // 첫 줄이 맨 위. # 벽 / . 집 바닥 / , 마당 / D 현관문 / E 뒷문 / w 창문 / S 창고 건물
    // 표식: P 첫 등장 Q 사흘째 시작 F 아이 자리 G 불 피우는 자리 V 그것이 서는 자리 Y 내쳐지는 자리 X 대문(출구)
    const string Map =
        "################################################\n" +
        "#,,SSSSSS,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,#\n" +
        "#,,SSSSSS,,,=,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,#\n" +
        "#,,SSSSSS,,,,,,,,,,,Y,,,,,,,,,,,,,,,,,,,,,,,==,#\n" +
        "#,,,,,t,,,,,,,,,a,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,#\n" +
        "#,,,,,,,,,,,,,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,,,,,#\n" +
        "#,,,,,####w###############E#########w#####,,,,,#\n" +
        "#,,,,,#q=....j=#u=.m.#ysz...===#.e.....d=#,,,,,#\n" +
        "#,,,,,#........#.....#.........#.........#,,,,,#\n" +
        "#,,,,,#........#.....#.........#.........#,,,,,#\n" +
        "#,,,,,#....==..#.....#.........#.........w,,,,,#\n" +
        "#,,,,,#....b=..#.....#.........#=........#,,,,,#\n" +
        "#,,,,,#........#.....#.........#i........#,,,,,#\n" +
        "#,,,,,#........#....=#.........#........=#,,,,,#\n" +
        "#,,,,,####.#######.#######.#########.#####,,,,,#\n" +
        "#,,,,,#=......................pM.........#,==,,#\n" +
        "#,,,,,#.............Q....................#,,,,,#\n" +
        "#,,,,,######.###########.#########.####.##,,,,,#\n" +
        "#,,,,,#.xAn...==.#.r.v.....k.c.#.....#..g#,,,,,#\n" +
        "#,,,,,#..........#.............#.....#...#,,,,,#\n" +
        "#,,=,,#..o.......#.............#.....#...#,,,,,#\n" +
        "#,,,,,w................TCF...........#...w,,,,,#\n" +
        "#,,,,,#..........#.............#.....#...#,,=,,#\n" +
        "#,,,,,#..........#...........f.#..P..#..B#,,,,,#\n" +
        "#,,,,,#=.........#=............#=h.==#=..#,,,,,#\n" +
        "#,,,,,##################w#########D#######,,,,,#\n" +
        "#,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,#\n" +
        "#,==,,,,,,,,,,,,,,,,,,,,,,,,=,,,,,,V,,,,,,,,,,,#\n" +
        "#,,,,,,,,,,,,,,,,,,,,,=,,,,,,,,,,GO,L,,,,,,,==,#\n" +
        "#,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,#\n" +
        "#,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,,#\n" +
        "##################################X#############\n";

    const string Blocking = "TCAnocvkrhgpqjbmuszyideStaOLwxfBM=";

    // '=' 는 막힌 칸이다: 두 칸짜리 가구의 나머지 칸(PropExtends)이거나 꾸밈 가구(Decor)가 차지한 칸. 지도 검사가 둘과 지도를 맞춰 본다.
    // 여러 칸짜리 조사 가구: 소품 문자 칸(왼쪽 아래)에서 (열 차이, 행 차이)만큼 떨어진 칸들까지 차지한다. 그림은 소품 칸의 아래 가운데에 맞추고, 한 칸보다 넓으면 오른쪽으로, 높으면 위로 뻗는다.
    static readonly Dictionary<char, Vector2Int[]> PropExtends = new Dictionary<char, Vector2Int[]>
    {
        { 'b', new[] { new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(1, -1) } },   // 이불: 가로 두 칸 × 세로 두 칸(베개가 위)
        { 'i', new[] { new Vector2Int(0, -1) } },    // 아이 이불: 세로 두 칸
        { 'u', new[] { new Vector2Int(1, 0) } },     // 욕조: 가로 두 칸
    };

    /// <summary>조사할 수 없는 꾸밈 가구. (X, Row)는 왼쪽 아래 칸, W는 가로 칸 수. Blocks가 false면 밟고 지나가는 바닥·벽 장식이다.</summary>
    struct DecorDef
    {
        public string Art; public int X, Row, W; public bool Blocks, Flat; public Color Color;
        public DecorDef(string art, int x, int row, int w, bool blocks, bool flat, Color color)
        { Art = art; X = x; Row = row; W = w; Blocks = blocks; Flat = flat; Color = color; }
    }
    static DecorDef Dc(string art, int x, int row, int w = 1) => new DecorDef(art, x, row, w, true, false, C(0.24f, 0.21f, 0.18f));
    static DecorDef Df(string art, int x, int row, int w = 1, bool flat = true) => new DecorDef(art, x, row, w, false, flat, C(0.24f, 0.21f, 0.18f));

    // 그림은 Assets/Art/Props/<Art>.png. 그림이 없으면 막힌 꾸밈 가구는 어두운 네모로 그리고, 밟는 장식은 그리지 않는다.
    static readonly DecorDef[] Decor =
    {
        // 거실
        Dc("plant", 18, 24), Df("rug", 22, 22, 4),
        // 불단방
        Dc("sideboard", 14, 18, 2), Dc("andon", 7, 24),
        // 현관·다용도실·복도
        Dc("umbrella_stand", 32, 24), Dc("shoe_cabinet", 35, 24, 2), Dc("laundry_basket", 38, 24),
        Dc("plant", 7, 15), Df("scroll", 21, 14, 1, false),
        // 안방·욕실
        Dc("tansu", 8, 7), Dc("andon", 14, 7), Dc("laundry_basket", 20, 13),
        // 부엌
        Dc("counter", 28, 7, 2), Dc("fridge", 30, 7),
        // 자녀방
        Dc("randoseru", 40, 7), Dc("toy_box", 40, 13),
        // 마당
        Dc("tree", 44, 3, 2), Dc("tree", 2, 27, 2), Dc("tree", 44, 28, 2),
        Dc("bush", 12, 2), Dc("bush", 44, 22), Dc("bush", 22, 28), Dc("bush", 3, 20),
        Dc("stone_lantern", 28, 27), Dc("barrel", 28, 5), Dc("clothes_pole", 43, 15, 2),
        Df("stepping_stone", 34, 29), Df("stepping_stone", 34, 30),
    };

    struct PropDef
    {
        public string Id; public HousePropKind Kind; public HouseNoise Noise; public Color Color;
        public string D1, D2, D15, D3, After;
        public PropDef(string id, HousePropKind kind, HouseNoise noise, Color color, string d1, string d2 = "", string d3 = "", string after = "", string d15 = "")
        { Id = id; Kind = kind; Noise = noise; Color = color; D1 = d1; D2 = d2; D15 = d15; D3 = d3; After = after; }
    }

    static PropDef P(string id, HousePropKind k, HouseNoise n, Color c, string d1, string d2 = "", string d3 = "", string after = "", string d15 = "")
        => new PropDef(id, k, n, c, d1, d2, d3, after, d15);

    const HousePropKind Ex = HousePropKind.Examine, No = HousePropKind.Noise;
    const HouseNoise Nn = HouseNoise.None;

    static readonly Dictionary<char, PropDef> Props = new Dictionary<char, PropDef>
    {
        // 거실
        { 'T', P("table", Ex, Nn, C(0.36f, 0.26f, 0.16f), "낮은 밥상. 찻잔이 하나 놓여 있다.", "찻잔이 두 개 놓여 있다.", "", "두 번째 찻잔은 그 사람 몫이었다.") },
        { 'C', P("cup", HousePropKind.Cup, Nn, C(0.36f, 0.26f, 0.16f), "아이의 찻잔.") },
        { 'v', P("tv", No, HouseNoise.Static, C(0.10f, 0.10f, 0.11f), "꺼진 텔레비전. 화면에 아무도 비치지 않는다.", "", "꺼진 텔레비전. 화면에 누군가 비친다.", "화면 속 나에게는 얼굴이 없다.") },
        { 'c', P("clock", No, HouseNoise.Chime, C(0.45f, 0.35f, 0.22f), "멈춘 벽시계. 건드리니 종이 한 번 울린다.") },
        { 'r', P("radio", No, HouseNoise.Static, C(0.38f, 0.33f, 0.28f), "낡은 라디오. 잡음이 인다.", "", "", "잡음 사이로 누군가 이름을 부른다. 내 이름이 아니다.") },
        { 'f', P("fan", No, HouseNoise.Clatter, C(0.50f, 0.55f, 0.58f), "낡은 선풍기. 날개가 덜덜 돈다.") },
        { 'k', P("calendar", Ex, Nn, C(0.80f, 0.78f, 0.70f), "8월 달력. 13일과 16일에 동그라미.", "", "16일. 오늘이다.") },
        // 불단 방
        { 'A', P("altar", HousePropKind.Photo, Nn, C(0.40f, 0.27f, 0.17f), "불단. 사진이 엎어져 있다. 아직 세울 때가 아니다.", "", "불단. 엎어진 사진.") },
        { 'n', P("incense", Ex, Nn, C(0.35f, 0.30f, 0.25f), "향이 하나 꽂혀 있다.", "", "새 향이 꽂혀 있다.", "향은 처음부터 하나였다.") },
        { 'x', P("bell", No, HouseNoise.Chime, C(0.62f, 0.50f, 0.22f), "불단의 놋쇠 종. 맑게 한 번 울린다.") },
        { 'o', P("cushion", Ex, Nn, C(0.45f, 0.25f, 0.22f), "방석이 하나 놓여 있다.", "방석 옆에 하나가 더 놓여 있다.", "", "아무도 앉지 않은 방석. 그 사람이 앉을 자리였다.",
            d15: "방석 둘. 하나에는 아무도 앉은 자국이 없다.") },
        // 현관·다용도실·복도
        { 'h', P("shoes", Ex, Nn, C(0.33f, 0.25f, 0.18f), "신발이 한 켤레뿐이다.", "", "현관 밖에 맨발 자국이 있다.", "신은 적 없는 신발. 그 사람 것이다.",
            d15: "어른 신발 한 켤레가 놓였다. 나를 위해 꺼내 둔 걸까.") },
        { 'g', P("washer", No, HouseNoise.Clatter, C(0.62f, 0.64f, 0.64f), "낡은 세탁기. 흔드니 덜컹거린다.") },
        { 'B', P("breaker", No, HouseNoise.Clatter, C(0.30f, 0.33f, 0.31f), "벽의 차단기 함. 뚜껑이 덜컹거린다. 망자의 손으로는 올릴 수 없다.") },
        { 'p', P("phone", No, HouseNoise.Ring, C(0.08f, 0.08f, 0.09f), "검은 전화기. 수화기를 들썩이니 벨이 울린다.") },
        { 'M', P("memo", Ex, Nn, C(0.85f, 0.83f, 0.74f), "전화기 옆 메모. '8월 3일 고별식.' 얼마 전이다. …내가 죽은 날일까.", "", "", "고별식 날짜 옆에 적힌 이름. 내 이름이 아니다.") },
        // 안방
        { 'q', P("closet", No, HouseNoise.Clatter, C(0.30f, 0.22f, 0.16f), "내 옷이 걸려 있다.", "", "", "내 옷이라고 생각했던 옷. 치수가 맞지 않는다.") },
        { 'j', P("family_photo", Ex, Nn, C(0.45f, 0.40f, 0.32f), "오래된 가족사진. 빛이 바래 얼굴이 잘 보이지 않는다.", "", "", "사진 속 어른은 나를 쫓던 그 사람이다.") },
        { 'b', P("futon", Ex, Nn, C(0.55f, 0.55f, 0.60f), "이불이 한 채 깔려 있다.", "이불 옆에 한 채가 더 깔려 있다.", "", "두 번째 이불은 그 사람 자리였다.",
            d15: "이불이 두 채. 두 번째 이불 위에 어른 잠옷이 개켜져 있다.") },
        // 욕실
        { 'm', P("mirror", Ex, Nn, C(0.50f, 0.58f, 0.62f), "거울에 내가 비치지 않는다.", "", "", "비칠 얼굴이 처음부터 없었다.") },
        { 'u', P("tub", No, HouseNoise.Water, C(0.55f, 0.62f, 0.66f), "물이 반쯤 찬 욕조. 수면이 흔들린다.") },
        // 부엌
        { 's', P("sink", No, HouseNoise.Water, C(0.55f, 0.57f, 0.58f), "그릇이 하나뿐이다.", "그릇이 둘이다.", "", "젓가락 꽂힌 밥은, 그 사람 몫의 상이었다.",
            d15: "그릇이 둘. 하나에는 밥이 소복이 담겨 있고, 젓가락이 꽂혀 있다.") },
        { 'z', P("kettle", No, HouseNoise.Clatter, C(0.40f, 0.40f, 0.42f), "가스레인지 위 주전자. 뚜껑이 달그락거린다.") },
        { 'y', P("cupboard", No, HouseNoise.Clatter, C(0.42f, 0.32f, 0.22f), "찻잔 두 개가 놓였던 자국. 하나는 오래 쓰지 않았다.") },
        // 자녀 방
        { 'd', P("desk", Ex, Nn, C(0.40f, 0.30f, 0.20f), "펼친 수첩. '8월 13일, 마중불.'", "수첩. '어젯밤, 찻잔이 움직였다.'", "수첩. '오늘 밤 보내 드린다.'", "수첩 맨 앞장. '돌아오시면 제일 먼저 문 열어 드릴게요.'",
            d15: "수첩. '어젯밤 누가 문을 두드렸다. 열어 주고 싶었는데, 집 안에서 자꾸 무언가가 나를 불렀다.'") },
        { 'i', P("child_futon", Ex, Nn, C(0.60f, 0.55f, 0.50f), "아이의 이불.") },
        { 'e', P("bookshelf", No, HouseNoise.Clatter, C(0.35f, 0.25f, 0.18f), "책장. 그림책 한 권이 떨어진다.") },
        // 마당·창고
        { 'a', P("bucket", No, HouseNoise.Clatter, C(0.45f, 0.45f, 0.48f), "빈 양동이. 걷어차니 요란하게 구른다.") },
        { 't', P("trunk", HousePropKind.Trunk, HouseNoise.Clatter, C(0.36f, 0.27f, 0.18f), "창고 앞 낡은 상자. 이 집에 원래 있던 물건 같다.") },
        { 'O', P("fire", HousePropKind.Fire, Nn, C(0.30f, 0.27f, 0.25f), "") },
        { 'L', P("lantern", HousePropKind.Lantern, Nn, C(0.35f, 0.30f, 0.22f), "꺼진 낡은 등롱.") },
        // 문
        { 'D', P("door_front", HousePropKind.Door, HouseNoise.Clatter, C(0.20f, 0.16f, 0.13f), "현관문. 망자는 스스로 문을 열 수 없다.") },
        { 'E', P("door_back", HousePropKind.Door, HouseNoise.Clatter, C(0.20f, 0.16f, 0.13f), "뒷문. 망자는 스스로 문을 열 수 없다.") },
    };

    // 창문: 칸 위치로 이름을 붙인다(둘째 날 노크 순서에 쓰는 이름 포함).
    static readonly Dictionary<Vector2Int, string> WindowIds = new Dictionary<Vector2Int, string>
    {
        { new Vector2Int(10, 6), "window_master" }, { new Vector2Int(36, 6), "window_child_top" },
        { new Vector2Int(6, 21), "window_altar" }, { new Vector2Int(41, 10), "window_child" },
        { new Vector2Int(41, 21), "window_utility" }, { new Vector2Int(24, 25), "window_living" },
    };

    static Sprite _square, _circle, _ring;
    static int _artUsed;
    static readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();   // 같은 그림을 여러 번 가져오지 않게
    static Material _lit, _unlit;

    [MenuItem("Majungbul/Build House Prototype")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("House 씬 다시 만들기", $"{ScenePath} 가 이미 있습니다. 지우고 새로 만들까요?", "새로 만들기", "취소"))
            return;

        PrepareSprites();
        _artUsed = 0;
        _artCache.Clear();
        _lit = AssetDatabase.LoadAssetAtPath<Material>(LitMatPath);
        _unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        Scene scene;
        if (File.Exists(TemplatePath) && AssetDatabase.CopyAsset(TemplatePath, ScenePath))
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        else
            scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var map = new GridMap(Map, Blocking);

        // ── 바닥·벽·창고 ──
        var tiles = new GameObject("Tiles").transform;
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
        {
            var c = new Cell(x, y);
            int row = map.Height - 1 - y;
            char ch = map.TileAt(c);
            var center = new Vector2(x + 0.5f, y + 0.5f);
            bool border = x == 0 || y == 0 || x == map.Width - 1 || y == map.Height - 1;
            if (ch == '#')
            {
                // 집 안쪽 벽: 남쪽(화면 아래)이 벽이 아니면 벽의 앞면이 보이는 칸이다. 바깥 울타리는 도형 그대로.
                bool front = !border && map.TileAt(new Cell(x, y - 1)) != '#';
                var wallArt = border ? null : Art(ArtTilesDir, front ? "wall_front" : "wall_top");
                if (wallArt != null) ArtTile("Wall", tiles, wallArt, center, 1);
                else Shape("Wall", tiles, _square, center, Vector2.one, border ? C(0.06f, 0.07f, 0.06f) : C(0.10f, 0.09f, 0.08f), 1);
                if (!border)                                                             // 벽 윤곽선(ADR 0031): 옆·위 칸이 벽이 아닌 쪽에 밝은 선
                {
                    if (!WallLike(map, x - 1, y)) Overlay("WallEdge", tiles, "wall_edge_l", center, 2);
                    if (!WallLike(map, x + 1, y)) Overlay("WallEdge", tiles, "wall_edge_r", center, 2);
                    if (!WallLike(map, x, y + 1)) Overlay("WallEdge", tiles, "wall_edge_t", center, 2);
                }
            }
            else if (ch == 'S') Shape("Shed", tiles, _square, center, Vector2.one, C(0.17f, 0.13f, 0.10f), 1);
            else
            {
                bool outside = ch == ',' || IsOutsideMarker(map, c) || (ch == '=' && !InHouse(x, row));
                string kind = FloorKind(x, row, outside);
                if (!outside && ch != 'w' && InHouse(x, row) && Rooms.NameAt(x, row) == null)   // 방에 속하지 않는 집 안 칸 = 벽 사이의 문틈(ADR 0031)
                {
                    bool sideways = map.TileAt(new Cell(x, y + 1)) == '#' && map.TileAt(new Cell(x, y - 1)) == '#';   // 세로 벽에 난 문틈
                    string sill = sideways ? "floor_sill_v" : "floor_sill_h";
                    if (Art(ArtTilesDir, sill) != null) kind = sill;
                }
                var floorArt = Art(ArtTilesDir, kind);
                if (!border && map.TileAt(new Cell(x, y + 1)) == '#') Overlay("WallShade", tiles, "floor_shade", center, 1);   // 벽 앞면 바로 아래의 그림자
                if (floorArt != null) ArtTile("Floor", tiles, floorArt, center, 0);
                else Shape("Floor", tiles, _square, center, Vector2.one * 0.98f, FloorColor(x, row, outside), 0);
            }
        }

        // ── 가구·물건 ──
        var propsRoot = new GameObject("Props").transform;
        var props = new List<HouseProp>();
        foreach (var kv in Props)
            foreach (var cell in map.Markers(kv.Key))
                props.Add(MakeProp(kv.Value, kv.Value.Id, cell, propsRoot, map.Height));
        foreach (var cell in map.Markers('w'))
        {
            WindowIds.TryGetValue(new Vector2Int(cell.X, map.Height - 1 - cell.Y), out var wid);
            var def = P(wid ?? "window", HousePropKind.Window, HouseNoise.Knock, C(0.22f, 0.27f, 0.36f),
                "창밖은 어둡다.", "창밖에 누군가 서 있다. 나를 보는 게 아니다.", "창밖으로 송별불이 보인다.");
            // 세로로 선 벽(위아래 칸이 벽)의 창은 위에서 내려다본 좁은 창틀 그림을 쓴다. 가로 벽의 창은 정면 그림.
            bool sideWall = map.TileAt(new Cell(cell.X, cell.Y + 1)) == '#' && map.TileAt(new Cell(cell.X, cell.Y - 1)) == '#';
            props.Add(MakeProp(def, def.Id, cell, propsRoot, map.Height, sideWall ? "window_side" : "window"));
        }

        // ── 꾸밈 가구(조사할 수 없음) ──
        var decorRoot = new GameObject("Decor").transform;
        foreach (var d in Decor)
        {
            int cy = map.Height - 1 - d.Row;
            var art = Art(ArtPropsDir, d.Art);
            if (art == null && !d.Blocks) continue;
            var go = Empty(d.Art, decorRoot, new Vector2(d.X + 0.5f, cy + 0.5f));
            if (art != null) ArtShape("Base", go.transform, art, d.Flat ? 2 : 5);
            else Shape("Base", go.transform, _square, new Vector2((d.W - 1) * 0.5f, 0f), new Vector2(d.W - 0.12f, 0.88f), d.Color, 5);
            if (!d.Flat) ApplyDepth(go, cy, map.Height);
        }

        // ── 인물 ──
        var playerGo = Character("Player", map, 'P', C(0.78f, 0.86f, 1f), C(0.07f, 0.06f, 0.06f), out var playerFace, out var playerBody);
        var player = playerGo.AddComponent<HousePlayer>();
        var playerLight = AddPointLight(playerGo, C(1f, 0.64f, 0.38f), PlayerLightRadius, PlayerLightIntensity);   // 주인공 둘레는 어디서나 보인다(ADR 0020)
        playerLight.pointLightInnerRadius = PlayerLightInner;
        SetFloat(playerGo.AddComponent<HouseFlicker>(), "amount", 0.07f);        // 손에 든 불처럼 아주 조금 흔들린다(ADR 0022)
        var childGo = Character("Child", map, 'F', C(0.62f, 0.45f, 0.35f), C(0.07f, 0.06f, 0.06f), out var childFace, out var childBody);
        var child = childGo.AddComponent<HouseChild>();
        AddPointLight(childGo, C(1f, 0.7f, 0.45f), 3.2f, 0.6f);                   // 산 사람의 온기. 정전 때도 아이가 어디 있는지 보인다
        var watcherGo = Character("Watcher", map, 'V', C(0.07f, 0.06f, 0.07f), C(0.85f, 0.82f, 0.78f), out var watcherFace, out var watcherBody);
        var watcherMark = Shape("Mark", watcherGo.transform, _square, new Vector2(0, -0.08f), new Vector2(0.56f, 0.12f), C(0.55f, 0.12f, 0.12f), 22);   // 사진과 같은 붉은 띠
        var watcher = watcherGo.AddComponent<HouseNpc>();
        ApplyActorArt(player, playerBody, playerFace, "player");
        ApplyActorArt(child, childBody, childFace, "child");
        if (ApplyActorArt(watcher, watcherBody, watcherFace, "watcher")) watcherMark.enabled = false;   // 붉은 띠는 그림에 그려져 있다

        // ── 카메라·조명 ──
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
            cam = camGo.GetComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = ViewCellsHigh / 2f;                                    // 16:9에서 가로 20칸 × 세로 11.25칸
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var houseCam = cam.GetComponent<HouseCamera>();
        if (houseCam == null) houseCam = cam.gameObject.AddComponent<HouseCamera>();   // Unity 객체는 ?? 대신 == null로 검사
        var post = cam.GetComponent<HousePost>();                                    // 화면 후처리(ADR 0014). Volume은 실행할 때 코드로 만든다
        if (post == null) post = cam.gameObject.AddComponent<HousePost>();
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (l.lightType != Light2D.LightType.Global) continue;
            l.intensity = GlobalLight;                                               // 전등이 꺼진 방의 밝기. 방 조명(HouseRoomLights)이 그 위에 더해진다
            l.color = C(0.72f, 0.3f, 0.26f);                                          // 검붉은 어둠(ADR 0022. 전에는 푸른 어둠)
        }

        // ── 관리자 ──
        var flowGo = new GameObject("HouseFlow");
        var sfx = flowGo.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        var amb = flowGo.AddComponent<AudioSource>();
        amb.playOnAwake = false;
        amb.volume = 0.6f;
        var music = flowGo.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.volume = 0f;                                                           // HouseFlow가 곡을 바꿀 때 키운다
        var bank = flowGo.AddComponent<HouseSoundBank>();
        int soundCount = FillSoundBank(bank);
        var flow = flowGo.AddComponent<HouseFlow>();
        var ui = new GameObject("HouseUI").AddComponent<HouseUI>();
        // 대사 창 상반신과 글꼴(파일이 있을 때만). 상반신은 UI 그림이라 기준점·PPU는 쓰이지 않는다.
        var titleArt = Art(ArtUiDir, "title"); if (titleArt != null) Set(ui, "titleArt", titleArt);
        var endings = new Object[] { Art(ArtUiDir, "ending_farewell"), Art(ArtUiDir, "ending_stolen"), Art(ArtUiDir, "ending_gaveway"), Art(ArtUiDir, "ending_fireout") };
        SetArray(ui, "endingArt", endings);                                  // 결말 그림 4장(없는 것은 비워 둔다)
        // 놀람·컷인 그림(ADR 0021): 0 얼굴, 1 창밖의 형체, 2 뻗는 손. 도트가 아닌 그림이라 UI 그림처럼 부드럽게 가져온다
        var scares = new Object[] { UiPicture("scare_face", true), UiPicture("cg_window", true), UiPicture("scare_reach", true) };   // 해상도를 낮춘 도트풍 그림(ADR 0030): 점이 번지지 않게
        SetArray(ui, "scareArt", scares);
        SetSkin(ui, "titleLogo", "title_logo", 0, 0, 0, 0);                  // 타이틀 로고(tools/art/draw_logo.py)
        // UI 한 벌(ADR 0017·0018, tools/art/draw_ui.py). 9조각 테두리는 왼쪽·아래·오른쪽·위 순서(그림 픽셀)
        SetSkin(ui, "windowSkin", "window", 48, 48, 48, 48);
        SetSkin(ui, "frameSkin", "frame", 20, 20, 20, 20);
        SetSkin(ui, "keycapSkin", "keycap", 9, 11, 9, 9);
        SetSkin(ui, "bannerSkin", "banner", 80, 10, 80, 10);
        SetSkin(ui, "bannerLeftSkin", "banner_left", 16, 8, 120, 8);
        SetSkin(ui, "selectSkin", "select", 24, 8, 140, 8);
        SetSkin(ui, "gaugeFrameSkin", "gauge_frame", 9, 9, 9, 9);
        SetSkin(ui, "gaugeFillSkin", "gauge_fill", 5, 5, 5, 5);
        SetSkin(ui, "cursorSprite", "cursor", 0, 0, 0, 0);
        SetSkin(ui, "pipOnSprite", "pip_on", 0, 0, 0, 0);
        SetSkin(ui, "pipOffSprite", "pip_off", 0, 0, 0, 0);
        SetSkin(ui, "fireIcon", "icon_fire", 0, 0, 0, 0);
        SetSkin(ui, "arrowSprite", "arrow", 0, 0, 0, 0);
        SetSkin(ui, "moreSprite", "more", 0, 0, 0, 0);
        SetSkin(ui, "dividerSprite", "divider", 0, 0, 0, 0);
        SetSkin(ui, "shadeSprite", "shade", 0, 0, 0, 0);
        var pPlayer = Art(ArtPortraitsDir, "player"); if (pPlayer != null) Set(ui, "portraitPlayer", pPlayer);
        var pChild = Art(ArtPortraitsDir, "child"); if (pChild != null) Set(ui, "portraitChild", pChild);
        var pWatcher = Art(ArtPortraitsDir, "watcher"); if (pWatcher != null) Set(ui, "portraitWatcher", pWatcher);
        var uiFont = File.Exists(BodyFontPath) ? AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath)
                   : File.Exists(FontPath) ? AssetDatabase.LoadAssetAtPath<Font>(FontPath) : null;
        if (uiFont != null) Set(ui, "fontAsset", uiFont);
        var titleFont = File.Exists(TitleFontPath) ? AssetDatabase.LoadAssetAtPath<Font>(TitleFontPath)
                      : File.Exists(OldTitleFontPath) ? AssetDatabase.LoadAssetAtPath<Font>(OldTitleFontPath) : null;
        if (titleFont != null) Set(ui, "titleFontAsset", titleFont);
        if (File.Exists(FontPath))                                           // 픽셀 글꼴(ADR 0024): 메뉴·목표·안내에 쓴다. 글자 가장자리를 흐리지 않게 가져온다
        {
            var fontImp = AssetImporter.GetAtPath(FontPath) as TrueTypeFontImporter;
            if (fontImp != null && fontImp.fontRenderingMode != FontRenderingMode.HintedRaster)
            {
                fontImp.fontRenderingMode = FontRenderingMode.HintedRaster;
                fontImp.SaveAndReimport();
            }
            var pixelFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (pixelFont != null) Set(ui, "uiFontAsset", pixelFont);
        }
        var fx = new GameObject("HouseFx").AddComponent<HouseFx>();
        Set(fx, "ringSprite", _ring);
        Set(fx, "dotSprite", _circle);
        var eAlert = Art(ArtFxDir, "emote_alert"); if (eAlert != null) Set(fx, "emoteAlert", eAlert);
        var eQuestion = Art(ArtFxDir, "emote_question"); if (eQuestion != null) Set(fx, "emoteQuestion", eQuestion);
        var eDots = Art(ArtFxDir, "emote_dots"); if (eDots != null) Set(fx, "emoteDots", eDots);
        if (_unlit != null) Set(fx, "material", _unlit);

        // ── 참조 연결 ──
        SetString(flow, "mapText", Map);
        SetString(flow, "blockingChars", Blocking);
        Set(flow, "player", player);
        Set(flow, "child", child);
        Set(flow, "watcher", watcher);
        Set(flow, "ui", ui);
        Set(flow, "cam", houseCam);
        SetArray(flow, "props", props.Cast<Object>().ToArray());
        Set(flow, "sfx", sfx);
        Set(flow, "ambience", amb);
        Set(flow, "music", music);
        Set(flow, "sounds", bank);
        Set(flow, "fx", fx);
        Set(flow, "post", post);

        // 길 안내 표시(ADR 0020): 정전 때 "지금 울릴 물건"을 비추는 빛 + 퍼지는 고리 + 물건 위의 마름모. 조명 없는 재질이라 어둠 속에서도 보인다
        var beaconGo = Empty("GuideBeacon", null, Vector2.zero);
        var beacon = beaconGo.AddComponent<HouseBeacon>();
        var beaconGlow = AddPointLight(beaconGo, C(1f, 0.82f, 0.5f), 2.8f, 0f);
        beaconGlow.enabled = false;
        var beaconRing = Shape("Ring", beaconGo.transform, _ring, Vector2.zero, Vector2.one, new Color(1f, 0.82f, 0.5f, 0f), 940);
        var beaconMarkRoot = Empty("Mark", beaconGo.transform, new Vector2(0f, 1.15f));
        var beaconBack = Shape("Back", beaconMarkRoot.transform, _square, Vector2.zero, Vector2.one * 0.34f, new Color(0.05f, 0.05f, 0.08f, 0f), 941);
        var beaconGem = Shape("Gem", beaconMarkRoot.transform, _square, Vector2.zero, Vector2.one * 0.22f, new Color(1f, 0.82f, 0.5f, 0f), 942);
        beaconBack.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        beaconGem.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        foreach (var sr in new[] { beaconRing, beaconBack, beaconGem })
        {
            if (_unlit != null) sr.sharedMaterial = _unlit;
            sr.enabled = false;
        }
        Set(beacon, "glow", beaconGlow);
        Set(beacon, "ring", beaconRing);
        Set(beacon, "markRoot", beaconMarkRoot.transform);
        Set(beacon, "mark", beaconGem);
        Set(beacon, "markBack", beaconBack);
        Set(flow, "beacon", beacon);

        // 방 조명(ADR 0015): 방 구역(Core.Rooms)마다 네모난 조명 하나. 켜고 끄는 것은 HouseRoomLights가 한다
        var lightsRoot = Empty("RoomLights", null, Vector2.zero);
        var roomLights = lightsRoot.AddComponent<HouseRoomLights>();
        var roomLightList = new List<Object>();
        int mapRows = new GridMap(Map, Blocking).Height;
        for (int i = 0; i < Rooms.Count; i++)
        {
            Rooms.Get(i, out int rx0, out int rr0, out int rx1, out int rr1, out string roomName);
            // 벽 안쪽 바닥에서 사방으로 0.6칸 넓힌다. 위쪽은 북쪽 벽에 붙은 가구·창문 그림까지 닿게 1.6칸
            float wx0 = rx0 - 0.6f, wx1 = rx1 + 1.6f, wy0 = (mapRows - 1 - rr1) - 0.6f, wy1 = (mapRows - 1 - rr0) + 2.2f;
            var lightGo = Empty(HouseRoomLights.Prefix + roomName, lightsRoot.transform, new Vector2((wx0 + wx1) * 0.5f, (wy0 + wy1) * 0.5f));
            var rl = lightGo.AddComponent<Light2D>();
            rl.lightType = Light2D.LightType.Freeform;
            float hw = (wx1 - wx0) * 0.5f, hh = (wy1 - wy0) * 0.5f;
            rl.SetShapePath(new[] { new Vector3(-hw, -hh, 0f), new Vector3(hw, -hh, 0f), new Vector3(hw, hh, 0f), new Vector3(-hw, hh, 0f) });
            rl.shapeLightFalloffSize = 0.5f;
            rl.intensity = 0f;
            roomLightList.Add(rl);
        }
        SetArray(roomLights, "lights", roomLightList.ToArray());
        Set(flow, "roomLights", roomLights);

        Set(player, "flow", flow);
        Set(player, "faceMarker", playerFace);
        Set(child, "faceMarker", childFace);
        Set(child, "player", player);
        Set(watcher, "faceMarker", watcherFace);
        Set(watcher, "player", player);
        Set(houseCam, "target", playerGo.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        Selection.activeGameObject = flowGo;
        Debug.Log($"[Majungbul] 파일로 넣은 그림 {_artUsed}개, 소리 {soundCount}개를 연결했다. 나머지는 도형·코드 생성 소리를 쓴다.");
        Debug.Log("[Majungbul] House 씬 생성 완료 → Play. 방향키 이동, Shift 달리기, E 조사, R 처음부터. 오프닝은 E로 건너뛸 수 있습니다.");
    }

    // ───────────────────────── 소품 만들기 ─────────────────────────

    static bool InHouse(int x, int row) => x >= 6 && x <= 41 && row >= 6 && row <= 25;

    /// <summary>가구에 달린 그림들의 그리는 순서를 칸의 깊이에 맞춘다(같은 가구 안의 앞뒤 순서는 유지). 인물과 같은 식(HouseActor.DepthOrder)이다.</summary>
    static void ApplyDepth(GameObject go, int cellY, int mapHeight)
    {
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>())
            sr.sortingOrder = HouseActor.DepthOrder(mapHeight, cellY, Mathf.Clamp(sr.sortingOrder - 5, 0, 4));
    }

    static HouseProp MakeProp(PropDef def, string id, Cell cell, Transform root, int mapHeight, string windowArt = "window")
    {
        var go = Empty(id, root, new Vector2(cell.X + 0.5f, cell.Y + 0.5f));
        // 그림 파일이 있으면 도형 대신 쓴다. 문은 닫힌 문 그림(Slab)을 바꾸므로 여기서는 도형을 둔다.
        // 찻잔 칸은 밥상이 이어진 칸이다: 바탕은 밥상 그림, 찻잔은 그 위에 따로 올린다.
        var art = def.Kind == HousePropKind.Door ? null : Art(ArtPropsDir, def.Kind == HousePropKind.Cup ? "table" : id);
        if (art == null && def.Kind == HousePropKind.Window) art = Art(ArtPropsDir, windowArt);
        if (art == null && def.Kind == HousePropKind.Window) art = Art(ArtPropsDir, "window");
        var baseSr = art != null
            ? ArtShape("Base", go.transform, art, 5)
            : Shape("Base", go.transform, _square, Vector2.zero, Vector2.one * (def.Kind == HousePropKind.Window ? 1f : 0.88f), def.Color, 5);
        Transform visual = null;
        Light2D light = null;

        switch (def.Kind)
        {
            case HousePropKind.Cup:
                visual = Empty("CupVisual", go.transform, Vector2.zero).transform;
                var cupArt = Art(ArtPropsDir, "cup");
                if (cupArt != null) Shape("Cup", visual, cupArt, new Vector2(0f, -0.12f), Vector2.one, Color.white, 7);
                else Shape("Cup", visual, _circle, Vector2.zero, Vector2.one * 0.3f, C(0.92f, 0.90f, 0.84f), 7);
                break;
            case HousePropKind.Photo:
                visual = Empty("PhotoVisual", go.transform, new Vector2(0, 0.05f)).transform;
                visual.localRotation = Quaternion.Euler(0, 0, 90f);                  // 엎어진 사진
                Shape("Frame", visual, _square, Vector2.zero, new Vector2(0.36f, 0.46f), C(0.15f, 0.13f, 0.12f), 7);
                Shape("Paper", visual, _square, Vector2.zero, new Vector2(0.26f, 0.34f), C(0.78f, 0.75f, 0.68f), 8);
                break;
            case HousePropKind.Fire:
                visual = Empty("Flame", go.transform, Vector2.zero).transform;
                var flameFrames = Frames(ArtFxDir, "flame_", 4);                     // 그린 불꽃 4장(tools/art/draw_fx.py). 없으면 도형
                if (flameFrames != null) AddAnim(visual, flameFrames, 9, 9f);
                else
                {
                    Shape("Outer", visual, _circle, Vector2.zero, Vector2.one * 0.6f, C(0.95f, 0.52f, 0.18f), 8);
                    Shape("Inner", visual, _circle, Vector2.zero, Vector2.one * 0.3f, C(1f, 0.86f, 0.45f), 9);
                }
                light = AddPointLight(go, C(1f, 0.55f, 0.25f), 6f, 1.5f);
                go.AddComponent<HouseFlicker>();                                     // 불빛이 불규칙하게 흔들린다
                break;
            case HousePropKind.Lantern:
                visual = Empty("LanternFlame", go.transform, Vector2.zero).transform;
                var lanternFrames = Frames(ArtFxDir, "lantern_lit_", 2);             // 불 켜진 등롱(등롱 그림 위에 그대로 겹친다)
                if (lanternFrames != null) AddAnim(visual, lanternFrames, 9, 3f);
                else Shape("Glow", visual, _circle, Vector2.zero, Vector2.one * 0.35f, C(1f, 0.85f, 0.5f), 8);
                light = AddPointLight(go, C(1f, 0.82f, 0.5f), 4.5f, 1.2f);
                go.AddComponent<HouseFlicker>();
                break;
            case HousePropKind.Door:
                var doorArt = Art(ArtPropsDir, id);
                if (doorArt == null) doorArt = Art(ArtPropsDir, "door");
                visual = doorArt != null
                    ? ArtShape("Slab", go.transform, doorArt, 6).transform
                    : Shape("Slab", go.transform, _square, Vector2.zero, new Vector2(1f, 0.5f), C(0.38f, 0.27f, 0.18f), 6).transform;
                break;
        }
        if (def.Id == "table")                                                       // 아이가 내놓는 두 번째 찻잔
        {
            visual = Empty("Cup2", go.transform, Vector2.zero).transform;
            var cup2Art = Art(ArtPropsDir, "cup");
            if (cup2Art != null) Shape("Cup", visual, cup2Art, new Vector2(0.15f, -0.08f), Vector2.one, Color.white, 7);
            else Shape("Cup", visual, _circle, new Vector2(0.15f, 0.1f), Vector2.one * 0.28f, C(0.92f, 0.90f, 0.84f), 7);
        }

        ApplyDepth(go, cell.Y, mapHeight);                                           // 소리 고리(아래)는 깊이와 상관없이 맨 위

        var prop = go.AddComponent<HouseProp>();
        SetString(prop, "id", id);
        SetEnum(prop, "kind", (int)def.Kind);
        SetEnum(prop, "noise", (int)def.Noise);
        SetString(prop, "day1Text", def.D1);
        SetString(prop, "day2Text", def.D2);
        SetString(prop, "day15Text", def.D15);
        SetString(prop, "day3Text", def.D3);
        SetString(prop, "afterText", def.After);
        if (visual != null) Set(prop, "visual", visual);
        if (def.Kind == HousePropKind.Window) Set(prop, "flash", baseSr);
        if (light != null) Set(prop, "lightSource", light);
        // 소리 나는 물건: 가까이 가면 퍼지는 파동 고리(ADR 0010). 어둠 속에서도 보이게 조명 없는 재질을 쓴다.
        if (def.Kind == HousePropKind.Noise || def.Kind == HousePropKind.Door || def.Kind == HousePropKind.Trunk)
        {
            var ring = Shape("SoundHint", go.transform, _ring, Vector2.zero, Vector2.one, new Color(1f, 0.93f, 0.75f, 0f), 900);
            if (_unlit != null) ring.sharedMaterial = _unlit;
            ring.enabled = false;
            Set(prop, "hint", ring);
        }
        return prop;
    }

    // ───────────────────────── 헬퍼 ─────────────────────────

    static bool IsOutsideMarker(GridMap map, Cell c)
    {
        // 표식 칸(G, V, X 등)은 주변이 마당이면 마당 색으로 칠한다
        for (int i = 0; i < 4; i++) if (map.TileAt(c + Dir4Util.Delta((Dir4)i)) == ',') return "GVXYLOta".IndexOf(map.TileAt(c)) >= 0;
        return false;
    }

    /// <summary>벽 윤곽선을 그릴 때 벽으로 치는 칸: 벽, 그리고 벽에 박힌 창·문(그 사이에는 선을 긋지 않는다).</summary>
    static bool WallLike(GridMap map, int x, int y)
    {
        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) return true;
        char ch = map.TileAt(new Cell(x, y));
        return ch == '#' || ch == 'w' || ch == 'D' || ch == 'E';
    }

    /// <summary>타일 위에 얹는 투명 그림(벽 윤곽선·벽 아래 그림자). 그림 파일이 없으면 아무것도 하지 않는다.</summary>
    static void Overlay(string name, Transform parent, string art, Vector2 center, int order)
    {
        var sprite = Art(ArtTilesDir, art);
        if (sprite != null) ArtTile(name, parent, sprite, center, order);
    }

    /// <summary>바닥 그림 파일 이름(Assets/Art/Tiles). 구역 나눔은 FloorColor와 같다.</summary>
    static string FloorKind(int x, int row, bool outside)
    {
        if (outside) return "grass";
        if (row == 15 || row == 16) return File.Exists(ArtTilesDir + "/floor_corridor.png") ? "floor_corridor" : "floor_wood";   // 복도(ADR 0031: 방 마루와 다른 바닥)
        if (row >= 18 && x >= 32 && x <= 36) return "floor_entrance";                  // 현관
        if (row <= 13 && x >= 16 && x <= 20) return "floor_tile";                      // 욕실
        if (row >= 18 && x >= 38) return "floor_tile";                                 // 다용도실
        if (row >= 18 && x >= 18 && x <= 30) return "floor_wood";                      // 거실
        if (row <= 13 && x >= 22 && x <= 30) return "floor_wood";                      // 부엌
        return "floor_tatami";
    }

    static Color FloorColor(int x, int row, bool outside)
    {
        if (outside) return C(0.11f, 0.14f, 0.10f);                                  // 마당 풀밭
        if (row == 15 || row == 16) return C(0.27f, 0.20f, 0.14f);                    // 복도: 마루
        if (row >= 18 && x >= 32 && x <= 36) return C(0.22f, 0.22f, 0.21f);          // 현관: 흙바닥
        if (row <= 13 && x >= 16 && x <= 20) return C(0.30f, 0.33f, 0.34f);          // 욕실: 타일
        if (row >= 18 && x >= 38) return C(0.30f, 0.33f, 0.34f);                     // 다용도실: 타일
        if (row >= 18 && x >= 18 && x <= 30) return C(0.30f, 0.23f, 0.16f);          // 거실: 마루
        if (row <= 13 && x >= 22 && x <= 30) return C(0.30f, 0.23f, 0.16f);          // 부엌: 마루
        return C(0.26f, 0.27f, 0.18f);                                              // 다다미
    }

    static GameObject Character(string name, GridMap map, char marker, Color body, Color faceColor, out Transform face, out SpriteRenderer bodySr)
    {
        map.TryMarker(marker, out var cell);
        var root = Empty(name, null, new Vector2(cell.X + 0.5f, cell.Y + 0.5f));
        bodySr = Shape("Body", root.transform, _circle, Vector2.zero, Vector2.one * 0.78f, body, 20);
        face = Shape("Face", root.transform, _circle, new Vector2(0, -0.28f), Vector2.one * 0.2f, faceColor, 23).transform;
        return root;
    }

    // ───────────────────────── 파일로 넣은 그림·소리 ─────────────────────────

    /// <summary>dir/name.png가 있으면 가져오기 설정을 규격(PPU 32, Point, 압축 없음, 기준점 아래 가운데)에 맞추고 돌려준다. 없으면 null.</summary>
    static Sprite Art(string dir, string name)
    {
        string path = dir + "/" + name + ".png";
        if (_artCache.TryGetValue(path, out var cached)) return cached;
        if (!File.Exists(path)) { _artCache[path] = null; return null; }
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ArtPixelsPerUnit;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogError($"[Majungbul] {path} 를 Sprite로 불러오지 못함. 도형을 쓴다.");
        else _artUsed++;
        _artCache[path] = sprite;
        return sprite;
    }

    /// <summary>그림을 칸 아래 가운데에 맞춰 놓는다(32px = 1칸, 키 큰 그림은 위 칸으로 올라가고, 한 칸보다 넓은 그림은 오른쪽 칸으로 뻗는다). 색은 입히지 않는다.</summary>
    static SpriteRenderer ArtShape(string name, Transform parent, Sprite sprite, int order)
        => Shape(name, parent, sprite, new Vector2(Mathf.Max(0f, sprite.rect.width / ArtPixelsPerUnit - 1f) * 0.5f, -0.5f), Vector2.one, Color.white, order);

    /// <summary>바닥·벽 그림 한 칸(32px = 1칸). center는 칸의 가운데.</summary>
    static SpriteRenderer ArtTile(string name, Transform parent, Sprite sprite, Vector2 center, int order)
        => Shape(name, parent, sprite, new Vector2(center.x, center.y - 0.5f), Vector2.one, Color.white, order);

    /// <summary>인물 그림(artName_down.png)이 있으면 원 대신 쓰고 방향 점을 숨긴다. 다른 방향 그림이 없으면 아래 방향 그림을 쓴다.</summary>
    static bool ApplyActorArt(Object actor, SpriteRenderer body, Transform face, string artName)
    {
        var down = Art(ArtActorsDir, artName + "_" + FacingNames[0]);
        if (down == null) return false;
        var sprites = new Object[FacingNames.Length];
        sprites[0] = down;
        for (int i = 1; i < FacingNames.Length; i++) sprites[i] = Art(ArtActorsDir, artName + "_" + FacingNames[i]);
        body.sprite = down;
        body.color = Color.white;
        body.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        body.transform.localScale = Vector3.one;
        var faceSr = face.GetComponent<SpriteRenderer>();
        if (faceSr != null) faceSr.enabled = false;
        Set(actor, "bodyRenderer", body);
        AddPop(body, artName == "watcher" ? 0.4f : artName == "child" ? 0.6f : 0.55f);
        SetArray(actor, "facingSprites", sprites);
        // 걷기 그림: 방향마다 _w1, _w2. 없는 칸은 비워 두면 HouseActor가 서 있는 그림을 쓴다.
        var walk = new Object[FacingNames.Length * 2];
        for (int i = 0; i < FacingNames.Length; i++)
            for (int k = 0; k < 2; k++)
                walk[i * 2 + k] = Art(ArtActorsDir, artName + "_" + FacingNames[i] + "_w" + (k + 1));
        SetArray(actor, "walkSprites", walk);
        var rest = Art(ArtActorsDir, artName + "_sit");
        if (rest != null) Set(actor, "restSprite", rest);
        return true;
    }

    /// <summary>Assets/Audio 아래 소리 파일을 id(확장자 뺀 파일 이름)로 묶어 HouseSoundBank에 넣는다. 넣은 개수를 돌려준다.</summary>
    static int FillSoundBank(HouseSoundBank bank)
    {
        var ids = new List<string>();
        var clips = new List<Object>();
        foreach (var dir in AudioDirs)
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.GetFiles(dir).OrderBy(f => f, System.StringComparer.Ordinal))
            {
                if (!AudioExts.Contains(Path.GetExtension(file).ToLowerInvariant())) continue;
                string path = file.Replace('\\', '/');
                string id = Path.GetFileNameWithoutExtension(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) { Debug.LogError($"[Majungbul] {path} 를 AudioClip으로 불러오지 못함"); continue; }
                if (ids.Contains(id)) { Debug.LogError($"[Majungbul] 소리 id '{id}' 가 겹친다: {path} 는 건너뜀"); continue; }
                ids.Add(id);
                clips.Add(clip);
            }
        }
        SetStringArray(bank, "ids", ids.ToArray());
        SetArray(bank, "clips", clips.ToArray());
        return ids.Count;
    }

    static Light2D AddPointLight(GameObject go, Color color, float radius, float intensity)
    {
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = radius * 0.15f;
        return l;
    }

    static void AddToBuildSettings()
    {
        var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath)
            .Select(s => new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
    }

    static void PrepareSprites()
    {
        Directory.CreateDirectory(ArtDir);
        string sq = ArtDir + "/square.png";
        string ci = ArtDir + "/circle.png";
        string ri = ArtDir + "/ring.png";
        if (!File.Exists(sq)) WritePng(sq, 32, false);
        if (!File.Exists(ci)) WritePng(ci, 64, true);
        if (!File.Exists(ri)) WriteRingPng(ri, 64, 3f);
        AssetDatabase.Refresh();
        ConfigureSprite(sq, 32);
        ConfigureSprite(ci, 64);
        ConfigureSprite(ri, 64);
        _square = AssetDatabase.LoadAssetAtPath<Sprite>(sq);
        _circle = AssetDatabase.LoadAssetAtPath<Sprite>(ci);
        _ring = AssetDatabase.LoadAssetAtPath<Sprite>(ri);
    }

    /// <summary>두께 thickness 픽셀의 고리(소리 물건 파동 표시용).</summary>
    static void WriteRingPng(string path, int size, float thickness)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
            float outer = Mathf.Clamp01(r - d);                 // 바깥 테두리 안쪽
            float inner = Mathf.Clamp01(d - (r - thickness));   // 안쪽 구멍 바깥쪽
            tex.SetPixel(x, y, new Color(1, 1, 1, outer * inner));
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static void WritePng(string path, int size, bool circle)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float a = 1f;
            if (circle) a = Mathf.Clamp01(r - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)));
            tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    /// <summary>UI 창틀 그림을 9조각(테두리 border 픽셀)으로 가져온다. 화면에서는 2배로 그려진다(50 PPU). 파일이 없으면 null.</summary>
    static void SetSkin(Object ui, string field, string file, int left, int bottom, int right, int top)
    {
        var sprite = UiSkin(ArtUiDir + "/" + file + ".png", left, bottom, right, top);
        if (sprite != null) Set(ui, field, sprite);
    }

    /// <summary>Assets/Art/UI의 그림 한 장(png 또는 jpg)을 매끈한 UI 그림으로 가져온다. 없으면 null.</summary>
    static Sprite UiPicture(string name, bool point = false)
    {
        foreach (var ext in new[] { ".png", ".jpg" })
        {
            var sprite = UiSkin(ArtUiDir + "/" + name + ext, 0, 0, 0, 0, point);
            if (sprite != null) return sprite;
        }
        return null;
    }

    static Sprite UiSkin(string path, int left, int bottom, int right, int top, bool point = false)
    {
        if (!File.Exists(path)) return null;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { AssetDatabase.ImportAsset(path); imp = AssetImporter.GetAtPath(path) as TextureImporter; }
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100;                                      // UI 그림은 화면 픽셀과 1:1
        imp.spriteBorder = new Vector4(left, bottom, right, top);
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;    // 매끈한 그림. point는 해상도를 낮춘 도트풍 그림(ADR 0030)
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>prefix0.png, prefix1.png … count장을 읽는다. 한 장이라도 없으면 null.</summary>
    static Object[] Frames(string dir, string prefix, int count)
    {
        var frames = new Object[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = Art(dir, prefix + i);
            if (frames[i] == null) return null;
        }
        return frames;
    }

    /// <summary>visual 아래에 되풀이 그림을 놓는다. 불빛이라 조명을 받지 않는 재질을 쓴다.</summary>
    static void AddAnim(Transform visual, Object[] frames, int order, float fps)
    {
        var sr = ArtShape("Anim", visual, (Sprite)frames[0], order);
        if (_unlit != null) sr.sharedMaterial = _unlit;
        var anim = sr.gameObject.AddComponent<HouseSpriteAnim>();
        Set(anim, "target", sr);
        SetArray(anim, "frames", frames);
        SetFloat(anim, "framesPerSecond", fps);
    }

    static void SetFloat(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogWarning($"{target.name}: 필드 {field} 없음"); return; }
        prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>인물이 배경에 묻히지 않게 윤곽·자체 밝기·그림자를 붙인다(HouseActorPop).</summary>
    static void AddPop(SpriteRenderer body, float glow)
    {
        var pop = body.gameObject.AddComponent<HouseActorPop>();
        var offsets = new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) };
        var outs = new Object[offsets.Length];
        for (int i = 0; i < offsets.Length; i++)
            outs[i] = Shape("Outline" + i, body.transform, body.sprite, offsets[i] / ArtPixelsPerUnit, Vector2.one, Color.black, 0);
        var glowSr = Shape("Glow", body.transform, body.sprite, Vector2.zero, Vector2.one, Color.white, 0);
        if (_unlit != null) glowSr.sharedMaterial = _unlit;
        var shadow = Shape("Shadow", body.transform, _circle, new Vector2(0f, 0.06f), new Vector2(0.56f, 0.2f), new Color(0, 0, 0, 0.35f), 0);
        Set(pop, "source", body);
        Set(pop, "glowCopy", glowSr);
        SetArray(pop, "outline", outs);
        Set(pop, "shadow", shadow);
        SetFloat(pop, "glow", glow);
    }

    static void ConfigureSprite(string path, int ppu)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp == null) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
    }

    static GameObject Empty(string name, Transform parent, Vector2 localPos)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0);
        return go;
    }

    static SpriteRenderer Shape(string name, Transform parent, Sprite sprite, Vector2 localPos, Vector2 size, Color color, int order)
    {
        var go = Empty(name, parent, localPos);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        if (_lit != null) sr.sharedMaterial = _lit;                                   // 조명 영향을 받는 재질
        return sr;
    }

    static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Majungbul] {target.GetType().Name}.{field} 필드를 찾지 못함"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetString(Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Majungbul] {target.GetType().Name}.{field} 필드를 찾지 못함"); return; }
        p.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetEnum(Object target, string field, int index)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Majungbul] {target.GetType().Name}.{field} 필드를 찾지 못함"); return; }
        p.enumValueIndex = index;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetStringArray(Object target, string field, string[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Majungbul] {target.GetType().Name}.{field} 필드를 찾지 못함"); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Majungbul] {target.GetType().Name}.{field} 필드를 찾지 못함"); return; }
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

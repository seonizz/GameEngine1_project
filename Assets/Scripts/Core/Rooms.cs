namespace Majungbul.Core
{
    /// <summary>
    /// House 지도(48x32)의 방 구역 이름(ADR 0010). 플레이어가 다른 방에 들어서면 HouseFlow가 이름을 잠깐 띄운다.
    /// 좌표는 지도 생성기(tools/mapgen/gen.py)와 같은 (열 x, 행 r)이고 행 0이 맨 위다.
    /// GridMap 좌표(y가 위로 커짐)에서는 r = 높이 - 1 - y 로 바꿔 넘긴다.
    /// 방 구역은 벽 안쪽 바닥만 덮는다. 벽·문틈·문 칸은 어느 방에도 속하지 않아 null을 돌려준다(이름을 바꾸지 않는다).
    /// 지도의 방 벽을 옮기면 이 표도 함께 고친다.
    /// </summary>
    public static class Rooms
    {
        struct Area
        {
            public int X0, R0, X1, R1;
            public string Name;
            public Area(int x0, int r0, int x1, int r1, string name) { X0 = x0; R0 = r0; X1 = x1; R1 = r1; Name = name; }
            public bool Contains(int x, int r) => x >= X0 && x <= X1 && r >= R0 && r <= R1;
        }

        // 집 외벽은 x 6~41, r 6~25. 방 벽: r 14·17(복도 위아래), x 15·21·31(북쪽 방), x 17·31·37(남쪽 방)
        static readonly Area[] Areas =
        {
            new Area(7, 7, 14, 13, "안방"),
            new Area(16, 7, 20, 13, "욕실"),
            new Area(22, 7, 30, 13, "부엌"),
            new Area(32, 7, 40, 13, "아이 방"),
            new Area(7, 15, 40, 16, "복도"),
            new Area(7, 18, 16, 24, "불단 방"),
            new Area(18, 18, 30, 24, "거실"),
            new Area(32, 18, 36, 24, "현관"),
            new Area(38, 18, 40, 24, "다용도실"),
        };

        /// <summary>방의 수와 i번째 방의 구역(씬 빌더가 방 조명을 놓을 때 쓴다).</summary>
        public static int Count => Areas.Length;
        public static void Get(int i, out int x0, out int r0, out int x1, out int r1, out string name)
        {
            var a = Areas[i];
            x0 = a.X0; r0 = a.R0; x1 = a.X1; r1 = a.R1; name = a.Name;
        }

        public const int HouseX0 = 6, HouseX1 = 41, HouseR0 = 6, HouseR1 = 25;

        /// <summary>(x, r) 칸의 방 이름. 집 밖은 뒷마당·앞마당·옆마당, 벽·문틈은 null.</summary>
        public static string NameAt(int x, int r)
        {
            foreach (var a in Areas)
                if (a.Contains(x, r)) return a.Name;
            bool inHouseBox = x >= HouseX0 && x <= HouseX1 && r >= HouseR0 && r <= HouseR1;
            if (inHouseBox) return null;
            if (r < HouseR0) return "뒷마당";
            if (r > HouseR1) return "앞마당";
            return "옆마당";
        }
    }
}

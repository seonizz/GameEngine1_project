using System;
using System.Collections.Generic;

namespace Majungbul.Core
{
    /// <summary>4방향. 쯔꾸르식 격자 이동과 인물 시선에 쓴다.</summary>
    public enum Dir4 { Down, Left, Right, Up }

    /// <summary>격자 칸 좌표. x는 오른쪽, y는 위쪽이 +.</summary>
    public struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y) { X = x; Y = y; }

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
        public static bool operator ==(Cell a, Cell b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Cell a, Cell b) => !(a == b);
        public bool Equals(Cell other) => this == other;
        public override bool Equals(object obj) => obj is Cell c && this == c;
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => "(" + X + "," + Y + ")";

        /// <summary>가로·세로 거리의 합(대각선 이동이 없으므로 실제 걸음 수의 하한).</summary>
        public static int Manhattan(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    public static class Dir4Util
    {
        public static Cell Delta(Dir4 d)
        {
            switch (d)
            {
                case Dir4.Left: return new Cell(-1, 0);
                case Dir4.Right: return new Cell(1, 0);
                case Dir4.Up: return new Cell(0, 1);
                default: return new Cell(0, -1);
            }
        }

        /// <summary>
        /// from에서 to를 바라볼 때의 4방향. 가로·세로 중 차이가 큰 축을 고른다.
        /// 정확히 대각선이면 current가 두 후보 중 하나일 때 그대로 두고(시선이 떨리지 않게), 아니면 가로를 고른다.
        /// 같은 칸이면 current를 유지한다.
        /// </summary>
        public static Dir4 Toward(Cell from, Cell to, Dir4 current)
        {
            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            if (dx == 0 && dy == 0) return current;

            Dir4 h = dx > 0 ? Dir4.Right : Dir4.Left;
            Dir4 v = dy > 0 ? Dir4.Up : Dir4.Down;
            int ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax > ay) return h;
            if (ay > ax) return v;
            return current == v ? v : h;
        }
    }

    /// <summary>시선 판별 규칙(ADR 0004·0005).</summary>
    public static class Gaze
    {
        /// <summary>
        /// actor가 target(컵)을 볼 때와 player를 볼 때 방향이 달라지는 위치인가.
        /// 참이면 "물건을 보는가, 나를 보는가"가 화면의 시선 하나로 구분된다.
        /// </summary>
        public static bool Distinguishes(Cell actor, Cell target, Cell player, Dir4 current)
            => Dir4Util.Toward(actor, target, current) != Dir4Util.Toward(actor, player, current);
    }

    /// <summary>조건이 연속으로 Hold초 유지되면 한 번만 참을 돌려준다. 조건이 끊기면 처음부터 센다.</summary>
    public sealed class HoldTimer
    {
        public float Hold;
        public float Elapsed { get; private set; }
        public bool Done { get; private set; }

        public HoldTimer(float hold) { Hold = hold; }

        public bool Tick(float dt, bool condition)
        {
            if (Done) return false;
            if (!condition) { Elapsed = 0f; return false; }
            Elapsed += dt;
            if (Elapsed < Hold) return false;
            Done = true;
            return true;
        }

        public void Reset() { Elapsed = 0f; Done = false; }
    }

    /// <summary>
    /// 문자 지도. 한 줄이 한 행이고 첫 줄이 맨 위다.
    /// '#'과 ' '는 벽, blockingChars에 있는 문자는 막힌 가구, 나머지('.' 포함)는 걸을 수 있다.
    /// 인물이 서 있는 칸은 SetBlocked로 따로 막는다.
    /// </summary>
    public sealed class GridMap
    {
        readonly char[,] _tiles;
        readonly HashSet<char> _blocking;
        readonly HashSet<Cell> _dynamic = new HashSet<Cell>();
        readonly Dictionary<char, List<Cell>> _markers = new Dictionary<char, List<Cell>>();

        public int Width { get; }
        public int Height { get; }

        public GridMap(string text, string blockingChars)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var raw = text.Replace("\r", "").Split('\n');
            var rows = new List<string>();
            foreach (var r in raw) if (r.Length > 0) rows.Add(r);
            if (rows.Count == 0) throw new ArgumentException("빈 지도");

            Height = rows.Count;
            Width = 0;
            foreach (var r in rows) Width = Math.Max(Width, r.Length);

            _tiles = new char[Width, Height];
            _blocking = new HashSet<char>(blockingChars ?? "");
            for (int row = 0; row < Height; row++)
            {
                int y = Height - 1 - row;
                for (int x = 0; x < Width; x++)
                {
                    char ch = x < rows[row].Length ? rows[row][x] : ' ';
                    _tiles[x, y] = ch;
                    if (ch != '#' && ch != ' ' && ch != '.')
                    {
                        if (!_markers.TryGetValue(ch, out var list)) _markers[ch] = list = new List<Cell>();
                        list.Add(new Cell(x, y));
                    }
                }
            }
        }

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        public char TileAt(Cell c) => InBounds(c) ? _tiles[c.X, c.Y] : '#';

        public bool IsWall(Cell c)
        {
            char ch = TileAt(c);
            return ch == '#' || ch == ' ';
        }

        /// <summary>벽·가구·인물이 없어 들어갈 수 있는 칸인가.</summary>
        public bool IsWalkable(Cell c)
        {
            if (!InBounds(c) || IsWall(c)) return false;
            if (_blocking.Contains(TileAt(c))) return false;
            return !_dynamic.Contains(c) || c == _seeThrough;
        }

        Cell _seeThrough = new Cell(-1, -1);

        /// <summary>
        /// c에 서 있는 이(주인공)를 없는 것처럼 계산한다. 소리 거리를 잴 때만 켠다: 주인공은 망자라 소리를 막지 않는데,
        /// 주인공이 문간에 서면 소리 길이 막혀 길 안내가 다른 물건으로 바뀌었다(12/13 실행). 계산이 끝나면 ClearSeeThrough.
        /// </summary>
        public void SetSeeThrough(Cell c) => _seeThrough = c;
        public void ClearSeeThrough() => _seeThrough = new Cell(-1, -1);

        public void SetBlocked(Cell c, bool blocked)
        {
            if (blocked) _dynamic.Add(c); else _dynamic.Remove(c);
        }

        public IReadOnlyList<Cell> Markers(char ch)
            => _markers.TryGetValue(ch, out var list) ? (IReadOnlyList<Cell>)list : Array.Empty<Cell>();

        public bool TryMarker(char ch, out Cell cell)
        {
            var list = Markers(ch);
            cell = list.Count > 0 ? list[0] : default(Cell);
            return list.Count > 0;
        }

        /// <summary>
        /// from에서 goal까지 걸음 수. goal 칸 자체는 막혀 있어도 도착점으로 인정한다. 길이 없으면 false.
        /// 아이가 소리를 "들을 수 있는가"(벽을 돌아가는 실제 거리)를 판정하는 데 쓴다.
        /// </summary>
        public bool TryPathLength(Cell from, Cell goal, out int length)
        {
            length = 0;
            if (from == goal) return true;
            var dist = new Dictionary<Cell, int> { [from] = 0 };
            var queue = new Queue<Cell>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = c + Dir4Util.Delta((Dir4)i);
                    if (dist.ContainsKey(n) || !InBounds(n)) continue;
                    if (n != goal && !IsWalkable(n)) continue;
                    dist[n] = dist[c] + 1;
                    if (n == goal) { length = dist[n]; return true; }
                    queue.Enqueue(n);
                }
            }
            return false;
        }

        /// <summary>
        /// from에서 goal까지 걸어가는 가장 짧은 길의 칸들(from은 빼고 goal은 넣는다). 닿지 않거나 이미 goal이면 빈 목록.
        /// maxSteps가 0보다 크면 앞에서부터 그 수까지만 돌려준다. 바닥에 길 안내 점을 찍을 때 쓴다(ADR 0026).
        /// </summary>
        public List<Cell> PathTo(Cell from, Cell goal, int maxSteps = 0)
        {
            // 출발 칸은 주인공이 서 있어 "막힘"(SetBlocked)으로 표시되므로 걸을 수 있는지 묻지 않는다(12/13 Unity 실행에서 점이 하나도 안 나온 원인)
            var path = new List<Cell>();
            if (!InBounds(from) || from == goal || !IsWalkable(goal)) return path;
            var parent = new Dictionary<Cell, Cell>();
            var seen = new HashSet<Cell> { from };
            var queue = new Queue<Cell>();
            queue.Enqueue(from);
            bool found = false;
            while (queue.Count > 0 && !found)
            {
                var c = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = c + Dir4Util.Delta((Dir4)i);
                    if (seen.Contains(n) || !IsWalkable(n)) continue;
                    seen.Add(n);
                    parent[n] = c;
                    if (n == goal) { found = true; break; }
                    queue.Enqueue(n);
                }
            }
            if (!found) return path;
            for (var c = goal; c != from; c = parent[c]) path.Add(c);
            path.Reverse();
            if (maxSteps > 0 && path.Count > maxSteps) path.RemoveRange(maxSteps, path.Count - maxSteps);
            return path;
        }

        /// <summary>
        /// from에서 걸어서 닿는 모든 칸까지의 걸음 수(닿지 않는 칸은 -1). 여러 목적지를 한 번에 볼 때 쓴다(SoundChain).
        /// TryPathLength와 같은 규칙이되, 막힌 칸은 도착점으로도 치지 않는다.
        /// </summary>
        public int[,] DistancesFrom(Cell from)
        {
            var dist = new int[Width, Height];
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++) dist[x, y] = -1;
            if (!InBounds(from)) return dist;
            dist[from.X, from.Y] = 0;
            var queue = new Queue<Cell>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = c + Dir4Util.Delta((Dir4)i);
                    if (!IsWalkable(n) || dist[n.X, n.Y] >= 0) continue;
                    dist[n.X, n.Y] = dist[c.X, c.Y] + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        /// <summary>
        /// target(가구·문 등) 바로 옆의 걸을 수 있는 칸 중 from에서 가장 가까운 칸.
        /// from이 이미 target 옆이면 from을 돌려준다.
        /// </summary>
        public bool TryNearestNeighbor(Cell target, Cell from, out Cell best, out int length)
        {
            best = from; length = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var n = target + Dir4Util.Delta((Dir4)i);
                if (n == from) { best = from; length = 0; return true; }
                if (!IsWalkable(n)) continue;
                if (TryPathLength(from, n, out int len) && len < length) { best = n; length = len; }
            }
            return length != int.MaxValue;
        }

        /// <summary>
        /// 위와 같되 avoid 칸(주인공이 서 있는 칸)에는 서지 않는다. target 옆에 설 수 있는 칸이 avoid뿐이면 그 칸을 돌려준다
        /// (그때는 걷는 쪽이 한 칸 앞에서 멈춘다. HouseNpc.WalkTo의 avoidPlayer).
        /// </summary>
        public bool TryNearestNeighbor(Cell target, Cell from, Cell avoid, out Cell best, out int length)
        {
            best = from; length = int.MaxValue;
            bool onlyAvoid = false; int avoidLen = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var n = target + Dir4Util.Delta((Dir4)i);
                if (n == from) { best = from; length = 0; return true; }
                if (!IsWalkable(n) || !TryPathLength(from, n, out int len)) continue;
                if (n == avoid) { onlyAvoid = true; avoidLen = len; continue; }
                if (len < length) { best = n; length = len; }
            }
            if (length != int.MaxValue) return true;
            if (!onlyAvoid) return false;
            best = avoid; length = avoidLen;
            return true;
        }

        /// <summary>
        /// from에서 goal까지 최단 경로의 첫 걸음. goal 칸 자체는 막혀 있어도 도착점으로 인정한다
        /// (사람이 서 있는 칸·가구 칸으로 "다가가기"). 경로가 없거나 이미 도착했으면 false.
        /// </summary>
        public bool TryNextStep(Cell from, Cell goal, out Cell next)
        {
            next = from;
            if (from == goal) return false;

            var prev = new Dictionary<Cell, Cell>();
            var queue = new Queue<Cell>();
            prev[from] = from;
            queue.Enqueue(from);
            bool found = false;

            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    var n = c + Dir4Util.Delta((Dir4)i);
                    if (prev.ContainsKey(n)) continue;
                    if (n != goal && !IsWalkable(n)) continue;
                    if (!InBounds(n)) continue;
                    prev[n] = c;
                    if (n == goal) { found = true; break; }
                    queue.Enqueue(n);
                }
                if (found) break;
            }
            if (!found) return false;

            var step = goal;
            while (prev[step] != from) step = prev[step];
            next = step;
            return true;
        }
    }
}

namespace Majungbul.Core
{
    public enum Ending { None, Farewell, StolenFire, GaveWay, FireOut }

    /// <summary>
    /// 반전 이후의 결말 판정(ADR 0006). 선택창 없이 행동으로 갈린다.
    /// 배웅: 등롱이 켜진 뒤 출구 / 빼앗은 불: 등롱 없이 송별불로 출구 / 남은 자리: 불 앞에서 비켜섬 / 꺼진 불: 시간 초과.
    /// </summary>
    public static class EndingRule
    {
        public static Ending Decide(bool twistRevealed, bool lanternLit, bool fireLit,
                                    bool reachedExit, bool steppedAside, bool timeUp)
        {
            if (!twistRevealed) return Ending.None;
            if (steppedAside) return Ending.GaveWay;
            if (reachedExit && lanternLit) return Ending.Farewell;
            if (reachedExit && fireLit) return Ending.StolenFire;
            if (timeUp && !lanternLit) return Ending.FireOut;
            return Ending.None;
        }
    }
}

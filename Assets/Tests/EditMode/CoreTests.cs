using Majungbul.Core;
using NUnit.Framework;

namespace Majungbul.Tests
{
    public class Dir4Tests
    {
        static readonly Cell O = new Cell(5, 5);

        [Test]
        public void Toward_고른축은_차이가_큰_쪽이다()
        {
            Assert.AreEqual(Dir4.Left, Dir4Util.Toward(O, new Cell(1, 6), Dir4.Down));
            Assert.AreEqual(Dir4.Up, Dir4Util.Toward(O, new Cell(6, 9), Dir4.Down));
            Assert.AreEqual(Dir4.Right, Dir4Util.Toward(O, new Cell(9, 5), Dir4.Up));
            Assert.AreEqual(Dir4.Down, Dir4Util.Toward(O, new Cell(5, 0), Dir4.Up));
        }

        [Test]
        public void Toward_정확한_대각선이면_현재_방향이_후보일때_유지한다()
        {
            var ne = new Cell(7, 7);
            Assert.AreEqual(Dir4.Up, Dir4Util.Toward(O, ne, Dir4.Up));
            Assert.AreEqual(Dir4.Right, Dir4Util.Toward(O, ne, Dir4.Right));
            Assert.AreEqual(Dir4.Right, Dir4Util.Toward(O, ne, Dir4.Left)); // 후보가 아니면 가로
        }

        [Test]
        public void Toward_같은_칸이면_현재_방향을_유지한다()
        {
            Assert.AreEqual(Dir4.Left, Dir4Util.Toward(O, O, Dir4.Left));
        }
    }

    public class GazeTests
    {
        // 거실 배치: 컵(13,4) 자녀(14,4) 기다리는 이(16,3). y는 위가 +.
        static readonly Cell Cup = new Cell(13, 4);
        static readonly Cell Watcher = new Cell(16, 3);

        [Test]
        public void 컵과_같은_쪽에_서면_구분되지_않는다()
        {
            Assert.IsFalse(Gaze.Distinguishes(Watcher, Cup, new Cell(10, 3), Dir4.Up));
        }

        [Test]
        public void 컵과_다른_쪽에_서면_구분된다()
        {
            Assert.IsTrue(Gaze.Distinguishes(Watcher, Cup, new Cell(20, 3), Dir4.Up));  // 오른쪽
            Assert.IsTrue(Gaze.Distinguishes(Watcher, Cup, new Cell(16, 0), Dir4.Up));  // 아래
        }
    }

    public class HoldTimerTests
    {
        [Test]
        public void 연속으로_유지해야_한번만_완료된다()
        {
            var t = new HoldTimer(0.6f);
            Assert.IsFalse(t.Tick(0.5f, true));
            Assert.IsFalse(t.Tick(0.5f, false));   // 끊기면 다시 센다
            Assert.IsFalse(t.Tick(0.5f, true));
            Assert.IsTrue(t.Tick(0.2f, true));
            Assert.IsFalse(t.Tick(1f, true));      // 이미 완료
            Assert.IsTrue(t.Done);
        }
    }

    public class GridMapTests
    {
        const string Map =
            "#######\n" +
            "#.....#\n" +
            "#.#T#.#\n" +
            "#P...G#\n" +
            "#######\n";

        static GridMap Make() => new GridMap(Map, "T");

        [Test]
        public void 첫_줄이_맨_위이고_표식을_찾는다()
        {
            var m = Make();
            Assert.AreEqual(7, m.Width);
            Assert.AreEqual(5, m.Height);
            Assert.IsTrue(m.TryMarker('P', out var p));
            Assert.AreEqual(new Cell(1, 1), p);
            Assert.IsTrue(m.TryMarker('T', out var t));
            Assert.AreEqual(new Cell(3, 2), t);
        }

        [Test]
        public void 벽_가구_인물은_막히고_표식칸은_걸을_수_있다()
        {
            var m = Make();
            Assert.IsFalse(m.IsWalkable(new Cell(0, 0)));
            Assert.IsFalse(m.IsWalkable(new Cell(3, 2)));       // 가구 T
            Assert.IsTrue(m.IsWalkable(new Cell(1, 1)));        // 표식 P
            m.SetBlocked(new Cell(2, 1), true);
            Assert.IsFalse(m.IsWalkable(new Cell(2, 1)));
            m.SetBlocked(new Cell(2, 1), false);
            Assert.IsTrue(m.IsWalkable(new Cell(2, 1)));
            Assert.IsFalse(m.IsWalkable(new Cell(-1, 2)));      // 지도 밖
        }

        [Test]
        public void 최단_경로의_첫_걸음을_돌려준다()
        {
            var m = Make();
            Assert.IsTrue(m.TryNextStep(new Cell(1, 1), new Cell(5, 1), out var next));
            Assert.AreEqual(new Cell(2, 1), next);
        }

        [Test]
        public void 막힌_칸이면_돌아서_간다()
        {
            var m = Make();
            m.SetBlocked(new Cell(3, 1), true);                 // 아랫길을 막으면 윗길로
            Assert.IsTrue(m.TryNextStep(new Cell(1, 1), new Cell(5, 1), out var next));
            Assert.AreEqual(new Cell(1, 2), next);
        }

        [Test]
        public void 목표칸이_막혀_있어도_다가갈_수_있고_길이_없으면_false()
        {
            var m = Make();
            m.SetBlocked(new Cell(5, 1), true);                 // 목표에 누가 서 있음
            Assert.IsTrue(m.TryNextStep(new Cell(4, 1), new Cell(5, 1), out var next));
            Assert.AreEqual(new Cell(5, 1), next);

            m.SetBlocked(new Cell(2, 1), true);
            m.SetBlocked(new Cell(1, 2), true);
            Assert.IsFalse(m.TryNextStep(new Cell(1, 1), new Cell(5, 1), out _));
            Assert.IsFalse(m.TryNextStep(new Cell(1, 1), new Cell(1, 1), out _));
        }
    }

    public class PathTests
    {
        const string Map =
            "#######\n" +
            "#.....#\n" +
            "#.#T#.#\n" +
            "#P...G#\n" +
            "#######\n";

        [Test]
        public void 경로_길이는_벽을_돌아간_걸음_수다()
        {
            var m = new GridMap(Map, "T");
            Assert.IsTrue(m.TryPathLength(new Cell(1, 1), new Cell(5, 1), out int len));
            Assert.AreEqual(4, len);
            m.SetBlocked(new Cell(3, 1), true);
            Assert.IsTrue(m.TryPathLength(new Cell(1, 1), new Cell(5, 1), out len));
            Assert.AreEqual(8, len);                            // 위로 돌아감
        }

        [Test]
        public void 가구_옆의_가장_가까운_칸을_고른다()
        {
            var m = new GridMap(Map, "T");                      // T는 (3,2)
            Assert.IsTrue(m.TryNearestNeighbor(new Cell(3, 2), new Cell(1, 1), out var best, out int len));
            Assert.AreEqual(new Cell(3, 1), best);
            Assert.AreEqual(2, len);
            Assert.IsTrue(m.TryNearestNeighbor(new Cell(3, 2), new Cell(3, 1), out best, out len));
            Assert.AreEqual(new Cell(3, 1), best);              // 이미 옆이면 그 자리
            Assert.AreEqual(0, len);
        }

        [Test]
        public void 주인공이_선_칸은_피해서_가구_옆_칸을_고른다()
        {
            var m = new GridMap(Map, "T");                      // T는 (3,2). 옆 칸은 아래 (3,1)과 위 (3,3)
            Assert.IsTrue(m.TryNearestNeighbor(new Cell(3, 2), new Cell(1, 1), new Cell(3, 1), out var best, out int len));
            Assert.AreEqual(new Cell(3, 3), best);              // 가까운 (3,1)에 주인공이 있으면 돌아서 위쪽 칸으로
            Assert.AreEqual(4, len);
            m.SetBlocked(new Cell(3, 3), true);
            Assert.IsTrue(m.TryNearestNeighbor(new Cell(3, 2), new Cell(1, 1), new Cell(3, 1), out best, out len));
            Assert.AreEqual(new Cell(3, 1), best);              // 설 칸이 그 칸뿐이면 그 칸을 돌려준다(걷는 쪽이 한 칸 앞에서 멈춘다)
            Assert.AreEqual(2, len);
            Assert.IsTrue(m.TryNearestNeighbor(new Cell(3, 2), new Cell(1, 1), new Cell(5, 3), out best, out len));
            Assert.AreEqual(new Cell(3, 1), best);              // 주인공이 다른 데 있으면 예전과 같다
        }
    }

    public class EndingRuleTests
    {
        [Test]
        public void 반전_전에는_결말이_없다()
        {
            Assert.AreEqual(Ending.None, EndingRule.Decide(false, false, true, true, false, false));
        }

        [Test]
        public void 행동에_따라_네_결말로_갈린다()
        {
            Assert.AreEqual(Ending.Farewell, EndingRule.Decide(true, true, true, true, false, false));
            Assert.AreEqual(Ending.StolenFire, EndingRule.Decide(true, false, true, true, false, false));
            Assert.AreEqual(Ending.GaveWay, EndingRule.Decide(true, false, true, false, true, false));
            Assert.AreEqual(Ending.FireOut, EndingRule.Decide(true, false, false, false, false, true));
            Assert.AreEqual(Ending.None, EndingRule.Decide(true, false, true, false, false, false));
        }

        [Test]
        public void 비켜섬이_출구보다_먼저다()
        {
            Assert.AreEqual(Ending.GaveWay, EndingRule.Decide(true, false, true, true, true, false));
        }
    }

    public class RoomsTests
    {
        [Test]
        public void 방_안쪽_칸은_그_방_이름이다()
        {
            Assert.AreEqual("거실", Rooms.NameAt(25, 21));      // 아이 자리 F
            Assert.AreEqual("현관", Rooms.NameAt(34, 23));      // 주인공 등장 P
            Assert.AreEqual("복도", Rooms.NameAt(20, 16));      // 사흘째 시작 Q
            Assert.AreEqual("다용도실", Rooms.NameAt(40, 23));  // 차단기 B
        }

        [Test]
        public void 벽과_문틈은_이름이_없고_집_밖은_마당이다()
        {
            Assert.IsTrue(Rooms.NameAt(17, 21) == null);        // 불단 방-거실 문틈
            Assert.IsTrue(Rooms.NameAt(10, 14) == null);        // 안방 문틈
            Assert.IsTrue(Rooms.NameAt(34, 25) == null);        // 현관문 칸
            Assert.AreEqual("뒷마당", Rooms.NameAt(6, 4));       // 창고 앞 상자
            Assert.AreEqual("앞마당", Rooms.NameAt(34, 28));     // 송별불
        }
    }

    public class NoiseBudgetTests
    {
        [Test]
        public void 같은_물건은_한_밤에_한_번만_쓸_수_있다()
        {
            var b = new NoiseBudget();
            Assert.IsTrue(b.Spend("tv"));
            Assert.IsFalse(b.Spend("tv"));
            Assert.IsTrue(b.Spend("radio"));
            Assert.IsTrue(b.IsSpent("tv"));
            Assert.IsFalse(b.IsSpent("clock"));
            Assert.AreEqual(2, b.SpentCount);
        }

        [Test]
        public void 밤이_바뀌면_다시_쓸_수_있고_빈_id는_쓰지_못한다()
        {
            var b = new NoiseBudget();
            b.Spend("tv");
            b.Reset();
            Assert.IsFalse(b.IsSpent("tv"));
            Assert.IsTrue(b.Spend("tv"));
            Assert.IsFalse(b.Spend(""));
            Assert.IsFalse(b.Spend(null));
        }
    }

    public class KnockNightTests
    {
        [Test]
        public void 막든_열리든_다음으로_넘어가고_횟수를_따로_센다()
        {
            var k = new KnockNight(5);
            k.Resolve(true); k.Resolve(false); k.Resolve(true);
            Assert.AreEqual(3, k.Index);
            Assert.AreEqual(2, k.Blocked);
            Assert.AreEqual(1, k.Opened);
            Assert.IsFalse(k.Done);
            k.Resolve(true); k.Resolve(false);
            Assert.IsTrue(k.Done);
            k.Resolve(false);                                   // 끝난 뒤에는 세지 않는다
            Assert.AreEqual(5, k.Index);
            Assert.AreEqual(2, k.Opened);
        }

        [Test]
        public void 노크_간격은_뒤로_갈수록_줄고_최소값에서_멈춘다()
        {
            var k = new KnockNight(5);
            Assert.AreEqual(5f, k.GapBeforeNext(5f, 0.8f, 2f), 1e-4f);
            k.Resolve(true); k.Resolve(true);
            Assert.AreEqual(3.4f, k.GapBeforeNext(5f, 0.8f, 2f), 1e-4f);
            k.Resolve(true); k.Resolve(true);
            Assert.AreEqual(2f, k.GapBeforeNext(5f, 0.8f, 2f), 1e-4f);
        }

        [Test]
        public void 이어_하기는_앞선_결과에서_시작한다()
        {
            var k = new KnockNight(5, 3, 2);
            Assert.IsTrue(k.Done);
            Assert.AreEqual(3, k.Blocked);
            Assert.AreEqual(2, k.Opened);
        }

        [Test]
        public void 문을_연_횟수만큼_그것이_빨라진다()
        {
            Assert.AreEqual(3f, ChaseRule.Speed(3f, 0.35f, 0), 1e-4f);
            Assert.AreEqual(4.05f, ChaseRule.Speed(3f, 0.35f, 3), 1e-4f);
            Assert.AreEqual(3f, ChaseRule.Speed(3f, 0.35f, -2), 1e-4f);
            Assert.AreEqual(4.6f, ChaseRule.Speed(3f, 0.35f, 7, 4.6f), 1e-4f);    // 상한
            Assert.AreEqual(3.7f, ChaseRule.Speed(3f, 0.35f, 2, 4.6f), 1e-4f);
        }
    }

    public class FireClockTests
    {
        [Test]
        public void 타는_동안에만_줄고_다_탄_순간에만_true다()
        {
            var f = new FireClock(10f);
            Assert.IsFalse(f.Tick(4f, true));
            Assert.IsFalse(f.Tick(4f, false));                  // 멈춘 동안은 줄지 않는다
            Assert.AreEqual(6f, f.Left, 1e-4f);
            Assert.AreEqual(0.6f, f.Fraction, 1e-4f);
            Assert.IsTrue(f.Tick(7f, true));
            Assert.IsTrue(f.Expired);
            Assert.IsFalse(f.Tick(1f, true));                   // 한 번만 알린다
        }

        [Test]
        public void 최소_시간은_모자랄_때만_채우고_꺼진_불은_살리지_않는다()
        {
            var f = new FireClock(100f);
            f.Tick(70f, true);
            f.EnsureAtLeast(60f);
            Assert.AreEqual(60f, f.Left, 1e-4f);
            f.EnsureAtLeast(20f);
            Assert.AreEqual(60f, f.Left, 1e-4f);
            f.Tick(100f, true);
            f.EnsureAtLeast(30f);
            Assert.IsTrue(f.Expired);
        }
    }

    public class DangerTests
    {
        [Test]
        public void 가까울수록_1에_가깝고_멀면_0이다()
        {
            Assert.AreEqual(1f, Danger.Level(2, 3, 12), 1e-4f);
            Assert.AreEqual(1f, Danger.Level(3, 3, 12), 1e-4f);
            Assert.AreEqual(0.5f, Danger.Level(7, 3, 11), 1e-4f);
            Assert.AreEqual(0f, Danger.Level(12, 3, 12), 1e-4f);
            Assert.AreEqual(0f, Danger.Level(40, 3, 12), 1e-4f);
        }

        [Test]
        public void 심장_소리_간격은_가까울수록_짧다()
        {
            Assert.AreEqual(1.1f, Danger.BeatInterval(0f, 1.1f, 0.35f), 1e-4f);
            Assert.AreEqual(0.35f, Danger.BeatInterval(1f, 1.1f, 0.35f), 1e-4f);
            Assert.AreEqual(0.725f, Danger.BeatInterval(0.5f, 1.1f, 0.35f), 1e-4f);
        }
    }

    public class RoomLightsTests
    {
        [Test]
        public void 첫날에는_아이가_있는_방만_밝고_가_본_방은_어둑하다()
        {
            Assert.AreEqual(RoomLight.Lit, RoomLights.Level("거실", "거실", "거실", false, 1, true));
            Assert.AreEqual(RoomLight.Dark, RoomLights.Level("부엌", "거실", "거실", false, 1, true));
            Assert.AreEqual(RoomLight.Dim, RoomLights.Level("부엌", "거실", "거실", true, 1, true));
            Assert.AreEqual(RoomLight.Lit, RoomLights.Level("부엌", "거실", "부엌", false, 1, true));   // 아이가 소리를 따라 간 방
            Assert.AreEqual(RoomLight.Lit, RoomLights.Level("거실", "거실", "부엌", false, 1, true));   // 아이 자리는 그대로 밝다
        }

        [Test]
        public void 둘째_밤부터는_모든_방이_어둑하고_전기가_나가면_모두_꺼진다()
        {
            Assert.AreEqual(RoomLight.Dim, RoomLights.Level("안방", "거실", "거실", false, 2, true));
            Assert.AreEqual(RoomLight.Dark, RoomLights.Level("거실", "거실", "거실", true, 3, false));
            Assert.AreEqual(RoomLight.Dark, RoomLights.Level(null, "거실", "거실", true, 3, true));
        }
    }

    public class SoundChainTests
    {
        // 아래 줄이 복도, 윗줄에 소리 물건 a b c 가 6칸 간격으로 놓여 있다. 아이는 P에서 시작하고 목적지는 c.
        const string Map =
            "####################\n" +
            "#.....a.....b.....c#\n" +
            "#P.................#\n" +
            "####################\n";

        static GridMap Make(out Cell child, out Cell[] sources)
        {
            var m = new GridMap(Map, "abc");
            m.TryMarker('P', out child);
            m.TryMarker('a', out var a); m.TryMarker('b', out var b); m.TryMarker('c', out var c);
            sources = new[] { a, b, c };
            return m;
        }

        [Test]
        public void 가까운_물건부터_이어서_목적지까지_간다()
        {
            var m = Make(out var child, out var src);
            Assert.AreEqual(0, SoundChain.Next(m, child, src, 2, 6, out int left));   // a(5걸음) → b(6) → c(6)
            Assert.AreEqual(3, left);
        }

        [Test]
        public void 더_멀리_들리면_사슬이_짧아진다()
        {
            var m = Make(out var child, out var src);
            Assert.AreEqual(1, SoundChain.Next(m, child, src, 2, 11, out int left));  // b(11) → c(6). a에서는 c가 12걸음이라 안 들린다
            Assert.AreEqual(2, left);
            Assert.AreEqual(2, SoundChain.Next(m, child, src, 2, 17, out left));      // c가 바로 들린다
            Assert.AreEqual(1, left);
        }

        [Test]
        public void 아이가_옮겨_가면_다음_물건이_바뀐다()
        {
            var m = Make(out _, out var src);
            Assert.AreEqual(1, SoundChain.Next(m, new Cell(6, 1), src, 2, 6, out int left));   // a 옆에 선 아이: 이제 b 차례
            Assert.AreEqual(2, left);
            Assert.AreEqual(2, SoundChain.Next(m, new Cell(12, 1), src, 2, 6, out left));      // b 옆: 목적지 c
            Assert.AreEqual(1, left);
        }

        [Test]
        public void 이을_수_없으면_없다고_답한다()
        {
            var m = Make(out var child, out var src);
            Assert.AreEqual(-1, SoundChain.Next(m, child, src, 2, 4, out int left));   // 가장 가까운 a도 5걸음
            Assert.AreEqual(-1, left);
            Assert.AreEqual(-1, SoundChain.Next(m, child, src, 5, 6, out left));       // 목적지 번호가 범위 밖
            Assert.AreEqual(-1, SoundChain.Next(m, child, new[] { src[0], src[2] }, 1, 6, out left));   // b가 없으면 a에서 c로 못 잇는다
        }

        [Test]
        public void 들림_판정은_아이의_듣기_규칙과_같다()
        {
            // 벽을 돌아가야 하는 지도(GridMapTests의 지도). 모든 칸·모든 거리에서 TryNearestNeighbor 판정과 같아야 한다
            var m = new GridMap("#######\n#.....#\n#.#T#.#\n#P...G#\n#######\n", "T");
            m.TryMarker('T', out var t);
            for (int x = 0; x < m.Width; x++)
                for (int y = 0; y < m.Height; y++)
                {
                    var from = new Cell(x, y);
                    if (!m.IsWalkable(from)) continue;
                    var dist = m.DistancesFrom(from);
                    for (int range = 0; range <= 8; range++)
                    {
                        bool expect = m.TryNearestNeighbor(t, from, out var stand, out int len) && len <= range;
                        bool got = SoundChain.Hears(m, dist, from, t, range, out var stand2);
                        Assert.AreEqual(expect, got);
                        if (expect) Assert.AreEqual(stand, stand2);
                    }
                }
        }

        [Test]
        public void 거리표는_막힌_칸과_닿지_않는_칸을_빼고_센다()
        {
            var m = new GridMap("#######\n#.....#\n#.#T#.#\n#P...G#\n#######\n", "T");
            m.TryMarker('P', out var p); m.TryMarker('G', out var g); m.TryMarker('T', out var t);
            var dist = m.DistancesFrom(p);
            Assert.AreEqual(0, dist[p.X, p.Y]);
            Assert.AreEqual(4, dist[g.X, g.Y]);
            Assert.AreEqual(-1, dist[t.X, t.Y]);       // 가구 칸
            Assert.AreEqual(-1, dist[0, 0]);           // 벽
        }
    }

    public class SliceRuleTests
    {
        [Test]
        public void 전기를_되살리면_빼앗은_불이고_그_전에는_진행_중이다()
        {
            Assert.AreEqual(Ending.None, SliceRule.Decide(false, 0, 2));
            Assert.AreEqual(Ending.None, SliceRule.Decide(false, 1, 2));
            Assert.AreEqual(Ending.StolenFire, SliceRule.Decide(true, 0, 2));
            Assert.AreEqual(Ending.StolenFire, SliceRule.Decide(true, 1, 2));   // 한 번 빼앗겼어도 되살리면 성공
        }

        [Test]
        public void 아이가_창에_정해진_횟수만큼_닿으면_남은_자리다()
        {
            Assert.AreEqual(Ending.GaveWay, SliceRule.Decide(false, 2, 2));
            Assert.AreEqual(Ending.GaveWay, SliceRule.Decide(true, 2, 2));      // 실패가 먼저다
            Assert.AreEqual(Ending.None, SliceRule.Decide(false, 5, 0));        // 0이면 실패 조건을 쓰지 않는다
        }

        [Test]
        public void 마중불이_다_타면_꺼진_불이다()
        {
            Assert.AreEqual(Ending.FireOut, SliceRule.Decide(false, 0, 2, true));
            Assert.AreEqual(Ending.FireOut, SliceRule.Decide(false, 1, 2, true));
            Assert.AreEqual(Ending.StolenFire, SliceRule.Decide(true, 0, 2, true));   // 같은 순간이면 되살린 쪽이 먼저다
            Assert.AreEqual(Ending.GaveWay, SliceRule.Decide(false, 2, 2, true));     // 창을 열어 준 쪽이 가장 먼저다
        }
    }

    public class PathToTests
    {
        // 가운데 벽을 돌아가야 하는 지도(GridMapTests와 같다)
        const string Map = "#######\n#.....#\n#.#T#.#\n#P...G#\n#######\n";

        [Test]
        public void 길은_한_칸씩_이어지고_목적지에서_끝난다()
        {
            var m = new GridMap(Map, "T");
            m.TryMarker('P', out var p); m.TryMarker('G', out var g);
            var path = m.PathTo(p, g);
            Assert.IsTrue(m.TryPathLength(p, g, out int len));
            Assert.AreEqual(len, path.Count);
            Assert.AreEqual(g, path[path.Count - 1]);
            var prev = p;
            foreach (var c in path)
            {
                Assert.IsTrue(m.IsWalkable(c));
                Assert.AreEqual(1, System.Math.Abs(c.X - prev.X) + System.Math.Abs(c.Y - prev.Y));
                prev = c;
            }
        }

        [Test]
        public void 걸음_수를_정하면_앞에서부터_그만큼만_돌려준다()
        {
            var m = new GridMap(Map, "T");
            m.TryMarker('P', out var p); m.TryMarker('G', out var g);
            var full = m.PathTo(p, g);
            var cut = m.PathTo(p, g, 2);
            Assert.AreEqual(2, cut.Count);
            Assert.AreEqual(full[0], cut[0]);
            Assert.AreEqual(full[1], cut[1]);
        }

        [Test]
        public void 비켜_보기를_켜면_그_칸의_사람은_막지_않는다()
        {
            var m = new GridMap(Map, "T");
            m.TryMarker('P', out var p);
            var right = new Cell(p.X + 1, p.Y);
            m.SetBlocked(right, true);
            Assert.IsFalse(m.IsWalkable(right));
            m.SetSeeThrough(right);
            Assert.IsTrue(m.IsWalkable(right));
            m.ClearSeeThrough();
            Assert.IsFalse(m.IsWalkable(right));
        }

        [Test]
        public void 출발_칸에_사람이_서_있어도_길을_찾는다()
        {
            var m = new GridMap(Map, "T");
            m.TryMarker('P', out var p); m.TryMarker('G', out var g);
            m.SetBlocked(p, true);                                    // 주인공이 서 있는 칸
            Assert.IsTrue(m.TryPathLength(p, g, out int len));
            Assert.AreEqual(len, m.PathTo(p, g).Count);
        }

        [Test]
        public void 닿지_않거나_이미_그_자리면_빈_목록이다()
        {
            var m = new GridMap(Map, "T");
            m.TryMarker('P', out var p); m.TryMarker('T', out var t);
            Assert.AreEqual(0, m.PathTo(p, p).Count);
            Assert.AreEqual(0, m.PathTo(p, t).Count);                 // 가구 칸에는 닿지 않는다
            Assert.AreEqual(0, m.PathTo(p, new Cell(-3, 0)).Count);   // 지도 밖
        }
    }
}

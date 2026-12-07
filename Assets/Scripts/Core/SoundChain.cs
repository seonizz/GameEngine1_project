using System.Collections.Generic;

namespace Majungbul.Core
{
    /// <summary>
    /// 소리 사슬(ADR 0020). 아이는 들리는 소리 쪽으로 걸어가 그 물건 옆 칸에 선다.
    /// 멀리 있는 목적지(차단기)까지 아이를 데려가려면, 아이에게 들리는 물건을 하나씩 이어서 울려야 한다.
    /// 이 클래스는 "지금 어느 물건을 울려야 하는가"를 정한다. 화면의 길 안내(빛나는 물건)는 이 답을 그대로 보여 준다.
    ///
    /// 들리는 조건은 아이의 듣기 규칙과 같다: 아이 칸에서 물건 옆 칸까지 벽을 돌아가는 걸음 수가 range 이하.
    /// </summary>
    public static class SoundChain
    {
        /// <summary>
        /// 아이(child)를 sources[goalIndex]까지 이끄는 가장 짧은 사슬의 첫 물건 번호. 사슬이 없으면 -1.
        /// left = 그 사슬에서 앞으로 울려야 하는 물건 수(목적지 포함). 사슬이 없으면 -1.
        /// 길이가 같은 사슬이 여럿이면 sources에서 앞에 있는 물건으로 시작하는 쪽을 고른다.
        /// </summary>
        public static int Next(GridMap map, Cell child, IReadOnlyList<Cell> sources, int goalIndex, int range, out int left)
        {
            left = -1;
            if (map == null || sources == null || goalIndex < 0 || goalIndex >= sources.Count) return -1;

            // 너비 우선 탐색. 상태 = 아이가 서 있는 칸, 한 걸음 = 그 칸에서 들리는 물건 하나를 울려 아이가 그 옆 칸으로 옮겨 감
            var first = new Dictionary<Cell, int> { [child] = -1 };   // 그 칸에 이르는 사슬의 첫 물건
            var depth = new Dictionary<Cell, int> { [child] = 0 };
            var queue = new Queue<Cell>();
            queue.Enqueue(child);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                var dist = map.DistancesFrom(at);
                Cell stand;
                if (Hears(map, dist, at, sources[goalIndex], range, out stand))
                {
                    left = depth[at] + 1;
                    return first[at] < 0 ? goalIndex : first[at];
                }
                for (int i = 0; i < sources.Count; i++)
                {
                    if (i == goalIndex || !Hears(map, dist, at, sources[i], range, out stand)) continue;
                    if (depth.ContainsKey(stand)) continue;
                    depth[stand] = depth[at] + 1;
                    first[stand] = first[at] < 0 ? i : first[at];
                    queue.Enqueue(stand);
                }
            }
            return -1;
        }

        /// <summary>
        /// from에 선 아이에게 source의 소리가 들리는가. 들리면 stand는 아이가 가서 설 칸(source 옆 칸 중 가장 가까운 칸)이다.
        /// GridMap.TryNearestNeighbor(source, from) 의 길이가 range 이하인 것과 같은 판정이다. dist는 map.DistancesFrom(from).
        /// </summary>
        public static bool Hears(GridMap map, int[,] dist, Cell from, Cell source, int range, out Cell stand)
        {
            stand = from;
            int best = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                var n = source + Dir4Util.Delta((Dir4)i);
                if (n == from) { stand = from; return 0 <= range; }
                if (!map.IsWalkable(n)) continue;
                int d = dist[n.X, n.Y];
                if (d >= 0 && d < best) { best = d; stand = n; }
            }
            return best != int.MaxValue && best <= range;
        }
    }
}

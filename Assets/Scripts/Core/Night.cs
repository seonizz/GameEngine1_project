using System;
using System.Collections.Generic;

namespace Majungbul.Core
{
    /// <summary>
    /// 소리 물건은 한 밤에 한 번만 아이를 부른다(ADR 0011). 아이가 한 번 확인한 물건에는 그 밤에 다시 속지 않는다.
    /// 아이가 듣지 못한 시도는 쓰지 않은 것으로 친다(호출하는 쪽이 아이가 들었을 때만 Spend를 부른다).
    /// </summary>
    public sealed class NoiseBudget
    {
        readonly HashSet<string> _spent = new HashSet<string>();

        public int SpentCount => _spent.Count;
        public bool IsSpent(string id) => !string.IsNullOrEmpty(id) && _spent.Contains(id);

        /// <summary>처음 쓰면 true. 이미 쓴 물건이거나 id가 비어 있으면 false.</summary>
        public bool Spend(string id) => !string.IsNullOrEmpty(id) && _spent.Add(id);

        public void Reset() => _spent.Clear();
    }

    /// <summary>
    /// 둘째 날 노크의 진행(ADR 0011). 막았든(held) 열렸든 다음 노크로 넘어가고, 횟수를 따로 센다.
    /// 노크 사이 간격은 뒤로 갈수록 짧아진다.
    /// </summary>
    public sealed class KnockNight
    {
        public int Total { get; }
        public int Index { get; private set; }
        public int Blocked { get; private set; }
        public int Opened { get; private set; }
        public bool Done => Index >= Total;

        public KnockNight(int total, int blocked = 0, int opened = 0)
        {
            Total = Math.Max(0, total);
            Blocked = Math.Max(0, blocked);
            Opened = Math.Max(0, opened);
            Index = Math.Min(Total, Blocked + Opened);
        }

        public void Resolve(bool held)
        {
            if (Done) return;
            if (held) Blocked++; else Opened++;
            Index++;
        }

        /// <summary>다음 노크까지 기다리는 시간(초). 이미 끝난 노크 수만큼 줄고 minGap 아래로는 내려가지 않는다.</summary>
        public float GapBeforeNext(float baseGap, float shrinkPerKnock, float minGap)
            => Math.Max(minGap, baseGap - shrinkPerKnock * Index);
    }

    public static class ChaseRule
    {
        /// <summary>사흘째 그것의 속도(초당 칸). 둘째 날 아이가 문을 연 횟수만큼 빨라지되 maxSpeed를 넘지 않는다.</summary>
        public static float Speed(float baseSpeed, float bonusPerOpen, int opened, float maxSpeed = float.MaxValue)
            => Math.Min(Math.Max(baseSpeed, maxSpeed), baseSpeed + bonusPerOpen * Math.Max(0, opened));
    }

    /// <summary>
    /// 송별불이 타는 시간(ADR 0011). 사흘째 밤 내내 줄어들고, 타는 중(burning)일 때만 준다.
    /// Tick은 다 탄 그 순간에만 true를 돌려준다.
    /// </summary>
    public sealed class FireClock
    {
        public float Total { get; private set; }
        public float Left { get; private set; }
        public bool Expired => Left <= 0f;
        public float Fraction => Total <= 0f ? 0f : Math.Max(0f, Math.Min(1f, Left / Total));

        public FireClock(float total) { Total = Math.Max(0f, total); Left = Total; }

        public bool Tick(float dt, bool burning)
        {
            if (Expired || !burning || dt <= 0f) return false;
            Left -= dt;
            if (Left > 0f) return false;
            Left = 0f;
            return true;
        }

        /// <summary>남은 시간이 seconds보다 적으면 seconds로 올린다(반전 뒤 마지막 구간에 최소 시간을 준다). 이미 꺼진 불은 살리지 않는다.</summary>
        public void EnsureAtLeast(float seconds)
        {
            if (Expired || Left >= seconds) return;
            Left = seconds;
            if (Total < Left) Total = Left;
        }
    }

    /// <summary>쫓아오는 그것이 얼마나 가까운가를 0~1로 바꾼다(심장 소리 간격과 화면 가장자리 어둡기에 쓴다).</summary>
    public static class Danger
    {
        /// <summary>걸음 수가 near 이하면 1, far 이상이면 0, 그 사이는 직선으로 줄어든다.</summary>
        public static float Level(int steps, int near, int far)
        {
            if (far <= near) return steps <= near ? 1f : 0f;
            if (steps <= near) return 1f;
            if (steps >= far) return 0f;
            return (far - steps) / (float)(far - near);
        }

        /// <summary>심장 소리 사이 간격(초). level 0이면 slow, 1이면 fast.</summary>
        public static float BeatInterval(float level, float slow, float fast)
        {
            float k = Math.Max(0f, Math.Min(1f, level));
            return slow + (fast - slow) * k;
        }
    }
}

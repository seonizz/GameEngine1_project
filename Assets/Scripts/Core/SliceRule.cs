namespace Majungbul.Core
{
    /// <summary>
    /// 3~5분 한 판(ADR 0023)의 결말 판정. 한 밤 안에서 끝난다: 아이에게 알리기 → 정전 → 아이를 차단기까지 이끌기.
    ///   창밖의 그것이 부른 창에 아이가 failAt번 닿으면, 아이가 창을 열어 준다 → 남은 자리(GaveWay). 실패.
    ///   그 전에 전기를 되살리면 → 빼앗은 불(StolenFire). 성공이지만, 내가 남의 자리를 차지했다는 것이 드러난다.
    ///   둘 다 아닌 채로 마중불이 다 타면(fireOut) → 꺼진 불(FireOut). 실패. 한 판의 길이를 묶는 시간 제한이다.
    ///   셋 다 아니면 아직 진행 중(None).
    /// </summary>
    public static class SliceRule
    {
        public static Ending Decide(bool powerRestored, int windowsReached, int failAt, bool fireOut = false)
        {
            if (failAt > 0 && windowsReached >= failAt) return Ending.GaveWay;
            if (powerRestored) return Ending.StolenFire;
            return fireOut ? Ending.FireOut : Ending.None;
        }
    }
}

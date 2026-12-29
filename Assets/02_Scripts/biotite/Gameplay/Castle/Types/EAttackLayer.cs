using Combat;

namespace CastleSystem
{
    // 병사와 포탑이 때릴 수 있는 층 (에셋에 번호로 저장되니 번호를 바꾸지 않는다)
    public enum EAttackLayer
    {
        Both = 0,     // 혼합: 지상과 공중 모두
        Ground = 1,   // 대지: 지상과 낮게 내려온 공중 병사
        Air = 2,      // 대공: 공중만
    }

    // 층에 따라 공격이 닿는지 판단한다
    public static class AttackLayer
    {
        /// <summary>그 대상에게 공격이 닿는지 본다.</summary>
        /// <param name="layer">때릴 수 있는 층</param>
        /// <param name="target">대상</param>
        /// <returns>닿는지</returns>
        public static bool CanReach(this EAttackLayer layer, ITargetable target)
        {
            return layer switch
            {
                EAttackLayer.Ground => target.IsLow,
                EAttackLayer.Air => target.IsAirborne,
                _ => true,
            };
        }
    }
}

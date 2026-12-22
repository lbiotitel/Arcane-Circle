using System;

namespace WagonSystem
{
    // 상태이상이 막거나 바꾸는 동작
    [Flags]
    public enum EStatusFlag
    {
        None = 0,
        StopsAction = 1,     // 공격·이동을 멈춤
        BlocksAbility = 2,   // 기물 능력을 못 씀
        Misses = 4,          // 포탑 공격이 빗나감
        Targeted = 8,        // 상대 포탑이 먼저 노림
        Invincible = 16,     // 피해를 받지 않음
        SwitchesSide = 32,   // 병사가 상대편이 되어 싸움
    }
}

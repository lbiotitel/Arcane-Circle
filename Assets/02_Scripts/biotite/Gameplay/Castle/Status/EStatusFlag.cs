using System;

namespace CastleSystem
{
    // 상태이상이 막거나 바꾸는 동작
    [Flags]
    public enum EStatusFlag
    {
        None = 0,
        StopsAction = 1,     // 공격·이동을 멈춤
        BlocksAbility = 2,   // 기물 능력을 못 씀
        Misses = 4,          // 포탑 공격이 빗나감
        Targeted = 8,        // 상대 포탑과 가까운 병사가 먼저 노림
        Invincible = 16,     // 피해를 받지 않음
        SwitchesSide = 32,   // 병사가 상대편이 되어 싸움
        StopsMove = 64,      // 병사가 움직이지 못함 (공격은 한다)
        RunsAway = 128,      // 병사가 자기 성 쪽으로 달아남
        Lured = 256,         // 병사가 상대 성 쪽으로 걸어감
    }
}

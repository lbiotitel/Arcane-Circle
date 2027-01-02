using System;

namespace CastleSystem
{
    // 누구를 노리는지 (여러 개를 함께 켤 수 있다)
    [Flags]
    public enum EAim
    {
        None = 0,
        BackRow = 4,       // 적 성에 가장 가까운 병사 먼저
        GuardFort = 8,     // 우리 성 앞을 지키며 다가온 적 병사만 (병사만)
        Shooters = 16,     // 적 원거리 병사 먼저
        Weakest = 32,      // 체력이 가장 낮은 적 병사 먼저
        WithUnits = 64,    // 우리 병사가 때리는 적 먼저 (포탑만)
        Strongest = 256,   // 체력이 가장 높은 적 병사 먼저
    }
}

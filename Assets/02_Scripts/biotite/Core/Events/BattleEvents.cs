using UnityEngine;

namespace GameEvents
{
    // 플레이어 전투 모드가 켜지거나 꺼졌을 때 (안전 구역을 나가면 켜짐)
    public struct BattleModeChangedEvent
    {
        public bool IsBattle;
    }

    // 파괴의 방 대상이 부서졌을 때 (제한 시간 초과로 사라진 것은 제외)
    public struct EnemyKilledEvent
    {
        public string Id;        // EnemyData.Id
        public bool IsPrism;
    }

    // 적을 전투에 세웠을 때 (도감 발견 기록용)
    public struct EnemySpawnedEvent
    {
        public string Id;        // EnemyData.Id
    }

    // 단계 보스를 처치했을 때
    public struct BossDefeatedEvent
    {
        public string Id;        // 보스가 된 대상의 EnemyData.Id
    }

    // 배틀의 적이 모두 사라졌을 때 (일반 무리 전멸 또는 보스 처치)
    public struct BattleClearedEvent
    {
        public bool IsBoss;
    }

    // 살아 있는 적이 생기거나 모두 사라졌을 때
    public struct FightChangedEvent
    {
        public bool IsFighting;
    }

    // 플레이어가 자동 걷기로 목표 지점에 도착했을 때
    public struct PlayerArrivedEvent
    {
        public Vector3 Position;
        public Quaternion Rotation;
    }
}

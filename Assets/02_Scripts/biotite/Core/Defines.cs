using UnityEngine;

// 프로젝트 전역 상수 모음
public static class Defines
{
    // 여러 클래스가 함께 쓰는 애니메이터 파라미터 해시 (EnemyBase.controller)
    public static class AnimatorParam
    {
        public static readonly int IsWalkingId = Animator.StringToHash("IsWalking");   // 걷는 중 (Bool)
        public static readonly int AttackId = Animator.StringToHash("Attack");         // 공격 (Trigger)
    }

    // Addressables 주소
    public static class Resource
    {
        // Addressables 라벨, 씬 이름과 같은 라벨은 그 씬에 들어갈 때 올리고 나갈 때 내린다
        public static class Label
        {
            public const string TITLE = "Title";
            public const string RUN_SCENE = "RunScene";

            // 오두막(GameScene) 코드가 직접 올리는 종류별 라벨
            public const string DATA = "Data";
            public const string UI = "UI";
            public const string AUDIO = "Audio";
            public const string PREFAB = "Prefab";
        }

        // 게임플레이 프리팹 주소
        public static class Prefab
        {
            public const string ENEMY_DEATH_BLOOD = "Prefab/EnemyDeathBlood";
        }

        // 오디오 클립 주소
        public static class Audio
        {
            public const string SFX_CRIT = "Audio/SFX/Crit";
            public const string SFX_SLASH = "Audio/SFX/Slash";
            public const string SFX_HIT = "Audio/SFX/Hit";
            public const string SFX_RESOURCE_GET = "Audio/SFX/ResourceGet";
            public const string SFX_LOOT_MOVE = "Audio/SFX/LootMove";
            public const string SFX_DEAD = "Audio/SFX/Dead";
            public const string SFX_BUILD = "Audio/SFX/Build";
            public const string SFX_VICTORY = "Audio/SFX/Victory";
        }

        // 데이터 에셋 주소
        public static class Data
        {
            public const string PLAYER_DATA = "Data/PlayerData";
            public const string DEFAULT_STATS = "Data/DefaultStats";
            public const string RUN_MAP = "Data/Run/RunMap";               // 판 규칙
            public const string WAGON_DATA = "Data/Run/WagonData";         // 요새 초기 스탯·격자 규격
            public const string ENEMY_WAGONS = "Data/Run/EnemyWagons";     // 저장된 적 배치 (JSON)
            public const string DEFAULT_ENEMY_STATS = "Data/DefaultEnemyStats";   // 적 전용 기본 스탯
        }
    }
}

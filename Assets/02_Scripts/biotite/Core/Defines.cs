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
            public const string RUN_COMMON = "RunCommon";   // 영지전·대전쟁이 함께 쓰는 것, 한쪽만 쓰는 것은 그 씬 이름 라벨에 둔다
            public const string PIECE_BOOK = "PieceBook";   // 타이틀에서 도감을 연 동안만 올리는 기물
            public const string STATUS = "Status";          // 첫 씬 전에 올리고 내리지 않는 상태이상 데이터
        }

        // 오디오 클립 주소
        public static class Audio
        {
            public const string SFX_HIT = "Audio/SFX/Hit";
            public const string SFX_RESOURCE_GET = "Audio/SFX/ResourceGet";
            public const string SFX_DEAD = "Audio/SFX/Dead";
            public const string SFX_BUILD = "Audio/SFX/Build";
            public const string SFX_VICTORY = "Audio/SFX/Victory";
            public const string SFX_START_MATCHING = "Audio/SFX/StartMatching";
            public const string SFX_WAR_HORN = "Audio/SFX/WarHorn";
            public const string SFX_CLICK = "Audio/SFX/Click";

            public const string BGM_TITLE = "Audio/BGM/Title";
            public const string BGM_PREP = "Audio/BGM/Prep";
            public const string BGM_DUEL = "Audio/BGM/Duel";
        }

        // 파티클 프리팹 주소
        public static class Vfx
        {
            public const string TITLE_METEOR = "Vfx/Title/Meteor";
            public const string TITLE_METEOR_EXPLOSION = "Vfx/Title/MeteorExplosion";
        }

        // 데이터 에셋 주소
        public static class Data
        {
            public const string DEFAULT_STATS = "Data/DefaultStats";
            public const string RUN_MAP = "Data/Run/RunMap";               // 판 규칙
            public const string FUSION_TABLE = "Data/Run/FusionTable";     // 합체 조합 목록
            public const string CASTLE_DATA = "Data/Run/CastleData";         // 성 초기 스탯·격자 규격
            public const string CASTLE_VISUAL = "Data/Run/CastleVisual";     // 성이 함께 쓰는 연출·병사 프리팹
            public const string ENEMY_CASTLES = "Data/Run/EnemyCastles";     // 저장된 적 배치 (JSON)
        }
    }
}

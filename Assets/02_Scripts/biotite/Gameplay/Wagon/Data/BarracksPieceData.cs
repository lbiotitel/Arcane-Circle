using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물, 쿨타임마다 병사 부대를 내보낸다
    [CreateAssetMenu(fileName = "NewBarracksPiece", menuName = "Wagon/Barracks Piece")]
    public class BarracksPieceData : WagonPartData
    {
        [SerializeField] private BasicAttackSkillData unitAttack;     // 병사 평타, 막사마다 따로 만든 에셋
        [SerializeField] private StatBlock unitStats = new StatBlock();   // 병사 하나의 스탯 (병사 스탯 시트), 빠진 스탯은 공용 기본값
        [SerializeField, Min(1)] private int unitSquad = 4;           // 한 번에 나오는 병사 수
        [SerializeField, Min(0f)] private float unitCooldown = 12f;   // 부대를 부르는 간격 (초), 0이면 혼자 부르지 않고 능력으로만 부른다
        [SerializeField, Min(0f)] private float energyCost;           // 부대 하나를 준비하는 동안 나눠 쓰는 행동력
        [SerializeField, Min(1f)] private float unitLifetime = 20f;   // 병사가 싸우는 시간 (초)
        [SerializeField] private RuntimeAnimatorController unitAnimator;   // 병사 모습 (Idle·Walk·Attack), 비우면 프리팹 기본 그림

        [SerializeField] private EUnitMove unitMove;                       // 걸어가는지 날아가는지
        [SerializeField, Min(0.1f)] private float unitScale = 1f;          // 병사 크기 배율
        [SerializeField] private Sprite unitIcon;                          // 툴팁에 띄울 병사 그림 (Idle 첫 프레임)

        public BasicAttackSkillData UnitAttack => unitAttack;
        public RuntimeAnimatorController UnitAnimator => unitAnimator;
        public int UnitSquad => unitSquad;
        public float UnitCooldown => unitCooldown;
        public bool CallsSquads => unitCooldown > 0f;   // 혼자 부대를 부르는지
        public float EnergyCost => energyCost;
        public float UnitLifetime => unitLifetime;
        public StatBlock UnitStats => unitStats;
        public float UnitRange => (float)unitStats.GetBaseValue(EStatType.AttackRange);   // 병사 공격 거리 (m)
        public EUnitMove UnitMove => unitMove;
        public float UnitScale => unitScale;
        public Sprite UnitIcon => unitIcon;
        public int SquadSize => unitSquad;   // 한 번에 내보내는 병사 수
    }
}

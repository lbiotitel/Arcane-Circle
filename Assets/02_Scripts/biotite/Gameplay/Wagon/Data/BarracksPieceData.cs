using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물, 내보낼 병사 부대를 가진다 (부르는 간격과 행동력은 본 행동 능력에 있다)
    [CreateAssetMenu(fileName = "NewBarracksPiece", menuName = "Wagon/Barracks Piece")]
    public class BarracksPieceData : WagonPartData
    {
        [SerializeField] private BasicAttackSkillData unitAttack;     // 병사 평타, 막사마다 따로 만든 에셋
        [SerializeField] private StatBlock unitStats = new StatBlock();   // 병사 하나의 스탯 (병사 스탯 시트), 빠진 스탯은 공용 기본값
        [SerializeField, Min(1)] private int unitSquad = 4;           // 한 번에 나오는 병사 수
        [SerializeField, Min(1f)] private float unitLifetime = 20f;   // 병사가 싸우는 시간 (초)
        [SerializeField] private RuntimeAnimatorController unitAnimator;   // 병사 모습 (Idle·Walk·Attack), 비우면 프리팹 기본 그림

        [SerializeField] private EUnitMove unitMove;                       // 걸어가는지 날아가는지
        [SerializeField, Min(0.1f)] private float unitScale = 1f;          // 병사 크기 배율
        [SerializeField] private Sprite unitIcon;                          // 툴팁에 띄울 병사 그림 (Idle 첫 프레임)

        public BasicAttackSkillData UnitAttack => unitAttack;
        public RuntimeAnimatorController UnitAnimator => unitAnimator;
        public int UnitSquad => unitSquad;
        public bool CallsSquads => Action != null;   // 혼자 부대를 부르는지
        public float UnitCooldown => Action != null ? Action.Every : 0f;      // 부대를 부르는 간격 (초)
        public float EnergyCost => Action != null ? Action.EnergyCost : 0f;   // 부대 하나를 준비하는 동안 나눠 쓰는 행동력
        public float UnitLifetime => unitLifetime;
        public StatBlock UnitStats => unitStats;
        public float UnitRange => (float)unitStats.GetBaseValue(EStatType.AttackRange);   // 병사 공격 거리 (m)
        public EUnitMove UnitMove => unitMove;
        public float UnitScale => unitScale;
        public Sprite UnitIcon => unitIcon;
        public int SquadSize => unitSquad;   // 한 번에 내보내는 병사 수

        /// <summary>대결 중 기물이 직접 할 행동을 만든다.</summary>
        /// <param name="body">기물의 몸</param>
        /// <param name="owner">기물을 실은 마차</param>
        /// <returns>행동, 없으면 null</returns>
        public override IPartAction CreateAction(RunnerPart body, RunnerWagon owner)
        {
            return new Barracks(body, owner);
        }
    }
}

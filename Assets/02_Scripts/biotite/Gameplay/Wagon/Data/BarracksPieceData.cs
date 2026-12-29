using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물, 대결을 시작할 때 한 번 내보낼 병사 부대를 가진다
    [CreateAssetMenu(fileName = "NewBarracksPiece", menuName = "Wagon/Barracks Piece")]
    public class BarracksPieceData : WagonPartData
    {
        [SerializeField] private BasicAttackSkillData unitAttack;     // 병사 평타, 막사마다 따로 만든 에셋
        [SerializeField] private StatBlock unitStats = new StatBlock();   // 병사 하나의 스탯 (병사 스탯 시트), 빠진 스탯은 공용 기본값
        [SerializeField, Min(1)] private int unitSquad = 4;           // 대결마다 내보내는 병사 수
        [SerializeField] private RuntimeAnimatorController unitAnimator;   // 병사 모습 (Idle·Walk·Attack), 비우면 프리팹 기본 그림

        [SerializeField] private EUnitMove unitMove;                       // 걸어가는지 날아가는지
        [SerializeField] private EAttackLayer attackLayer;                 // 병사가 때릴 수 있는 층
        [SerializeField, Min(0.1f)] private float unitScale = 1f;          // 병사 크기 배율
        [SerializeField] private Sprite unitIcon;                          // 툴팁에 띄울 병사 그림 (Idle 첫 프레임)

        public BasicAttackSkillData UnitAttack => unitAttack;
        public RuntimeAnimatorController UnitAnimator => unitAnimator;
        public StatBlock UnitStats => unitStats;
        public float UnitRange => (float)unitStats.GetBaseValue(EStatType.AttackRange);   // 병사 공격 거리 (m)
        public EUnitMove UnitMove => unitMove;
        public EAttackLayer AttackLayer => attackLayer;
        public float UnitScale => unitScale;
        public Sprite UnitIcon => unitIcon;
        public int SquadSize => unitSquad;

        /// <summary>대결 중 기물이 직접 할 행동을 만든다.</summary>
        /// <param name="body">기물의 몸</param>
        /// <param name="owner">기물을 실은 성</param>
        /// <returns>행동, 없으면 null</returns>
        public override IPartAction CreateAction(PartBody body, WagonController owner)
        {
            return new Barracks(body, owner);
        }
    }
}

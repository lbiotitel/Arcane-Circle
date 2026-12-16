using Skills;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물, 쿨타임마다 병사 부대를 내보낸다
    [CreateAssetMenu(fileName = "NewBarracksPiece", menuName = "Wagon/Barracks Piece")]
    public class BarracksPieceData : WagonPartData
    {
        [SerializeField] private BasicAttackSkillData unitAttack;     // 병사 평타
        [SerializeField, Min(1)] private int unitSquad = 4;           // 레벨 1에서 한 번에 나오는 병사 수
        [SerializeField, Min(1f)] private float unitCooldown = 12f;   // 부대를 부르는 간격 (초)
        [SerializeField, Min(0f)] private float energyCost;           // 부대 하나를 준비하는 동안 나눠 쓰는 행동력
        [SerializeField, Min(1f)] private float unitLifetime = 20f;   // 병사가 싸우는 시간 (초)
        [SerializeField, Min(1f)] private float unitRange = 6f;       // 병사 공격 거리 (m)
        [SerializeField] private RuntimeAnimatorController unitAnimator;   // 병사 모습 (Idle·Walk·Attack), 비우면 프리팹 기본 그림

        [SerializeField] private EUnitMove unitMove;                       // 걸어가는지 날아가는지
        [SerializeField, Min(0.1f)] private float unitScale = 1f;          // 병사 크기 배율
        [SerializeField, Min(0.1f)] private float unitHpScale = 1f;        // 병사 최대 체력 배율

        public BasicAttackSkillData UnitAttack => unitAttack;
        public RuntimeAnimatorController UnitAnimator => unitAnimator;
        public int UnitSquad => unitSquad;
        public float UnitCooldown => unitCooldown;
        public float EnergyCost => energyCost;
        public float UnitLifetime => unitLifetime;
        public float UnitRange => unitRange;
        public EUnitMove UnitMove => unitMove;
        public float UnitScale => unitScale;
        public float UnitHpScale => unitHpScale;

        /// <summary>그 레벨의 막사가 한 번에 내보내는 병사 수를 구한다 (레벨마다 1명씩 는다).</summary>
        /// <param name="level">막사 레벨</param>
        /// <returns>병사 수</returns>
        public int SquadSize(int level)
        {
            return unitSquad + level - 1;
        }
    }
}

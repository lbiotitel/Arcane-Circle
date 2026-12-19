
using Skills;
using Stats;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 포탑 기물, 포탑이 쏠 평타와 자기 스탯으로 쓸 기본값(공격력·공속·사거리·치명타)을 가진다
    [CreateAssetMenu(fileName = "NewTurretPiece", menuName = "Wagon/Turret Piece")]
    public class TurretPieceData : WagonPartData
    {
        [SerializeField, FormerlySerializedAs("turretAttack")] private BasicAttackSkillData attack;   // 쏘는 투사체
        [SerializeField] private StatBlock turretStats = new StatBlock();   // 포탑 기본 스탯, 빠진 스탯은 공용 기본값
        [SerializeField, Min(0f)] private float energyCost;   // 한 발에 쓰는 행동력 (타워는 0)
        [SerializeField] private ETurretRole role;            // 노리는 상대

        [SerializeField] private bool isTower;   // 종족이 갖고 시작하는 타워인지 (자기 스탯을 마차 전체에 주고 팔 수 없다)

        public BasicAttackSkillData Attack => attack;
        public StatBlock TurretStats => turretStats;
        public override StatBlock BodyStats => turretStats;
        public float EnergyCost => energyCost;
        public ETurretRole Role => role;
        public override bool IsTower => isTower;

        /// <summary>대결 중 기물이 직접 할 행동을 만든다.</summary>
        /// <param name="body">기물의 몸</param>
        /// <param name="owner">기물을 실은 마차</param>
        /// <returns>행동, 없으면 null</returns>
        public override IPartAction CreateAction(RunnerPart body, RunnerWagon owner)
        {
            return new Turret(body, this, owner);
        }
    }
}

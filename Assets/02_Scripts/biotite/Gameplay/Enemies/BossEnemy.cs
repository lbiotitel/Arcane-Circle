using UnityEngine;

namespace Enemies
{
    // 단계 보스, 크고 체력·보상이 크다, 체력은 머리 위 대신 위쪽 큰 막대로 보인다
    public class BossEnemy : Enemy
    {
        [SerializeField, Min(1f)] private float hpMultiplier = 12f;
        [SerializeField, Min(1f)] private float sizeMultiplier = 1.5f;
        [SerializeField, Min(1f)] private float rewardMultiplier = 20f;

        public override double RewardMultiplier => rewardMultiplier;
        protected override float HpMultiplier => hpMultiplier;
        protected override float SizeMultiplier => sizeMultiplier;
        protected override bool UsesOwnHpBar => false;
    }
}

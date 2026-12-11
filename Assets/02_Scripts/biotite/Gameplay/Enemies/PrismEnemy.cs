using UnityEngine;

namespace Enemies
{
    // 배틀에 가끔 섞여 나오는 무지개 적, 체력·보상이 크다
    public class PrismEnemy : Enemy
    {
        [SerializeField, Min(1f)] private float hpMultiplier = 3f;
        [SerializeField, Min(1f)] private float rewardMultiplier = 15f;

        public override bool IsPrism => true;
        public override double RewardMultiplier => rewardMultiplier;
        protected override float HpMultiplier => hpMultiplier;

        /// <summary>셰이더의 무지개를 켠다.</summary>
        protected override void OnInit()
        {
            SetPrism(true);
        }
    }
}

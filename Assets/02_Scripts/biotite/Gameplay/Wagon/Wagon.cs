using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 진영 하나의 전투 개체인 마차, 상대가 노리고 맞으며 체력이 0이 되면 대결에서 진다 (싸우는 동안만 체력이 재생된다)
    public class Wagon : Entity
    {
        [SerializeField] private Transform targetPoint;   // 적·투사체가 노릴 곳 (마부 자리), 비우면 마차 중심
        private bool regenerating;

        private static readonly EStatType[] GrowthTypes = { EStatType.Damage, EStatType.CritChance, EStatType.CritDamage };   // 포탑에 전파하는 스탯
        private readonly Dictionary<EStatType, double> startValues = new Dictionary<EStatType, double>();

        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        private float bodyRadius;
        public override float BodyRadius => bodyRadius;   // 마부 자리에서 바닥 끝까지 거리 (m)
        public static IReadOnlyList<EStatType> GrowthStats => GrowthTypes;

        /// <summary>마차 데이터로 스탯을 만들고 체력을 가득 채운다.</summary>
        /// <param name="data">마차 데이터</param>
        public void Init(WagonData data)
        {
            InitStats(data.Stats);
            startValues.Clear();
            foreach (EStatType type in GrowthTypes) startValues[type] = Stats.GetValue(type);
            Refill();
        }

        /// <summary>처음보다 오른 만큼을 구한다 (포탑에 전파할 피해·치명타 성장분).</summary>
        /// <param name="type">피해·치명타 스탯</param>
        /// <returns>지금 값 - 처음 값</returns>
        public double GetGrowth(EStatType type)
        {
            return Stats.GetValue(type) - startValues[type];
        }

        /// <summary>조립이 바뀌면 몸 둘레를 맞춘다.</summary>
        /// <param name="radius">마부 자리에서 바닥 끝까지 거리 (m)</param>
        public void SetBodyRadius(float radius)
        {
            bodyRadius = radius;
        }

        /// <summary>체력을 가득 채운다.</summary>
        public void Refill()
        {
            Stats.Increase(EStatType.Hp, MaxHp);
        }

        /// <summary>체력 재생을 켜거나 끈다.</summary>
        /// <param name="on">재생할지</param>
        public void SetRegenerating(bool on)
        {
            regenerating = on;
        }

        /// <summary>재생 중이면 초당 체력 재생만큼 회복한다.</summary>
        private void Update()
        {
            if (regenerating && !IsDead && Stats != null) Stats.Increase(EStatType.Hp, Stats.GetValue(EStatType.HpRegen) * Time.deltaTime);
        }

        /// <summary>부서지면 쓰러짐 효과음을 낸다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            if (IsDead) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_DEAD);
        }
    }
}

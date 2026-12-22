using System;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 쏠 때 한 가지만 하는 특이한 효과들, 조건 + 숫자로 되는 것은 AttackBonusPassive를 쓴다
    // 동전 던지기: 피해 2배 아니면 절반
    [Serializable]
    public class CoinFlipPassiveEffect : PassiveEffect
    {
        /// <summary>동전을 던져 피해를 2배나 절반으로 만든다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            draft.Multiply(EStatType.Damage, Random.value < 0.5f ? 2d : 0.5d);
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "공격할 때 50% 확률로 피해 2배, 아니면 피해 절반";
        }
    }

    // 한 번에 두 발
    [Serializable]
    public class DoubleShotPassiveEffect : PassiveEffect
    {
        /// <summary>발 수를 2로 올린다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            draft.Pellets = Math.Max(draft.Pellets, 2);
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "한 번에 두 발씩 쏜다";
        }
    }

    // 가까울수록 많은 발
    [Serializable]
    public class ScatterShotPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(1)] private int farPellets = 1;    // 사거리 끝에서 쏠 발 수
        [SerializeField, Min(1)] private int nearPellets = 3;   // 코앞에서 쏠 발 수

        /// <summary>대상이 가까울수록 발 수를 늘린다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            float closeness = 1f - Mathf.Clamp01((draft.Target.Position - draft.Position).magnitude / (float)draft.Stats.GetValue(EStatType.AttackRange));
            draft.Pellets = Math.Max(draft.Pellets, Mathf.RoundToInt(Mathf.Lerp(farPellets, nearPellets, closeness)));
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"가까운 적일수록 많이 쏜다 (한 번에 {farPellets}~{nearPellets}발)";
        }
    }

    // 치명타는 행동력을 쓰지 않음
    [Serializable]
    public class FreeCriticalShotPassiveEffect : PassiveEffect
    {
        /// <summary>치명타면 공짜로 만든다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            draft.IsCriticalFree = true;
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "치명타는 행동력을 쓰지 않는다";
        }
    }

    // 공중군을 쏠 때 행동력을 아낌
    [Serializable]
    public class CheapAirShotPassiveEffect : PassiveEffect
    {
        [SerializeField, Range(0f, 1f)] private float ratio;   // 줄일 비율

        /// <summary>떠 있는 공중군이면 행동력 소모를 줄인다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            if (draft.Target is Unit flyer && flyer.IsAirborne) draft.CostCut += ratio;
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"떠 있는 적 공중군을 쏠 때 행동력 소모 -{ratio * 100f:0.#}%";
        }
    }

    // 치명타가 날 때까지 크리티컬 확률이 쌓임
    [Serializable]
    public class CriticalBuildupPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(0f)] private float chance;   // 공격마다 쌓일 확률

        /// <summary>마지막 치명타 뒤로 때린 만큼 크리티컬 확률을 더한다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            draft.Add(EStatType.CritChance, chance * draft.SinceCritical);
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"공격할 때마다 크리티컬 확률 +{chance * 100f:0.#}% (치명타가 나면 처음부터)";
        }
    }

    // 최대 체력만큼 피해 추가
    [Serializable]
    public class MaxHpDamagePassiveEffect : PassiveEffect
    {
        [SerializeField, Min(0f)] private float ratio;   // 피해로 더할 최대 체력 비율

        /// <summary>최대 체력의 비율을 공격력에 대한 배율로 바꿔 더한다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            double attack = draft.Stats.GetValue(EStatType.Attack);
            if (attack > 0d) draft.Add(EStatType.Damage, ratio * scale * draft.MaxHp / attack);
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"병사가 최대 체력의 {ratio * scale * 100d:0.#}%만큼 공격 피해 추가";
        }
    }

    // 체력이 낮은 적 기물을 한 번에 부숨
    [Serializable]
    public class ExecutePassiveEffect : PassiveEffect
    {
        private const double KILL_DAMAGE = 1000d;   // 한 번에 부술 만큼의 피해 배율

        [SerializeField, Range(0f, 1f)] private float threshold;   // 이 체력 비율 아래면 부순다

        /// <summary>체력이 기준보다 낮은 적 기물이면 부술 만큼 피해를 더한다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            if (draft.Target is PartBody weak && weak.HpRatio < threshold) draft.Add(EStatType.Damage, KILL_DAMAGE);
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"병사가 체력이 {threshold * 100f:0}% 아래인 적 기물을 한 번에 부순다";
        }
    }

    // 공격 속도가 충분히 오르면 가까운 다른 기물도 함께 맞힘
    [Serializable]
    public class SplitShotPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(1f)] private float speedRate = 2f;   // 필요한 공격 속도 (기본의 몇 배)

        /// <summary>쏠 때: 공격 속도가 충분하면 나뉘어 꽂히게 적는다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율 (조건이라 쓰지 않는다)</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            if (draft.SpeedRate >= speedRate) draft.IsSplit = true;
        }

        /// <summary>조건과 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"공격 속도가 기본의 {speedRate:0.#}배가 되면 가까운 적 기물 하나도 함께 맞힌다";
        }
    }

    // 행동력이 모자라면 체력으로 쏨
    [Serializable]
    public class PayWithHpPassiveEffect : PassiveEffect
    {
        [SerializeField, Range(0f, 1f)] private float ratio;   // 대신 낼 최대 체력 비율

        /// <summary>쏠 때: 행동력 대신 낼 체력을 적는다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율 (대가라 쓰지 않는다)</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            draft.HpCost += ratio;
        }

        /// <summary>대신 낼 체력을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"행동력이 모자라면 자기 체력 {ratio * 100f:0.#}%를 대신 쓴다";
        }
    }

    // 병사가 첫 공격에 모든 것을 쏟고 쓰러짐
    [Serializable]
    public class SelfDestructPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(0f)] private float damageRate = 1f;   // 피해 배율

        /// <summary>쏠 때: 피해를 곱하고 마지막 공격으로 적는다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            draft.Multiply(EStatType.Damage, damageRate * scale);
            draft.IsLast = true;
        }

        /// <summary>자폭 피해를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"병사가 처음 부딪힌 적에게 자폭한다 (피해 {damageRate * scale * 100d:0.#}%)";
        }
    }
}

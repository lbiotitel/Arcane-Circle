using System;
using Stats;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace WagonSystem
{
    // 맞거나 회복하거나 상태이상에 걸릴 때 끼어드는 특이한 효과들

    // 이웃이 받는 피해를 나눠 받음
    [Serializable]
    [MovedFrom(false, sourceClassName: "DamageShareEffect")]   // 에셋에 저장된 옛 이름
    public class GuardNeighborPassive : PassiveEffect
    {
        [SerializeField, Range(0f, 1f)] private float ratio;   // 대신 받을 비율

        /// <summary>맞을 때: 규칙을 가진 기물이 피해를 나눠 받게 적는다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="scale">수치 배율 (비율이라 쓰지 않는다)</param>
        public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
        {
            draft.Guardian ??= giver;
            draft.GuardRatio += ratio;
        }

        /// <summary>나눠 받는 비율을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"받는 피해의 {ratio * 100f:0.#}%를 대신 받는다";
        }
    }

    // 병사가 쓰러질 피해를 한 번 버티고, 그 뒤 더 세게 때림
    [Serializable]
    [MovedFrom(false, sourceClassName: "LastStandEffect")]   // 에셋에 저장된 옛 이름
    public class SurviveOncePassive : PassiveEffect
    {
        [SerializeField, Min(0f)] private float bonus;   // 버틴 뒤 늘어날 피해

        /// <summary>맞을 때: 쓰러질 피해를 한 번 버티게 적는다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
        {
            draft.Survives = true;
        }

        /// <summary>쏠 때: 이미 버틴 병사면 피해를 더한다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            if (draft.HasSurvived) draft.Add(EStatType.Damage, bonus * scale);
        }

        /// <summary>버티기와 늘어날 피해를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"병사가 쓰러질 피해를 한 번 체력 1로 버틴다, 그 뒤 피해 +{bonus * scale * 100d:0.#}%";
        }
    }

    // 독이 많이 쌓인 기물이 더 아프게 맞음
    [Serializable]
    [MovedFrom(false, sourceClassName: "PoisonFrailtyEffect")]   // 에셋에 저장된 옛 이름
    public class PoisonWeaknessPassive : PassiveEffect
    {
        [SerializeField, Min(1)] private int stacks = 20;   // 필요한 독 겹 수
        [SerializeField, Min(0f)] private float ratio;      // 늘어날 받는 피해

        /// <summary>맞을 때: 독이 충분히 쌓였으면 받는 피해를 늘린다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
        {
            if (draft.Target.Status.Stacks(EStatus.Poison) >= stacks) draft.Rate += ratio * scale;
        }

        /// <summary>겹 수와 늘어날 피해를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"독이 {stacks}겹 쌓이면 받는 피해 +{ratio * scale * 100d:0.#}%";
        }
    }

    // 이웃이 받을 상태이상을 대신 받음
    [Serializable]
    [MovedFrom(false, sourceClassName: "StatusProxyEffect")]   // 에셋에 저장된 옛 이름
    public class TakeStatusPassive : PassiveEffect
    {
        /// <summary>상태이상이 걸릴 때: 규칙을 가진 기물이 대신 받는다.</summary>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>대신 받을 기물</returns>
        public override PlacedPart RedirectStatus(PlacedPart giver)
        {
            return giver;
        }

        /// <summary>대신 받는다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "받을 상태이상을 대신 받는다";
        }
    }

    // 부식된 기물의 회복을 줄임
    [Serializable]
    [MovedFrom(false, sourceClassName: "WitherEffect")]   // 에셋에 저장된 옛 이름
    public class CorrodeHealCutPassive : PassiveEffect
    {
        [SerializeField, Range(0f, 1f)] private float ratio;   // 줄일 비율

        /// <summary>회복할 때: 부식됐으면 회복을 줄인다.</summary>
        /// <param name="draft">이번 회복</param>
        public override void ModifyHeal(HealDraft draft)
        {
            if (draft.Target.Status.Has(EStatus.Corrode)) draft.Cut += ratio;
        }

        /// <summary>줄어들 회복을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"부식되면 받는 회복 -{ratio * 100f:0.#}%";
        }
    }

    // 넘친 회복이 보호막이 됨
    [Serializable]
    [MovedFrom(false, sourceClassName: "OverhealShieldEffect")]   // 에셋에 저장된 옛 이름
    public class OverhealShieldPassive : PassiveEffect
    {
        /// <summary>회복할 때: 넘친 만큼 보호막으로 남기게 적는다.</summary>
        /// <param name="draft">이번 회복</param>
        public override void ModifyHeal(HealDraft draft)
        {
            draft.KeepsExtra = true;
        }

        /// <summary>보호막이 된다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "넘친 회복이 보호막이 된다";
        }
    }
}

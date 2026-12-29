using System;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 맞거나 회복하거나 상태이상에 걸릴 때 끼어드는 특이한 효과들

    // 병사가 쓰러질 피해를 한 번 버티고, 그 뒤 더 세게 때림
    [Serializable]
    public class SurviveOncePassiveEffect : PassiveEffect
    {
        [SerializeField, Min(0f)] private float bonus;   // 버틴 뒤 늘어날 피해

        /// <summary>맞을 때: 쓰러질 피해를 한 번 버티게 적는다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
        {
            draft.IsSurviving = true;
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

    // 병사가 처음 맞는 공격을 튕겨냄
    [Serializable]
    public class BlockFirstHitPassiveEffect : PassiveEffect
    {
        /// <summary>처음 맞는 피해면 튕겨낸다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">효과를 준 기물</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
        {
            draft.IsBlocked |= draft.IsFirst;
        }

        /// <summary>처음 맞는 공격을 튕겨낸다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "병사가 처음 맞는 공격을 튕겨낸다";
        }
    }

    // 독이 많이 쌓인 병사가 더 아프게 맞음
    [Serializable]
    public class PoisonWeaknessPassiveEffect : PassiveEffect
    {
        [SerializeField, Min(1)] private int stacks = 20;   // 필요한 독 겹 수
        [SerializeField, Min(0f)] private float ratio;      // 늘어날 받는 피해

        /// <summary>맞을 때: 독이 충분히 쌓였으면 받는 피해를 늘린다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">패시브를 가진 기물</param>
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

    // 부식된 병사의 회복을 줄임
    [Serializable]
    public class CorrodeHealCutPassiveEffect : PassiveEffect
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
    public class OverhealShieldPassiveEffect : PassiveEffect
    {
        [SerializeField, Range(0f, 1f)] private float maxRatio;   // 채울 수 있는 보호막 (최대 체력 비율), 0이면 제한 없음

        /// <summary>회복할 때: 넘친 만큼 채울 수 있는 보호막 한도를 적는다.</summary>
        /// <param name="draft">이번 회복</param>
        public override void ModifyHeal(HealDraft draft)
        {
            draft.ShieldLimit = Math.Max(draft.ShieldLimit, maxRatio > 0f ? draft.Target.MaxHp * maxRatio : double.PositiveInfinity);
        }

        /// <summary>보호막이 된다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"넘친 회복이 보호막이 된다{(maxRatio > 0f ? $" (최대 체력의 {maxRatio * 100f:0}%까지)" : string.Empty)}";
        }
    }
}

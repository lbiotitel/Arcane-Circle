using System;
using UnityEngine;

namespace WagonSystem
{
    // 병사에게만 하는 특이한 일들, 스탯·무적·회복은 StatBoostEffect·GrantStatusEffect·ChangeHpEffect를 쓴다

    // 병사를 정예로 만듦
    [Serializable]
    public class PromoteUnitEffect : TriggerEffect
    {
        public override bool IsTargetShown => true;

        /// <summary>사건을 일으킨 병사를 정예로 만든다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (context.Event.Unit != null) context.Event.Unit.Promote();
        }

        /// <summary>정예가 된다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"정예로 만든다 (공격력·체력 {Unit.ELITE_STRENGTH:0}배)";
        }
    }

    // 모인 병사를 거대 병사 하나로 합침
    [Serializable]
    public class MergeUnitsEffect : TriggerEffect
    {
        [SerializeField, Min(1f)] private float strength = 10f;   // 합친 병사의 공격력·체력 배율

        /// <summary>이 막사가 부대로 내보낸 병사를 모두 합친다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.WagonController.Army.Merge(context.Owner, strength);
        }

        /// <summary>합쳐진다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"하나로 합쳐진다 (공격력·체력 {strength:0}배)";
        }
    }

    // 병사를 상대 뒤로 순간이동시킴
    [Serializable]
    public class LeapEffect : TriggerEffect
    {
        /// <summary>사건을 일으킨 병사를 상대 뒤로 옮긴다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            context.WagonController.Army.Leap(context.Event.Unit);
        }

        /// <summary>순간이동한다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "적 뒷줄로 순간이동";
        }
    }

    // 적 포탑·막사·병사 모두에게 잠깐 공포를 검 (짧게 되풀이해 기운처럼 쓴다)
    [Serializable]
    public class InflictFearEffect : TriggerEffect
    {
        [SerializeField, Min(0.1f)] private float duration = 0.6f;   // 공포가 남는 시간 (초), 되풀이 간격보다 길게

        /// <summary>적 전체에 공포를 건다 (상태이상을 걸었다는 사건은 내지 않는다).</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (Unit foe in context.Hostile.Army.Alive) if (foe != null && foe.IsTargetable) foe.Status.TryAdd(EStatus.Fear, 0d, context.Owner, duration);
            foreach (PartBody body in context.Rival.Bodies)
            {
                EWagonPartKind kind = body.Part.Data.Kind;
                if (body.Hp > 0d && (kind == EWagonPartKind.Turret || kind == EWagonPartKind.Barracks)) body.Status.TryAdd(EStatus.Fear, 0d, context.Owner, duration);
            }
        }

        /// <summary>공포를 건다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "적 포탑·막사·병사에 공포를 건다 (주는 피해 감소, 봉인되면 받는 피해 증가)";
        }
    }
}

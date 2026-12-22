using System;
using Combat;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 보너스가 붙는 공격: 맞는 적이나 때리는 쪽의 상태
    public enum EAttackCondition
    {
        HasStatus,     // 그 상태이상에 걸림
        StatusKinds,   // 상태이상이 몇 가지 이상 걸림
        Shielded,      // 보호막이 있음 (기물만)
        Armor,         // 장갑 기물
        Piece,         // 병사가 아닌 기물
        Healthier,     // 때리는 쪽보다 체력이 많은 병사
        FullHp,        // 때리는 쪽의 체력이 가득함
        FirstAttacks,  // 처음 몇 번의 공격
        EveryNth,      // N번째 공격마다
        Rested,        // 몇 초 이상 쉰 뒤의 공격 (포탑만)
        Streak,        // 같은 적을 이어 때린 횟수만큼 쌓임 (포탑만)
        Waited,        // 행동력을 기다린 초만큼 쌓임 (포탑만)
        Chain,         // 행동력이 마르지 않고 이어 쏜 횟수만큼 쌓임 (포탑만)
        Idle,          // 직전 공격부터 쉰 초만큼 쌓임 (포탑만)
    }

    // 조건에 맞는 공격을 할 때만 스탯을 올리는 효과
    [Serializable]
    public class AttackBonusPassiveEffect : PassiveEffect
    {
        [SerializeField] private EAttackCondition condition;   // 어떤 공격일 때
        [ShowIf(nameof(condition), EAttackCondition.HasStatus)]
        [SerializeField] private EStatus status;   // 걸려 있어야 할 상태이상
        [ShowIf(nameof(condition), EAttackCondition.StatusKinds, EAttackCondition.FirstAttacks, EAttackCondition.EveryNth, EAttackCondition.Rested)]
        [SerializeField] private int count = 1;    // 조건의 기준 (가짓수·횟수·초)

        [SerializeField] private StatModifier stat;   // 올릴 스탯과 값 (피해·크리티컬 확률·크리티컬 데미지·다음 공격까지의 공격 속도)
        [ShowIf(nameof(condition), EAttackCondition.Streak, EAttackCondition.Waited, EAttackCondition.Chain, EAttackCondition.Idle)]
        [SerializeField] private float max;        // 쌓일 수 있는 최대, 0이면 제한 없음

        /// <summary>조건에 맞는 공격이면 스탯을 더하거나 곱한다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율</param>
        public override void ModifyAttack(AttackDraft draft, double scale)
        {
            double bonus = stat.Value * scale * Count(draft);
            if (max > 0f) bonus = Math.Min(max, bonus);
            if (stat.ModType == EStatModType.PercentMult) draft.Multiply(stat.Type, 1d + bonus);
            else draft.Add(stat.Type, bonus);
        }

        /// <summary>이번 공격에 보너스가 몇 번 붙는지 구한다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <returns>안 맞으면 0, 맞으면 1, 쌓이는 조건이면 쌓인 수</returns>
        private double Count(AttackDraft draft)
        {
            ITargetable target = draft.Target;
            switch (condition)
            {
                case EAttackCondition.Streak:
                    return draft.Streak;
                case EAttackCondition.Waited:
                    return Math.Floor(draft.Waited);
                case EAttackCondition.Chain:
                    return draft.Chain;
                case EAttackCondition.Idle:
                    return float.IsInfinity(draft.Idle) ? 0d : Math.Floor(draft.Idle);   // 첫 공격은 쉰 시간이 없다
            }
            bool isMatch = condition switch
            {
                EAttackCondition.HasStatus => target is IStatusTarget holder && holder.Status.Has(status),
                EAttackCondition.StatusKinds => target is IStatusTarget holder && holder.Status.Count() >= count,
                EAttackCondition.Shielded => target is PartBody body && body.Shield > 0d,
                EAttackCondition.Armor => target is PartBody body && body.Part.Data.Kind == EWagonPartKind.Armor,
                EAttackCondition.Piece => target is PartBody,
                EAttackCondition.Healthier => target is Entity foe && foe.Hp > draft.Hp,
                EAttackCondition.FullHp => draft.Hp >= draft.MaxHp,
                EAttackCondition.FirstAttacks => draft.Number <= count,
                EAttackCondition.EveryNth => count > 0 && draft.Number % count == 0,
                EAttackCondition.Rested => draft.Idle >= count,
                _ => false,
            };
            return isMatch ? 1d : 0d;
        }

        /// <summary>조건과 스탯을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "화상에 걸린 적에게 피해 +30%"</returns>
        public override string Describe(double scale)
        {
            return $"{DescribeCondition()} {EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * scale))}{(max > 0f ? $" (최대 +{max * 100f:0}%)" : string.Empty)}";
        }

        /// <summary>어떤 공격인지 쓴다.</summary>
        /// <returns>예: "화상에 걸린 적에게"</returns>
        private string DescribeCondition()
        {
            return condition switch
            {
                EAttackCondition.HasStatus => $"{StatusStyle.GetName(status)}에 걸린 적에게",
                EAttackCondition.StatusKinds => count > 1 ? $"상태이상이 {count}가지 이상 걸린 적에게" : "상태이상에 걸린 적에게",
                EAttackCondition.Shielded => "보호막이 있는 적에게",
                EAttackCondition.Armor => "적 장갑에게",
                EAttackCondition.Piece => "적 기물에게",
                EAttackCondition.Healthier => "자기보다 체력이 많은 병사에게",
                EAttackCondition.FullHp => "자기 체력이 가득하면",
                EAttackCondition.FirstAttacks => count > 1 ? $"처음 {count}번 공격" : "첫 공격",
                EAttackCondition.EveryNth => $"{count}번째 공격마다",
                EAttackCondition.Rested => $"{count}초 이상 쉬었으면 다음 공격",
                EAttackCondition.Streak => "같은 적을 이어서 공격할 때마다",
                EAttackCondition.Waited => "행동력이 모자라 기다린 1초마다 다음 공격",
                EAttackCondition.Chain => "행동력이 바닥나지 않고 공격할 때마다",
                EAttackCondition.Idle => "다음 공격까지 1초마다",
                _ => string.Empty,
            };
        }
    }
}

using System;
using UnityEngine;

namespace WagonSystem
{
    // 범위 안 기물에 특수 동작을 거는 규칙
    [Serializable]
    public class TraitRule : PieceRule
    {
        [SerializeField] private ETrait trait;
        [SerializeField] private float value;
        [SerializeField] private float max;        // 값이 커질 수 있는 최대나 배율
        [SerializeField] private EStatus status;   // 상태이상을 보는 동작이 쓸 종류

        public ETrait Trait => trait;
        public float Value => value;
        public float Max => max;
        public EStatus Status => status;
        public override bool CountsRounds => trait == ETrait.SellGrow || base.CountsRounds;

        /// <summary>레벨과 개수를 반영한 값을 구한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>값</returns>
        public double Evaluate(WagonLayout layout, PlacedPart giver)
        {
            return value * (IsScaled(trait) ? giver.LevelScale : 1d) * Per.Count(layout, giver);
        }

        /// <summary>레벨을 따라 값이 커지는 동작인지 확인한다 (횟수·범위는 그대로다).</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>커지는지</returns>
        private static bool IsScaled(ETrait trait)
        {
            switch (trait)
            {
                case ETrait.DamageVsStatus:
                case ETrait.CritVsStatus:
                case ETrait.DamageVsShield:
                case ETrait.Streak:
                case ETrait.Patience:
                case ETrait.Hungry:
                case ETrait.UnitShield:
                case ETrait.Frenzy:
                case ETrait.UnitThorns:
                case ETrait.Siege:
                case ETrait.UnitHp:
                case ETrait.RoundGold:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>특수 동작을 수치와 함께 쓴다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            double v = value * (IsScaled(trait) ? scale : 1d);
            string percent = $"{v * 100d:0.#}%";
            return Per.Describe() + trait switch
            {
                ETrait.DoubleShot => "한 번에 두 발씩 쏜다",
                ETrait.Scatter => $"가까운 적일수록 많이 쏜다 (한 번에 {v:0}~{max:0}발)",
                ETrait.Pierce => "적 기물 한 줄을 모두 꿰뚫는다",
                ETrait.HuntWeakest => "체력이 가장 낮은 적 기물을 노린다",
                ETrait.DamageVsStatus => $"{StatusStyle.GetName(status)}에 걸린 적에게 피해 +{percent}",
                ETrait.CritVsStatus => $"{StatusStyle.GetName(status)}에 걸린 적에게 크리티컬 확률 +{percent}",
                ETrait.DamageVsShield => $"보호막이 있는 적에게 피해 +{percent}",
                ETrait.Streak => $"같은 적을 이어서 공격할 때마다 피해 +{percent} (최대 +{max * 100f:0}%)",
                ETrait.Patience => $"행동력이 모자라 기다린 1초마다 다음 공격 피해 +{percent} (최대 +{max * 100f:0}%)",
                ETrait.Overheat => $"공격할 때마다 공격 속도 +{percent} (최대 +{max * 100f:0}%, 행동력이 바닥나면 처음부터)",
                ETrait.Misfire => $"{percent} 확률로 불발",
                ETrait.Jackpot => $"{percent} 확률로 피해 {max:0.#}배",
                ETrait.NthPower => $"{v:0}번째 공격마다 피해 {max:0.#}배",
                ETrait.NthCrit => $"{v:0}번째 공격마다 반드시 치명타",
                ETrait.CritFree => "치명타는 행동력을 쓰지 않는다",
                ETrait.CritBuildup => $"공격할 때마다 크리티컬 확률 +{percent} (치명타가 나면 처음부터)",
                ETrait.BloodPay => $"행동력이 모자라면 자기 체력 {percent}를 대신 쓴다",
                ETrait.Silenced => "공격하지 않는다",
                ETrait.ShareStatus => "맞닿은 포탑이 거는 상태이상을 같이 건다",
                ETrait.Hungry => $"행동력이 3보다 적으면 공격 속도 +{percent}",
                ETrait.Reflect => $"맞을 때 {percent} 확률로 피해를 막고 공격자에게 돌려준다",
                ETrait.DamageCap => $"한 번에 받는 피해가 최대 {v:0.#}",
                ETrait.StatusProxy => "받을 상태이상을 대신 받는다",
                ETrait.DamageShare => $"받는 피해의 {percent}를 대신 받는다",
                ETrait.FirstHits => $"처음 {v:0}번 맞을 때 피해를 받지 않는다",
                ETrait.ShieldKeep => $"남은 보호막의 {percent}를 다음 대결로 가져간다",
                ETrait.OverhealShield => "넘친 회복이 보호막이 된다",
                ETrait.Wither => $"부식된 적 기물이 받는 회복 -{percent}",
                ETrait.UnitShield => $"병사가 체력 {percent}의 보호막을 갖고 나온다",
                ETrait.Frenzy => $"병사가 잃은 체력만큼 공격 속도 증가 (최대 +{percent})",
                ETrait.FirstCrit => "병사의 첫 공격은 반드시 치명타",
                ETrait.Veteran => $"병사가 {v:0}초 넘게 살아남으면 정예가 된다 (공격력·체력 2배)",
                ETrait.UnitRange => $"병사 사거리 +{v:0.#}",
                ETrait.Ambush => "병사가 적 뒷줄에서 나온다",
                ETrait.UnitThorns => $"병사 가시 +{v:0.#}",
                ETrait.Siege => $"병사가 적 병사를 무시하고 기물에 주는 피해 +{percent}",
                ETrait.Hunter => $"병사 이동 속도 +{percent}, 체력이 가장 낮은 적부터 쫓는다",
                ETrait.KillHeal => "병사가 적을 쓰러뜨리면 체력을 가득 회복한다",
                ETrait.Sprint => $"병사가 나온 뒤 {v:0.#}초 동안 공격·이동 속도 2배",
                ETrait.Gather => $"이곳의 병사 {v:0}명이 모이면 하나로 합쳐진다 (공격력·체력 {max:0}배)",
                ETrait.UnitHp => $"병사 최대 체력 {v * 100d:+0.#;-0.#}%",
                ETrait.Mimic => "맞닿은 가장 비싼 기물의 능력을 따라 한다",
                ETrait.WideReach => "맞닿은 범위가 주변 8칸으로 넓어진다",
                ETrait.LevelUp => $"레벨이 {v:0} 높은 것처럼 작동한다",
                ETrait.QuickCount => "N번마다 발동하는 능력의 N이 1 줄어든다 (최소 2)",
                ETrait.PowerUp => $"능력 수치 +{percent}",
                ETrait.RoundGold => $"매 판 골드 +{v:0}",
                ETrait.FreeReroll => $"매 판 다시 뽑기 {v:0}번 무료",
                ETrait.SellGrow => $"판이 지날 때마다 판매 가격 +{v:0}",
                _ => $"기물을 합칠 때 {percent} 확률로 레벨이 하나 더 오른다",
            };
        }
    }
}

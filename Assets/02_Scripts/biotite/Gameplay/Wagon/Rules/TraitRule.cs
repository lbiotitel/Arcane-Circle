using System;
using UnityEngine;

namespace WagonSystem
{
    // 범위 안 기물에 특수 동작을 거는 규칙
    [Serializable]
    public class TraitRule : PieceRule
    {
        [SerializeField] private ETrait trait;   // 기물에 걸 특수 동작 종류
        [SerializeField] private float value;   // 동작의 세기 (확률·비율·횟수·초, 뜻은 동작마다 다름)
        [SerializeField] private float max;        // 값이 커질 수 있는 최대나 배율
        [ShowIf(nameof(trait), ETrait.DamageVsStatus, ETrait.CritVsStatus)]
        [SerializeField] private EStatus status;   // 상태이상을 보는 동작이 쓸 종류

        public ETrait Trait => trait;
        public float Value => value;
        public float Max => max;
        public EStatus Status => status;
        public override bool CountsRounds => trait == ETrait.SellGrow || base.CountsRounds;

        /// <summary>수치 배율과 개수를 반영한 값을 구한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>값</returns>
        public double Evaluate(WagonLayout layout, PlacedPart giver)
        {
            return value * (IsScaled(trait) ? giver.Power : 1d) * Per.Count(layout, giver);
        }

        /// <summary>수치 배율을 따라 값이 커지는 동작인지 확인한다 (횟수·범위는 그대로다).</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>커지는지</returns>
        private static bool IsScaled(ETrait trait)
        {
            switch (trait)
            {
                case ETrait.DamageVsStatus:
                case ETrait.CritVsStatus:
                case ETrait.DamageVsShield:
                case ETrait.DamageVsAnyStatus:
                case ETrait.CritDamageVsStatus:
                case ETrait.DamageVsMultiStatus:
                case ETrait.DamageVsArmor:
                case ETrait.PoisonFrailty:
                case ETrait.Streak:
                case ETrait.Patience:
                case ETrait.Hungry:
                case ETrait.UnitShield:
                case ETrait.Frenzy:
                case ETrait.UnitThorns:
                case ETrait.Siege:
                case ETrait.UnitHp:
                case ETrait.RoundGold:
                case ETrait.UnitSpeed:
                case ETrait.UnitEvasion:
                case ETrait.UnitLeech:
                case ETrait.UnitRegen:
                case ETrait.LastStand:
                case ETrait.SelfDestruct:
                case ETrait.UnitArmor:
                case ETrait.FirstStrike:
                case ETrait.HpStrike:
                case ETrait.GiantSlayer:
                case ETrait.FullHpPower:
                case ETrait.PartDamage:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>특수 동작을 수치와 함께 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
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
                ETrait.DamageVsAnyStatus => $"상태이상에 걸린 적에게 피해 +{percent}",
                ETrait.CritDamageVsStatus => $"상태이상에 걸린 적에게 크리티컬 데미지 +{v:0.##}",
                ETrait.DamageVsMultiStatus => $"상태이상이 {max:0}가지 이상 걸린 적에게 피해 +{percent}",
                ETrait.DamageVsArmor => $"적 장갑에게 피해 +{percent}",
                ETrait.PoisonFrailty => $"독이 {max:0}겹 쌓인 적 기물이 받는 피해 +{percent}",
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
                ETrait.Siege => v > 0d ? $"병사가 적 병사를 무시하고 기물에 주는 피해 +{percent}" : "병사가 적 병사를 무시하고 기물만 공격한다",
                ETrait.Hunter => $"병사 이동 속도 +{percent}, 체력이 가장 낮은 적부터 쫓는다",
                ETrait.KillHeal => "병사가 적을 쓰러뜨리면 체력을 가득 회복한다",
                ETrait.Sprint => max > 0f ? $"병사가 나온 뒤 {v:0.#}초 동안 공격·이동 속도 +{(max - 1f) * 100f:0}%" : $"병사가 나온 뒤 {v:0.#}초 동안 공격·이동 속도 2배",
                ETrait.Gather => $"이곳의 병사 {v:0}명이 모이면 하나로 합쳐진다 (공격력·체력 {max:0}배)",
                ETrait.UnitHp => $"병사 최대 체력 {v * 100d:+0.#;-0.#}%",
                ETrait.Mimic => "맞닿은 가장 비싼 기물의 능력을 따라 한다",
                ETrait.WideReach => "맞닿은 범위가 주변 8칸으로 넓어진다",
                ETrait.QuickCount => "N번마다 발동하는 능력의 N이 1 줄어든다 (최소 2)",
                ETrait.PowerUp => $"능력 수치 +{percent}",
                ETrait.RoundGold => $"매 판 골드 +{v:0}",
                ETrait.FreeReroll => $"매 판 다시 뽑기 {v:0}번 무료",
                ETrait.SellGrow => $"판이 지날 때마다 판매 가격 +{v:0}",
                ETrait.UnitSpeed => $"병사 이동 속도 {v * 100d:+0.#;-0.#}%",
                ETrait.UnitEvasion => $"병사가 {percent} 확률로 공격을 피한다",
                ETrait.UnitLeech => $"병사가 준 피해의 {percent}만큼 자기 체력을 회복한다",
                ETrait.UnitRegen => $"병사가 1초마다 체력 {percent} 회복",
                ETrait.LastStand => $"병사가 쓰러질 피해를 한 번 체력 1로 버틴다, 그 뒤 피해 +{percent}",
                ETrait.SelfDestruct => $"병사가 처음 부딪힌 적에게 자폭한다 (피해 {percent})",
                ETrait.UnitGuard => "병사가 우리 요새 앞을 지키며 공중군도 막는다",
                ETrait.UnitArmor => $"병사가 받는 피해 -{percent}",
                ETrait.FirstStrike => $"병사의 첫 공격 피해 +{percent}",
                ETrait.FirstStun => "병사의 첫 공격이 기절을 건다",
                ETrait.SpawnGuard => $"병사가 나온 뒤 {v:0.#}초 동안 피해를 받지 않는다",
                ETrait.HpStrike => $"병사가 최대 체력의 {percent}만큼 공격 피해 추가",
                ETrait.GiantSlayer => $"병사가 자기보다 체력이 많은 적에게 피해 +{percent}",
                ETrait.FullHpPower => $"병사 체력이 가득하면 피해 +{percent}",
                ETrait.PartDamage => $"병사가 기물에 주는 피해 +{percent}",
                ETrait.AirCostCut => $"떠 있는 적 공중군을 쏠 때 행동력 소모 -{percent}",
                ETrait.AirPull => $"맞힌 적 공중군을 {v:0.#}초 동안 땅으로 끌어내린다",
                ETrait.SquadSize => $"부대 {v:+0;-0}명",
                ETrait.FirstShots => $"처음 {max:0}번 공격 피해 +{v * 100f:0}%",
                ETrait.Rested => $"{max:0.#}초 동안 쏘지 않았으면 다음 공격 피해 +{v * 100f:0}%",
                ETrait.CoinFlip => "공격할 때 50% 확률로 피해 2배, 아니면 피해 절반",
                ETrait.BackRow => "적 뒷줄 기물을 노린다",
                ETrait.ShieldThorns => $"자기 보호막이 있는 동안 가시 +{v:0.#}",
                ETrait.DeathDouble => $"대결 {v:0}초가 지나면 우리 병사가 죽을 때 2명으로 센다",
                ETrait.DiceAdvantage => "우리 주사위는 2번 굴려 높은 쪽을 쓴다",
                ETrait.DiceReroll => "우리 주사위가 1이면 한 번 다시 굴린다",
                ETrait.ChanceUp => $"확률 효과 확률 +{v * 100f:0}%",
                ETrait.Execute => $"병사가 체력이 {v * 100f:0}% 아래인 적 기물을 한 번에 부순다",
                ETrait.ArmorPierce => "보호막을 무시하고, 넘친 피해가 뒤 기물로 이어진다",
                ETrait.SpawnHaste => $"소환 대기 시간 -{v * 100f:0}%",
                ETrait.DreadAura => "이곳의 병사가 살아 있는 동안 적 포탑·막사·병사에 공포를 건다 (주는 피해 감소, 봉인되면 받는 피해 증가)",
                _ => string.Empty,
            };
        }
    }
}

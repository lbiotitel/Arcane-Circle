using System;
using UnityEngine;

namespace WagonSystem
{
    // 특수 동작을 거는 효과 (공통 시점 메서드로 옮기는 중)
    [Serializable]
    public class TraitEffect : PieceEffect
    {
        [SerializeField] private ETrait trait;   // 기물에 걸 특수 동작 종류
        [SerializeField] private float value;   // 동작의 세기 (확률·비율·횟수·초, 뜻은 동작마다 다름)
        [SerializeField] private float max;        // 값이 커질 수 있는 최대나 배율

        public ETrait Trait => trait;
        public float Value => value;
        public float Max => max;
        public override bool CountsRounds => trait == ETrait.SellGrow;

        /// <summary>수치 배율과 개수를 반영한 값을 구한다.</summary>
        /// <param name="rule">이 효과를 담은 규칙</param>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <returns>값</returns>
        public double Evaluate(PieceRule rule, WagonLayout layout, PlacedPart giver)
        {
            return value * (IsScaled(trait) ? giver.Power : 1d) * rule.GetAmount(layout, giver);
        }

        /// <summary>수치 배율을 따라 값이 커지는 동작인지 확인한다 (횟수·범위는 그대로다).</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>커지는지</returns>
        private static bool IsScaled(ETrait trait)
        {
            switch (trait)
            {
                case ETrait.PoisonFrailty:
                case ETrait.UnitShield:
                case ETrait.Frenzy:
                case ETrait.Siege:
                case ETrait.UnitLeech:
                case ETrait.UnitRegen:
                case ETrait.LastStand:
                case ETrait.SelfDestruct:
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
            return trait switch
            {
                ETrait.HuntWeakest => "체력이 가장 낮은 적 기물을 노린다",
                ETrait.PoisonFrailty => $"독이 {max:0}겹 쌓인 적 기물이 받는 피해 +{percent}",
                ETrait.Overheat => $"공격할 때마다 공격 속도 +{percent} (최대 +{max * 100f:0}%, 행동력이 바닥나면 처음부터)",
                ETrait.BloodPay => $"행동력이 모자라면 자기 체력 {percent}를 대신 쓴다",
                ETrait.Silenced => "공격하지 않는다",
                ETrait.ShareStatus => "맞닿은 포탑이 거는 상태이상을 같이 건다",
                ETrait.Reflect => $"맞을 때 {percent} 확률로 피해를 막고 공격자에게 돌려준다",
                ETrait.DamageCap => $"한 번에 받는 피해가 최대 {v:0.#}",
                ETrait.StatusProxy => "받을 상태이상을 대신 받는다",
                ETrait.DamageShare => $"받는 피해의 {percent}를 대신 받는다",
                ETrait.OverhealShield => "넘친 회복이 보호막이 된다",
                ETrait.Wither => $"부식된 적 기물이 받는 회복 -{percent}",
                ETrait.UnitShield => $"병사가 체력 {percent}의 보호막을 갖고 나온다",
                ETrait.Frenzy => $"병사가 잃은 체력만큼 공격 속도 증가 (최대 +{percent})",
                ETrait.Veteran => $"병사가 {v:0}초 넘게 살아남으면 정예가 된다 (공격력·체력 2배)",
                ETrait.Ambush => "병사가 적 뒷줄에서 나온다",
                ETrait.Siege => v > 0d ? $"병사가 적 병사를 무시하고 기물에 주는 피해 +{percent}" : "병사가 적 병사를 무시하고 기물만 공격한다",
                ETrait.Hunter => $"병사 이동 속도 +{percent}, 체력이 가장 낮은 적부터 쫓는다",
                ETrait.KillHeal => "병사가 적을 쓰러뜨리면 체력을 가득 회복한다",
                ETrait.Sprint => max > 0f ? $"병사가 나온 뒤 {v:0.#}초 동안 공격·이동 속도 +{(max - 1f) * 100f:0}%" : $"병사가 나온 뒤 {v:0.#}초 동안 공격·이동 속도 2배",
                ETrait.Gather => $"이곳의 병사 {v:0}명이 모이면 하나로 합쳐진다 (공격력·체력 {max:0}배)",
                ETrait.Mimic => "맞닿은 가장 비싼 기물의 능력을 따라 한다",
                ETrait.WideReach => "맞닿은 범위가 주변 8칸으로 넓어진다",
                ETrait.QuickCount => "N번마다 발동하는 능력의 N이 1 줄어든다 (최소 2)",
                ETrait.PowerUp => $"능력 수치 +{percent}",
                ETrait.SellGrow => $"판이 지날 때마다 판매 가격 +{v:0}",
                ETrait.UnitLeech => $"병사가 준 피해의 {percent}만큼 자기 체력을 회복한다",
                ETrait.UnitRegen => $"병사가 1초마다 체력 {percent} 회복",
                ETrait.LastStand => $"병사가 쓰러질 피해를 한 번 체력 1로 버틴다, 그 뒤 피해 +{percent}",
                ETrait.SelfDestruct => $"병사가 처음 부딪힌 적에게 자폭한다 (피해 {percent})",
                ETrait.UnitGuard => "병사가 우리 요새 앞을 지키며 공중군도 막는다",
                ETrait.FirstStun => "병사의 첫 공격이 기절을 건다",
                ETrait.SpawnGuard => $"병사가 나온 뒤 {v:0.#}초 동안 피해를 받지 않는다",
                ETrait.AirPull => $"맞힌 적 공중군을 {v:0.#}초 동안 땅으로 끌어내린다",
                ETrait.SquadSize => $"부대 {v:+0;-0}명",
                ETrait.BackRow => "적 뒷줄 기물을 노린다",
                ETrait.ShieldThorns => $"자기 보호막이 있는 동안 가시 +{v:0.#}",
                ETrait.DeathDouble => $"대결 {v:0}초가 지나면 우리 병사가 죽을 때 2명으로 센다",
                ETrait.DiceAdvantage => "우리 주사위는 2번 굴려 높은 쪽을 쓴다",
                ETrait.DiceReroll => "우리 주사위가 1이면 한 번 다시 굴린다",
                ETrait.ChanceUp => $"확률 효과 확률 +{v * 100f:0}%",
                ETrait.ArmorPierce => "보호막을 무시하고, 넘친 피해가 뒤 기물로 이어진다",
                ETrait.SpawnHaste => $"소환 대기 시간 -{v * 100f:0}%",
                ETrait.DreadAura => "이곳의 병사가 살아 있는 동안 적 포탑·막사·병사에 공포를 건다 (주는 피해 감소, 봉인되면 받는 피해 증가)",
                _ => string.Empty,
            };
        }
    }
}

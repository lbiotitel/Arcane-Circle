using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 상태이상을 걸 대상
    public enum EStatusPlace
    {
        Target,         // 맞은 대상 (맞았을 때면 공격자)
        EnemyFront,     // 적 앞줄 병사
        EnemyTurrets,   // 모든 적 포탑
        EnemyAll,       // 모든 적 기물
        Source,         // 사건을 일으킨 기물 (적 기물이 발동했을 때 그 기물)
        EnemyPicked,    // 기준으로 고른 적 기물 하나
        EnemyUnit,      // 맞은 적 병사, 없으면 무작위 적 병사 하나
        Receivers,      // 능력이 고른 병사나 기물
        EnemyStrongest,   // 체력이 가장 많은 적 병사 하나
    }

    // 맞은 대상이나 적 기물에게 상태이상을 건다
    [Serializable]
    public class InflictStatusEffect : TriggerEffect
    {
        [SerializeField] private EStatus status;   // 걸 상태이상 종류
        [SerializeField] private EStatusPlace place;   // 누구에게 걸지 (맞은 대상·적 앞줄·모든 적 등)
        [ShowIf(nameof(status), EStatus.Burn, EStatus.Poison)]
        [SerializeField, Min(0f)] private double burnMultiplier = 0.5d;   // 화상·독 1겹의 초당 피해, 성 공격력에 곱할 배율
        [SerializeField, Min(0f)] private float duration;                 // 지속 시간 (초), 0이면 상태이상 데이터를 따른다
        [ShowIf(nameof(place), EStatusPlace.EnemyPicked)]
        [SerializeField] private EPick pick;                              // 고른 적 기물 하나에 걸 때의 기준
        [SerializeField, Min(1)] private int stacks = 1;                  // 한 번에 거는 겹 수

        public string Name => StatusStyle.GetName(status);
        public override bool IsOpponentTargeted => place == EStatusPlace.Target;
        public override bool IsTargetShown => place == EStatusPlace.Receivers;
        public override EBlessing Blessing => EBlessing.Curse;

        /// <summary>남아 있는 대상에게 상태이상을 걸고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            StatContainer stats = context.CastleController.Castle.Stats;
            double damage = stats.GetValue(EStatType.Attack) * stats.GetValue(EStatType.Damage) * burnMultiplier * context.Scale;
            EStatType stackStat = StatusFactory.Get(status).StackStat;
            int maxStacks = stackStat == EStatType.None ? 0 : (int)context.Team.MaxStat(stackStat);
            foreach (IStatusTarget taker in CollectTargets(context))
            {
                if (taker as Object == null || !taker.IsTargetable || !taker.Status.TryAdd(status, damage, context.Owner, duration, stacks, maxStacks)) continue;
                context.EnqueueEvent(ETrigger.StatusApplied, taker.Position, taker, status: status);
            }
        }

        /// <summary>걸 대상을 모은다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>대상 목록</returns>
        private List<IStatusTarget> CollectTargets(TriggerContext context)
        {
            List<IStatusTarget> targets = new List<IStatusTarget>();
            if (place == EStatusPlace.Target) targets.Add(context.Target);
            else if (place == EStatusPlace.Receivers) targets.AddRange(context.Receivers);
            else if (place == EStatusPlace.EnemyFront) targets.AddRange(context.Hostile.Army.FindFrontUnits());
            else if (place == EStatusPlace.Source) targets.Add(context.Rival.FindBody(context.Source));
            else if (place == EStatusPlace.EnemyPicked) targets.Add(context.Hostile.Castle.Lineup.Pick(pick));
            else if (place == EStatusPlace.EnemyUnit) targets.Add(PickUnit(context));
            else if (place == EStatusPlace.EnemyStrongest) targets.Add(context.CastleController.Army.HostileField.FindAimed(EAim.Strongest, context.Position, float.PositiveInfinity));
            else if (place == EStatusPlace.EnemyAll) foreach (PartBody body in context.Rival.Bodies) targets.Add(body);
            else foreach (PartBody body in context.Rival.Bodies) if (body.PartAction is Turret) targets.Add(body);
            return targets;
        }

        /// <summary>맞은 적 병사를 고르고, 병사가 아니면 싸우는 적 병사 중 하나를 고른다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>적 병사, 없으면 null</returns>
        private static Unit PickUnit(TriggerContext context)
        {
            if (context.Target is Unit hit && UnitArmy.IsFighting(hit)) return hit;
            List<Unit> foes = new List<Unit>();
            foreach (Unit unit in context.Hostile.Army.Alive) if (UnitArmy.IsFighting(unit)) foes.Add(unit);
            return foes.Count > 0 ? foes[Random.Range(0, foes.Count)] : null;
        }

        /// <summary>효과를 문구로 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"{Short(scale)} ({Detail(scale)})";
        }

        /// <summary>누구에게 무엇을 거는지만 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "적 앞줄에 화상 부여"</returns>
        public override string Short(double scale)
        {
            string where = place switch
            {
                EStatusPlace.EnemyFront => "적 앞줄에 ",
                EStatusPlace.EnemyTurrets => "모든 적 포탑에 ",
                EStatusPlace.EnemyAll => "모든 적 기물에 ",
                EStatusPlace.Source => "그 적 기물에 ",
                EStatusPlace.EnemyUnit => "적 병사 1명에 ",
                EStatusPlace.EnemyStrongest => "체력이 가장 많은 적 병사에 ",
                EStatusPlace.EnemyPicked => pick switch
                {
                    EPick.Priciest => "가장 비싼 적 기물에 ",
                    _ => "무작위 적 기물에 ",
                },
                _ => string.Empty,
            };
            return stacks > 1 ? $"{where}{Name} {stacks} 부여" : $"{where}{Name} 부여";
        }

        /// <summary>상태이상이 하는 일을 수치와 함께 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>예: "초당 피해 40%"</returns>
        public string Detail(double scale)
        {
            StatusData data = StatusFactory.Get(status);
            float seconds = duration > 0f ? duration : data.Duration;
            if (!data.IsDamageOverTime) return data.Describe(seconds);
            string text = $"{(data.MaxStacks == 0 ? "겹마다 " : string.Empty)}초당 피해 {burnMultiplier * scale * 100d:0}%";
            return seconds >= 999f ? $"{text}, 대결 끝까지" : text;
        }
    }
}

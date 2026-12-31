using System;
using System.Collections.Generic;
using Combat;
using UnityEngine;

namespace CastleSystem
{
    // 병사에게만 하는 특이한 일들, 스탯·무적·회복은 StatBoostEffect·GrantStatusEffect·ChangeHpEffect를 쓴다

    // 병사를 키우거나 변신시킴
    [Serializable]
    public class GrowUnitEffect : TriggerEffect
    {
        [SerializeField] private float strength = 1f;   // 더할 공격력·체력 비율 (1이면 2배)
        [SerializeField] private float size = 0.2f;     // 더할 크기 비율
        [SerializeField, Min(0f)] private float max;    // 커질 수 있는 최대 배율, 0이면 제한 없음

        public override bool IsTargetShown => true;

        /// <summary>받을 병사를 키운다, 남의 큰 병사는 두고 자기가 내보낸 큰 병사만 키운다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (IStatusTarget receiver in context.Receivers)
                if (receiver is Unit unit && (!unit.IsGiant || unit.Part == context.Owner)) unit.Grow(strength * context.Scale, size, max);
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            List<string> changes = new List<string>();
            if (strength != 0f) changes.Add($"공격력·체력 {strength * scale * 100d:+0;-0}%");
            if (size != 0f) changes.Add(size > 0f ? "크기 증가" : "크기 감소");
            if (changes.Count == 0) return "변화 없음";
            string limit = max > 0f ? $" (최대 {max:0.#}배)" : string.Empty;
            return string.Join(", ", changes) + limit;
        }
    }

    // 병사 하나마다 피해를 줌
    [Serializable]
    public class DamageUnitsEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private double damage = 20d;   // 병사마다 줄 피해

        public override bool IsTargetShown => true;

        /// <summary>받을 병사마다 피해를 준다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            DamageContext blow = BlastEffect.CreateDamage(context, damage * context.Scale);
            foreach (IStatusTarget receiver in context.Receivers) if (receiver is Unit unit) unit.TakeDamage(blow);
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"피해 {damage * scale:0}";
        }
    }

    // 병사를 밀쳐내거나 끌어오거나, 바라보는 쪽으로 지나치게 함
    [Serializable]
    public class PushEffect : TriggerEffect
    {
        [SerializeField] private float distance = 2f;   // 우리 성에서 멀어지게 밀 거리 (m), 음수면 끌어온다
        [SerializeField] private bool isDash;           // 미는 대신 바라보는 쪽으로 스쳐 지나가게 할지

        public override bool IsTargetShown => true;

        /// <summary>받을 병사를 민다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (IStatusTarget receiver in context.Receivers)
            {
                if (!(receiver is Unit unit)) continue;
                if (isDash) unit.Dash(distance);
                else unit.Push(distance);
            }
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return isDash ? "적을 스쳐 지나감" : distance > 0f ? "밀쳐냄" : "끌어옴";
        }
    }

    // 막사의 병사를 바침, 바칠 수보다 병사가 많을 때만
    [Serializable]
    public class SacrificeUnitsEffect : TriggerEffect
    {
        [SerializeField, Min(1)] private int count = 5;   // 막사마다 바칠 병사 수

        public override bool IsTargetShown => true;

        /// <summary>받을 막사마다 병사를 바친다, 큰 병사는 바치지 않는다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (PartBody body in context.Targets)
            {
                List<Unit> squad = new List<Unit>();
                foreach (Unit unit in context.CastleController.Army.Alive) if (UnitArmy.IsFighting(unit) && unit.Part == body.Part && !unit.IsGiant) squad.Add(unit);
                for (int i = 0; i < count && squad.Count > count; i++) squad[i].Perish();
            }
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"병사 {count}명을 바침";
        }
    }

    // 가장 많이 다친 우리 병사 하나를 바침, 자기 막사의 병사와 큰 병사는 바치지 않는다
    [Serializable]
    public class SacrificeHurtEffect : TriggerEffect
    {
        /// <summary>바칠 병사가 있으면 쓰러뜨린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            Unit victim = FindVictim(context);
            if (victim != null) victim.Perish();
        }

        /// <summary>바칠 수 있는 병사 중 남은 체력 비율이 가장 낮은 병사를 찾는다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>바칠 병사, 없으면 null</returns>
        private static Unit FindVictim(TriggerContext context)
        {
            Unit victim = null;
            double lowest = double.PositiveInfinity;
            foreach (Unit unit in context.CastleController.Army.Alive)
            {
                if (!UnitArmy.IsFighting(unit) || unit.IsGiant || unit.Part == context.Owner) continue;
                double ratio = unit.Hp / unit.MaxHp;
                if (ratio >= lowest) continue;
                lowest = ratio;
                victim = unit;
            }
            return victim;
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return "가장 많이 다친 우리 병사 1명을 바침";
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
            context.CastleController.Army.Merge(context.Owner, strength);
        }

        /// <summary>합쳐진다고 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            return $"하나로 합쳐진다 (공격력·체력 {strength:0}배)";
        }
    }

    // 병사가 옮겨 갈 자리
    public enum ELeapPlace
    {
        EnemyRear,    // 적 뒷줄
        EnemyFront,   // 적 성 앞
        OurFront,     // 우리 성 앞
    }

    // 병사를 다른 자리로 순간이동시키거나 던짐
    [Serializable]
    public class LeapEffect : TriggerEffect
    {
        private const float SPREAD = 1f;   // 내려앉는 자리를 흩는 반경 (m)

        [SerializeField] private ELeapPlace place;   // 옮겨 갈 자리
        [SerializeField] private bool isThrown;      // 순간이동 대신 날아가는지

        [SerializeField, Min(0f)] private double landingDamage;   // 내려앉을 때 둘레의 적에게 줄 피해, 0이면 없음
        [SerializeField, Min(0f)] private float landingRadius = 1f;   // 그 반경 (m)
        [SerializeField, Min(0f)] private float downTime;             // 내려앉을 때 둘레의 적을 넘어뜨릴 시간 (초), 0이면 없음

        public override bool IsTargetShown => true;

        /// <summary>받을 병사를 옮긴다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            foreach (IStatusTarget receiver in context.Receivers)
            {
                if (!(receiver is Unit unit) || unit.IsGiant && unit.Part != context.Owner) continue;
                Vector3 position = FindPlace(context);
                position.y = unit.Position.y;
                if (isThrown) unit.Throw(position, () => Land(context, position));
                else
                {
                    unit.Leap(position);
                    Land(context, position);
                }
            }
        }

        /// <summary>옮겨 갈 자리를 정한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>조금 흩은 자리</returns>
        private Vector3 FindPlace(TriggerContext context)
        {
            Vector3 point = place switch
            {
                ELeapPlace.EnemyFront => context.Hostile.Castle.FrontEdge,
                ELeapPlace.OurFront => context.CastleController.Castle.FrontEdge,
                _ => context.CastleController.Army.FindRear(),
            };
            Vector2 spread = UnityEngine.Random.insideUnitCircle * SPREAD;
            return point + new Vector3(spread.x, 0f, spread.y);
        }

        /// <summary>내려앉은 자리의 적에게 피해를 주고 넘어뜨린다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="position">내려앉은 자리</param>
        private void Land(TriggerContext context, Vector3 position)
        {
            if (landingDamage > 0d) BlastEffect.Explode(context, position, landingRadius, landingDamage, 0f);
            if (downTime <= 0f) return;
            foreach (Unit foe in context.Hostile.Army.Alive)
                if (UnitArmy.IsFighting(foe) && (foe.Position - position).sqrMagnitude <= landingRadius * landingRadius) foe.Status.TryAdd(EStatus.Down, 0d, context.Owner, downTime);
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string where = place switch
            {
                ELeapPlace.EnemyFront => "적 성 앞으로",
                ELeapPlace.OurFront => "우리 성 앞으로",
                _ => "적 뒷줄로",
            };
            string damage = landingDamage > 0d ? $" (떨어진 자리에 피해 {landingDamage * scale:0})" : string.Empty;
            return $"{where} {(isThrown ? "날아감" : "순간이동")}{damage}{(downTime > 0f ? ", 적을 넘어뜨림" : string.Empty)}";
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
                EPieceKind kind = body.Part.Data.Kind;
                if (kind == EPieceKind.Turret || kind == EPieceKind.Barracks) body.Status.TryAdd(EStatus.Fear, 0d, context.Owner, duration);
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

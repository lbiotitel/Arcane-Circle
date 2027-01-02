using System;
using System.Collections.Generic;
using Combat;
using Items;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CastleSystem
{
    // 폭발이 터지는 자리
    public enum EBlastPlace
    {
        Here,         // 사건이 일어난 자리
        EnemyFront,   // 적 앞줄 병사
        EnemyLine = 3,   // 앞의 적까지 한 줄에 선 적 병사
        EnemySquads,  // 적 분대마다 한가운데
        EnemyRear,    // 적 뒷줄
    }

    // 한 자리에 폭발을 일으켜 둘레의 적 병사에게 피해를 준다
    [Serializable]
    public class BlastEffect : TriggerEffect
    {
        [SerializeField] private EBlastPlace place;   // 폭발이 터질 자리 (사건 자리·적 앞줄·한 줄)
        [SerializeField] private bool isUnitAttack;                     // 고정 피해 대신 쓰러진 병사의 공격력으로 계산할지
        [ShowIf(nameof(isUnitAttack), false)]
        [SerializeField, Min(0f)] private double damage = 20d;          // 줄 피해, 앞서 터진 폭발을 따르면 그 피해에 곱할 비율
        [ShowIf(nameof(isUnitAttack), true)]
        [SerializeField, Min(0f)] private double attackRate = 1d;       // 쓰러진 병사의 공격력에 곱할 배율
        [SerializeField, Min(0.1f)] private float radius = 1.5f;        // 폭발 반경 (m)
        [SerializeField, Min(0f)] private float knockbackPower;         // 맞은 병사를 밀어내는 힘 (m), 0이면 밀지 않는다

        [SerializeField] private GameObject vfxPrefab;   // 터질 때 보여 줄 폭발 VFX
        [SerializeField, Min(0.01f)] private float vfxScale = 1f;   // 폭발 VFX 크기 배율

        /// <summary>자리마다 폭발을 일으킨다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (place == EBlastPlace.EnemyLine)
            {
                List<Entity> hits = new List<Entity>();
                AddLineUnits(context, hits);
                foreach (Entity hit in hits) PlayVfx(context, hit.TargetPoint.position);
                Strike(context, hits, context.Position, damage, knockbackPower);
                return;
            }
            foreach (Vector3 point in FindPoints(context))
            {
                PlayVfx(context, point);
                if (isUnitAttack) ExplodeUnit(context, point);
                else Explode(context, point, radius, damage, knockbackPower);
            }
        }

        /// <summary>폭발이 터질 자리를 모은다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>자리</returns>
        private List<Vector3> FindPoints(TriggerContext context)
        {
            List<Vector3> points = new List<Vector3>();
            if (place == EBlastPlace.Here) points.Add(context.Position);
            else if (place == EBlastPlace.EnemyRear) points.Add(context.CastleController.Army.FindRear());
            else if (place == EBlastPlace.EnemySquads) AddSquadCenters(context, points);
            if (points.Count > 0) return points;
            List<Unit> front = context.Hostile.Army.FindFrontUnits();
            if (front.Count > 0) points.Add(front[UnityEngine.Random.Range(0, front.Count)].TargetPoint.position);
            return points;
        }

        /// <summary>적 분대마다 한가운데를 넣는다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="points">넣을 목록</param>
        private static void AddSquadCenters(TriggerContext context, List<Vector3> points)
        {
            Dictionary<PlacedPart, (Vector3 sum, int count)> squads = new Dictionary<PlacedPart, (Vector3 sum, int count)>();
            foreach (Unit unit in context.Hostile.Army.Alive)
            {
                if (!UnitArmy.IsFighting(unit)) continue;
                squads.TryGetValue(unit.Part, out (Vector3 sum, int count) squad);
                squads[unit.Part] = (squad.sum + unit.Position, squad.count + 1);
            }
            foreach ((Vector3 sum, int count) in squads.Values) points.Add(sum / count);
        }

        /// <summary>때린 쪽에서 적 성 앞까지 이은 줄에 선 적 병사를 넣는다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="hits">넣을 목록</param>
        private void AddLineUnits(TriggerContext context, List<Entity> hits)
        {
            Unit striker = context.Event.Unit;
            Vector3 from = striker != null ? striker.Position : context.OwnerBody.Position;
            Vector3 to = context.Target is ITargetable aimed && aimed as Object != null ? aimed.Position : context.Hostile.Castle.FrontEdge;
            Vector3 line = to - from;
            line.y = 0f;
            Vector3 direction = line.normalized;
            foreach (Unit unit in context.Hostile.Army.Alive)
            {
                if (!UnitArmy.IsFighting(unit)) continue;
                Vector3 offset = unit.Position - from;
                offset.y = 0f;
                float along = Vector3.Dot(offset, direction);
                if (along >= 0f && (offset - direction * along).magnitude <= radius) hits.Add(unit);
            }
        }

        /// <summary>한 자리의 둘레에 있는 적에게 피해를 주고 폭발로 센다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터질 자리</param>
        /// <param name="radius">반경 (m)</param>
        /// <param name="damage">줄 피해</param>
        /// <param name="knockbackPower">병사를 밀어내는 힘 (m)</param>
        public static void Explode(TriggerContext context, Vector3 point, float radius, double damage, float knockbackPower)
        {
            Strike(context, FindHits(context, point, radius), point, damage, knockbackPower);
        }

        /// <summary>한 자리의 둘레에 몸이 닿는 적 병사와 성을 찾는다 (때리는 동안 바뀌지 않게 따로 모은다).</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터질 자리</param>
        /// <param name="radius">반경 (m)</param>
        /// <returns>맞을 적</returns>
        private static List<Entity> FindHits(TriggerContext context, Vector3 point, float radius)
        {
            List<Entity> hits = new List<Entity>();
            foreach (Entity hostile in context.CastleController.Hostiles) if (hostile.IsTargetable && hostile.IsWithin(point, radius)) hits.Add(hostile);
            return hits;
        }

        /// <summary>쓰러진 병사가 자기 공격력으로 둘레의 적을 때리고, 성벽에는 그 병사의 성벽 피해를 곱한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터질 자리</param>
        private void ExplodeUnit(TriggerContext context, Vector3 point)
        {
            if (context.Target is not Unit exploder) return;   // 쓰러진 사건의 병사, 이미 쓰러져 있다
            StatContainer stats = exploder.Stats;
            double damage = stats.GetValue(EStatType.Attack) * stats.GetValue(EStatType.Damage) * attackRate * exploder.DamageRate * context.Scale * context.OwnerAccount.BlastRate;
            foreach (Entity hit in FindHits(context, point, radius))
            {
                double wallRate = hit is Castle ? stats.GetValue(EStatType.WallDamage) : 1d;
                hit.TakeDamage(CreateDamage(exploder, damage * wallRate, knockbackPower));
            }
            NotifyBlasted(context, point, damage);
        }

        /// <summary>폭발을 세고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터진 자리</param>
        /// <param name="damage">폭발의 피해</param>
        private static void NotifyBlasted(TriggerContext context, Vector3 point, double damage)
        {
            context.Team.BlastCount++;
            context.EnqueueEvent(ETrigger.Blasted, point, amount: damage);
        }

        /// <summary>모은 적을 능력을 가진 기물이 때린 것으로 하고 알린다 (성벽은 병사의 공격이 아니라 깎이지 않는다).</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="hits">맞을 적</param>
        /// <param name="point">터진 자리</param>
        /// <param name="damage">줄 피해</param>
        /// <param name="knockbackPower">병사를 밀어내는 힘 (m)</param>
        private static void Strike(TriggerContext context, List<Entity> hits, Vector3 point, double damage, float knockbackPower)
        {
            double amount = damage * context.Scale * context.OwnerAccount.BlastRate;
            DamageContext blow = CreateDamage(context.Owner, amount, knockbackPower);
            foreach (Entity hit in hits) hit.TakeDamage(blow);
            NotifyBlasted(context, point, amount);
        }

        /// <summary>정해진 양의 능력 피해를 만든다.</summary>
        /// <param name="attacker">때린 기물이나 병사</param>
        /// <param name="amount">줄 피해</param>
        /// <param name="knockbackPower">병사를 밀어내는 힘 (m)</param>
        /// <returns>피해 정보</returns>
        public static DamageContext CreateDamage(object attacker, double amount, float knockbackPower = 0f)
        {
            return new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, knockbackPower, attacker);
        }

        /// <summary>터지는 자리와 밀어내는지를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string where = place switch
            {
                EBlastPlace.EnemyFront => "적 앞줄에 폭발",
                EBlastPlace.EnemySquads => "적 분대마다 폭발",
                EBlastPlace.EnemyRear => "적 뒷줄에 폭발",
                EBlastPlace.EnemyLine => "적 한 줄을 꿰뚫고 폭발",
                _ => isUnitAttack ? "주변에 폭발" : "그 자리에 폭발",
            };
            string push = knockbackPower > 0f ? ", 병사를 밀어냄" : string.Empty;
            string amount = isUnitAttack ? $"{attackRate * scale * 100d:0}%" : IsBlastCopied ? $"{damage * scale * 100d:0}%" : $"{damage * scale:0}";
            return $"{where} (피해 {amount}){push}";
        }

        /// <summary>폭발 VFX가 있으면 우리 성에서 튼다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터질 자리</param>
        private void PlayVfx(TriggerContext context, Vector3 point)
        {
            if (vfxPrefab != null) context.CastleController.PlayBlast(vfxPrefab, vfxScale, point);
        }
    }
}

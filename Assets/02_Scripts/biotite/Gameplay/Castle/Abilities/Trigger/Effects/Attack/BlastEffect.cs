using System;
using System.Collections.Generic;
using Combat;
using Items;
using Skills;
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
        OurFront,     // 우리 성 앞
    }

    // 한 자리에 폭발을 일으켜 둘레의 적 병사에게 피해를 준다
    [Serializable]
    public class BlastEffect : TriggerEffect
    {
        private const float VFX_LIFETIME = 2f;   // 폭발 VFX를 치울 때까지 시간 (초)

        [SerializeField] private EBlastPlace place;   // 폭발이 터질 자리 (사건 자리·적 앞줄·한 줄)
        [SerializeField, Min(0f)] private double damageMultiplier = 1d; // 공격력에 곱할 배율
        [SerializeField] private bool isUnitAttack;                     // 성 대신 자폭한 병사의 공격력과 피해 배율로 계산할지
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
                List<IDamageable> hits = new List<IDamageable>();
                AddLineUnits(context, hits);
                foreach (IDamageable hit in hits) PlayVfx(((ITargetable)hit).TargetPoint.position);
                Strike(context, hits, context.Position, damageMultiplier, knockbackPower);
                return;
            }
            foreach (Vector3 point in FindPoints(context))
            {
                PlayVfx(point);
                if (isUnitAttack) ExplodeUnit(context, point);
                else Explode(context, point, radius, damageMultiplier, knockbackPower);
            }
        }

        /// <summary>폭발이 터질 자리를 모은다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>자리</returns>
        private List<Vector3> FindPoints(TriggerContext context)
        {
            List<Vector3> points = new List<Vector3>();
            if (place == EBlastPlace.Here) points.Add(context.Position);
            else if (place == EBlastPlace.OurFront) points.Add(context.CastleController.Castle.FrontEdge);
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
        private void AddLineUnits(TriggerContext context, List<IDamageable> hits)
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
        /// <param name="multiplier">성 공격력에 곱할 배율</param>
        /// <param name="knockbackPower">병사를 밀어내는 힘 (m)</param>
        public static void Explode(TriggerContext context, Vector3 point, float radius, double multiplier, float knockbackPower)
        {
            List<IDamageable> hits = new List<IDamageable>();
            Projectile.CollectCircle(point, radius, context.CastleController.HostileMask, hits, new List<Vector3>());
            Strike(context, hits, point, multiplier, knockbackPower);
        }

        /// <summary>자폭한 병사의 공격력으로 둘레의 적에게 피해를 주고, 성벽에는 그 병사의 성벽 피해를 곱한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터질 자리</param>
        private void ExplodeUnit(TriggerContext context, Vector3 point)
        {
            StatContainer stats = context.Event.Unit.Stats;
            List<IDamageable> hits = new List<IDamageable>();
            Projectile.CollectCircle(point, radius, context.CastleController.HostileMask, hits, new List<Vector3>());
            double power = damageMultiplier * context.Scale * context.OwnerAccount.BlastRate;
            foreach (IDamageable hit in hits)
            {
                double wall = hit is Castle ? stats.GetValue(EStatType.WallDamage) : 1d;
                hit.TakeDamage(new DamageContext(stats.GetValue(EStatType.Attack), power * context.Event.Amount * wall, default(EItemGrade), stats.GetValue(EStatType.Damage), 1d, 0d, 1d, knockbackPower, context.Owner));
            }
            NotifyBlasted(context, point, power);
        }

        /// <summary>폭발을 세고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="point">터진 자리</param>
        /// <param name="power">폭발의 피해 배율</param>
        private static void NotifyBlasted(TriggerContext context, Vector3 point, double power)
        {
            context.Team.BlastCount++;
            context.EnqueueEvent(ETrigger.Blasted, point, amount: power);
        }

        /// <summary>모은 적에게 폭발 피해를 주고 알린다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="hits">맞을 적</param>
        /// <param name="point">터진 자리</param>
        /// <param name="multiplier">성 공격력에 곱할 배율</param>
        /// <param name="knockbackPower">병사를 밀어내는 힘 (m)</param>
        private static void Strike(TriggerContext context, List<IDamageable> hits, Vector3 point, double multiplier, float knockbackPower)
        {
            double power = multiplier * context.Scale * context.OwnerAccount.BlastRate;
            DamageContext damage = CreateDamage(context, power, knockbackPower);
            foreach (IDamageable hit in hits) hit.TakeDamage(damage);
            NotifyBlasted(context, point, power);
        }

        /// <summary>성 공격력을 바탕으로 능력 피해를 만든다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="power">성 공격력에 곱할 배율</param>
        /// <param name="knockbackPower">병사를 밀어내는 힘 (m)</param>
        /// <returns>피해</returns>
        public static DamageContext CreateDamage(TriggerContext context, double power, float knockbackPower = 0f)
        {
            StatContainer stats = context.CastleController.Castle.Stats;
            return new DamageContext(stats.GetValue(EStatType.Attack), power, default(EItemGrade), stats.GetValue(EStatType.Damage), 1d, 0d, 1d, knockbackPower, context.Owner);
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
                EBlastPlace.OurFront => "우리 성 앞에 폭발",
                EBlastPlace.EnemyLine => "적 한 줄을 꿰뚫고 폭발",
                _ => isUnitAttack ? "주변에 폭발" : "그 자리에 폭발",
            };
            string push = knockbackPower > 0f ? ", 병사를 밀어냄" : string.Empty;
            return $"{where} (피해 {damageMultiplier * scale * 100d:0}%){push}";
        }

        /// <summary>폭발 VFX를 틀고 잠시 뒤 치운다.</summary>
        /// <param name="point">터질 자리</param>
        private void PlayVfx(Vector3 point)
        {
            if (vfxPrefab == null) return;
            GameObject vfx = Object.Instantiate(vfxPrefab, point, Quaternion.identity);
            vfx.transform.localScale *= vfxScale;
            ParticleSystem particle = vfx.GetComponentInChildren<ParticleSystem>();
            if (particle != null) particle.Play(true);
            Object.Destroy(vfx, VFX_LIFETIME);
        }
    }
}

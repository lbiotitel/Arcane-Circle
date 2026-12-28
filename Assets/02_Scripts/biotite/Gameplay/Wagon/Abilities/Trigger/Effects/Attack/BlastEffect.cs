using System;
using System.Collections.Generic;
using Combat;
using Items;
using Skills;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WagonSystem
{
    // 폭발이 터지는 자리
    public enum EBlastPlace
    {
        Here,         // 사건이 일어난 자리
        EnemyFront,   // 적 앞줄
        EnemyAll,     // 모든 적 기물
        EnemyLine,    // 맞은 적 기물의 한 줄 (없으면 앞의 적 기물부터)
    }

    // 한 자리에 폭발을 일으켜 둘레의 적 병사와 기물에 피해를 준다
    [Serializable]
    public class BlastEffect : TriggerEffect
    {
        private const float VFX_LIFETIME = 2f;   // 폭발 VFX를 치울 때까지 시간 (초)

        [SerializeField] private EBlastPlace place;   // 폭발이 터질 자리 (사건 자리·적 앞줄·모든 적·한 줄)
        [SerializeField, Min(0f)] private double damageMultiplier = 1d; // 마차 공격력에 곱할 배율
        [SerializeField, Min(0.1f)] private float radius = 1.5f;        // 폭발 반경 (m)
        [SerializeField, Range(0f, 1f)] private float knockbackChance;  // 맞은 병사를 밀어낼 확률

        [SerializeField] private GameObject vfxPrefab;   // 터질 때 보여 줄 폭발 VFX
        [SerializeField, Min(0.01f)] private float vfxScale = 1f;   // 폭발 VFX 크기 배율

        /// <summary>맞은 적 기물이나 앞의 적 기물이 있는 한 줄을 찾는다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>한 줄의 기물</returns>
        private static IReadOnlyList<PartBody> FindLine(TriggerContext context)
        {
            Wagon hostile = context.Hostile.Wagon;
            PartBody origin = context.Target as PartBody ?? hostile.GetTarget(context.OwnerBody != null ? context.OwnerBody.Position : context.Position) as PartBody;
            if (origin == null) return new List<PartBody>();
            List<PartBody> line = hostile.Lineup.GetLine(origin);
            line.Insert(0, origin);
            return line;
        }

        /// <summary>터질 자리를 정해 적에게 피해를 주고 VFX를 낸 뒤 폭발을 알린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            List<IDamageable> hits = new List<IDamageable>();
            Vector3 point = context.Position;
            if (place == EBlastPlace.EnemyAll || place == EBlastPlace.EnemyLine)
            {
                foreach (PartBody body in place == EBlastPlace.EnemyAll ? context.Rival.Bodies : FindLine(context))
                {
                    if (!body.IsTargetable) continue;
                    hits.Add(body);
                    PlayVfx(body.TargetPoint.position);
                }
            }
            else
            {
                if (place == EBlastPlace.EnemyFront)
                {
                    ITargetable front = context.Hostile.Wagon.GetTarget(context.OwnerBody.Position);
                    if (front == null) return;
                    point = front.TargetPoint.position;
                }
                PlayVfx(point);
                Projectile.CollectCircle(point, radius, context.WagonController.HostileMask, hits, new List<Vector3>());
            }
            double power = damageMultiplier * context.Scale * context.OwnerAccount.BlastRate;
            StatContainer stats = context.WagonController.Wagon.Stats;
            DamageContext damage = new DamageContext(stats.GetValue(EStatType.Attack), power, default(EItemGrade), stats.GetValue(EStatType.Damage), 1d, 0d, 1d, knockbackChance, context.Owner);
            foreach (IDamageable hit in hits) hit.TakeDamage(damage);
            context.Team.BlastCount++;
            context.EnqueueEvent(ETrigger.Blasted, point, amount: power);
        }

        /// <summary>터지는 자리와 밀어내는지를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string where = place switch
            {
                EBlastPlace.EnemyFront => "적 앞줄에 폭발",
                EBlastPlace.EnemyAll => "모든 적 기물에 폭발",
                EBlastPlace.EnemyLine => "적 한 줄을 꿰뚫고 폭발",
                _ => "그 자리에 폭발",
            };
            string push = knockbackChance > 0f ? ", 병사를 밀어냄" : string.Empty;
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

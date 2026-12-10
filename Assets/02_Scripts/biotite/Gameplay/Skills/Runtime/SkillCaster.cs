using System;
using System.Collections.Generic;
using Combat;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Skills
{
    // 슬롯 스킬을 만들어 돌리고 투사체·도착 VFX를 풀링해 움직인다, 슬롯이 바뀌었을 때만 다시 만든다
    public class SkillCaster : IDisposable
    {
        private readonly Player self;
        private readonly SkillContainer container;
        private readonly List<SkillBase> skills = new List<SkillBase>();
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<(GameObject prefab, GameObject instance, float remaining)> impacts = new List<(GameObject prefab, GameObject instance, float remaining)>();   // 도착 VFX와 반납까지 남은 시간
        private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
        private readonly List<IDamageable> hitBuffer = new List<IDamageable>();   // 한 번 판정에서 맞은 적
        private readonly List<Vector3> impactBuffer = new List<Vector3>();        // 한 번 판정에서 도착 VFX를 낼 위치
        private bool dirty = true;   // 슬롯이 바뀌어 다시 만들어야 하는지

        public IReadOnlyList<SkillBase> Skills => skills;
        public event Action OnBuilt;   // 슬롯 데이터로 스킬을 다시 만들었음

        public int SelectedIndex { get; private set; }   // 1~8로 고른 스킬 칸 (Skills 순번)
        public event Action<int> OnSelected;             // 고른 칸이 바뀌었음
        public SkillVfxData SelectedVfx => SelectedIndex < skills.Count && skills[SelectedIndex].Data is ActiveSkillData active ? active.Vfx : null;   // 고른 스킬의 범위 데이터, 없으면 null

        /// <summary>시전자와 슬롯 컨테이너를 받아 슬롯 변경을 구독한다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="container">슬롯을 가진 스킬 컨테이너</param>
        public SkillCaster(Player self, SkillContainer container)
        {
            this.self = self;
            this.container = container;
            container.OnSlotsChanged += MarkDirty;
        }

        /// <summary>슬롯이 바뀌었을 때만 슬롯 데이터로 스킬을 다시 만든다.</summary>
        public void BuildIfDirty()
        {
            if (!dirty)
            {
                return;
            }
            dirty = false;
            skills.Clear();
            foreach (SkillData data in container.Slots)
            {
                SkillBase skill = SkillFactory.Create(data, this);
                if (skill != null)
                {
                    skills.Add(skill);
                }
            }
            if (SelectedIndex >= skills.Count) SelectedIndex = 0;
            OnBuilt?.Invoke();
            OnSelected?.Invoke(SelectedIndex);
        }

        /// <summary>index 번째 스킬을 고른다. 그 칸에 스킬이 없으면 무시한다.</summary>
        /// <param name="index">0부터 센 칸 번호</param>
        public void Select(int index)
        {
            if (index < 0 || index >= skills.Count || index == SelectedIndex) return;
            SelectedIndex = index;
            OnSelected?.Invoke(index);
        }

        /// <summary>고른 스킬을 조준점으로 시전한다.</summary>
        /// <param name="aimPoint">조준한 바닥 지점</param>
        /// <returns>시전했는지 (쿨타임·마나 부족이면 false)</returns>
        public bool TryCast(Vector3 aimPoint)
        {
            return SelectedIndex < skills.Count && skills[SelectedIndex].TryCast(self, aimPoint);
        }

        /// <summary>스킬 쿨타임을 돌리고 투사체를 움직이며, 판정이 나면 도착 VFX를 내고 맞은 적에게 효과를 주고, 시간이 끝난 VFX는 풀에 돌려준다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            for (int i = 0; i < skills.Count; i++)
            {
                skills[i].Tick(deltaTime, self);
            }
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = projectiles[i];
                hitBuffer.Clear();
                impactBuffer.Clear();
                bool finished = projectile.Tick(deltaTime, hitBuffer, impactBuffer);
                ApplyStrike(projectile.Context);
                if (finished)
                {
                    projectiles.RemoveAt(i);
                    pools[projectile.Prefab].Release(projectile.Instance);
                }
            }
            for (int i = impacts.Count - 1; i >= 0; i--)
            {
                (GameObject prefab, GameObject instance, float remaining) impact = impacts[i];
                impact.remaining -= deltaTime;
                if (impact.remaining > 0f)
                {
                    impacts[i] = impact;
                    continue;
                }
                impacts.RemoveAt(i);
                pools[impact.prefab].Release(impact.instance);
            }
        }

        /// <summary>시전 효과음을 내고, VFX 프리팹이 있으면 풀에서 꺼내 투사체로 날리고 없으면 바로 판정한다.</summary>
        /// <param name="context">시전 정보</param>
        public void Launch(SkillContext context)
        {
            PlaySfx(context.Data.CastSfxKey);
            GameObject prefab = context.Data.Vfx.Prefab;
            if (prefab != null)
            {
                projectiles.Add(new Projectile(context, GetPool(prefab).Get(), prefab, self.EnemyMask));
                return;
            }
            hitBuffer.Clear();
            impactBuffer.Clear();
            Projectile.StrikeInstant(context, self.EnemyMask, hitBuffer, impactBuffer);
            ApplyStrike(context);
        }

        /// <summary>날아가던 투사체와 도착 VFX를 모두 풀에 돌려준다. 만든 스킬은 다음 입장 때 다시 쓴다.</summary>
        public void Stop()
        {
            foreach (Projectile projectile in projectiles)
            {
                pools[projectile.Prefab].Release(projectile.Instance);
            }
            projectiles.Clear();
            foreach ((GameObject prefab, GameObject instance, float remaining) impact in impacts)
            {
                pools[impact.prefab].Release(impact.instance);
            }
            impacts.Clear();
        }

        /// <summary>슬롯 구독을 해제하고 풀의 VFX를 모두 없앤다. 씬 종료로 먼저 파괴된 VFX는 건너뛴다.</summary>
        public void Dispose()
        {
            container.OnSlotsChanged -= MarkDirty;
            foreach (Projectile projectile in projectiles)
            {
                if (projectile.Instance != null)
                {
                    Object.Destroy(projectile.Instance);
                }
            }
            projectiles.Clear();
            foreach ((GameObject prefab, GameObject instance, float remaining) impact in impacts)
            {
                if (impact.instance != null)
                {
                    Object.Destroy(impact.instance);
                }
            }
            impacts.Clear();
            foreach (ObjectPool<GameObject> pool in pools.Values)
            {
                pool.Dispose();
            }
            pools.Clear();
            skills.Clear();
        }

        /// <summary>슬롯이 바뀌었음을 표시한다.</summary>
        private void MarkDirty()
        {
            dirty = true;
        }

        /// <summary>도착 VFX가 있으면 풀에서 꺼내 그 자리에서 처음부터 재생한다.</summary>
        /// <param name="vfx">스킬 VFX 데이터, 없으면 무시</param>
        /// <param name="position">낼 위치</param>
        private void SpawnImpact(SkillVfxData vfx, Vector3 position)
        {
            if (vfx == null || vfx.ImpactPrefab == null)
            {
                return;
            }
            GameObject instance = GetPool(vfx.ImpactPrefab).Get();
            instance.transform.position = position;
            ParticleSystem particle = instance.GetComponentInChildren<ParticleSystem>();
            if (particle != null)
            {
                particle.Clear(true);
                particle.Play(true);
            }
            impacts.Add((vfx.ImpactPrefab, instance, vfx.ImpactLifetime));
        }

        /// <summary>버퍼에 모인 판정대로 도착 VFX와 효과음을 내고, 맞은 적마다 한 번 몫의 배율로 효과를 실행한다.</summary>
        /// <param name="context">시전 정보</param>
        private void ApplyStrike(SkillContext context)
        {
            if (impactBuffer.Count == 0 && hitBuffer.Count == 0) return;
            foreach (Vector3 position in impactBuffer) SpawnImpact(context.Data.Vfx, position);
            PlaySfx(context.Data.HitSfxKey);
            double perHit = context.SkillDamage / context.Data.Vfx.HitsPerCast;
            foreach (IDamageable target in hitBuffer)
            {
                SkillContext hit = context.WithHit(target, perHit);
                foreach (SkillEffect effect in context.Data.Effects)
                    if (effect != null) effect.Apply(hit);
            }
        }

        /// <summary>주소가 있으면 효과음을 낸다.</summary>
        /// <param name="key">효과음 주소, 비었으면 무음</param>
        private static void PlaySfx(string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                Managers.Audio.PlaySfx(key);
            }
        }

        /// <summary>프리팹의 풀을 가져오고 없으면 만든다.</summary>
        /// <param name="prefab">VFX 프리팹</param>
        /// <returns>프리팹 전용 풀</returns>
        private ObjectPool<GameObject> GetPool(GameObject prefab)
        {
            if (!pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
            {
                pool = new ObjectPool<GameObject>(
                    () => Object.Instantiate(prefab),
                    instance => instance.SetActive(true),
                    instance => instance.SetActive(false),
                    instance =>
                    {
                        if (instance != null)
                        {
                            Object.Destroy(instance);
                        }
                    });
                pools.Add(prefab, pool);
            }
            return pool;
        }
    }
}

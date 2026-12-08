using System;
using System.Collections.Generic;
using Combat;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Skills
{
    // 슬롯 스킬을 만들어 돌리고 투사체를 풀링해 움직인다, 슬롯이 바뀌었을 때만 다시 만든다
    public class SkillCaster : IDisposable
    {
        private readonly Player self;
        private readonly SkillContainer container;
        private readonly List<SkillBase> skills = new List<SkillBase>();
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
        private bool dirty = true;   // 슬롯이 바뀌어 다시 만들어야 하는지

        public IReadOnlyList<SkillBase> Skills => skills;
        public event Action OnBuilt;   // 슬롯 데이터로 스킬을 다시 만들었음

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
            OnBuilt?.Invoke();
        }

        /// <summary>스킬의 발동을 검사하고 투사체를 움직이며, 도착하면 맞히고 lifetime이 끝나면 풀에 돌려준다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="target">현재 대상, 없으면 null</param>
        public void Tick(float deltaTime, ITargetable target)
        {
            for (int i = 0; i < skills.Count; i++)
            {
                skills[i].Tick(deltaTime, self, target);
            }
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = projectiles[i];
                bool finished = projectile.Tick(deltaTime, out bool arrived);
                if (arrived)
                {
                    Hit(projectile.Context);
                }
                if (finished)
                {
                    projectiles.RemoveAt(i);
                    pools[projectile.Prefab].Release(projectile.Instance);
                }
            }
        }

        /// <summary>시전 효과음을 내고, VFX가 있으면 풀에서 꺼내 투사체로 날리고 없으면 바로 맞힌다.</summary>
        /// <param name="context">시전 정보</param>
        public void Launch(SkillContext context)
        {
            PlaySfx(context.Data.CastSfxKey);
            GameObject prefab = context.Data.Vfx != null ? context.Data.Vfx.Prefab : null;
            if (prefab == null)
            {
                Hit(context);
                return;
            }
            projectiles.Add(new Projectile(context, GetPool(prefab).Get(), prefab));
        }

        /// <summary>날아가던 투사체를 모두 풀에 돌려준다. 만든 스킬은 다음 입장 때 다시 쓴다.</summary>
        public void Stop()
        {
            foreach (Projectile projectile in projectiles)
            {
                pools[projectile.Prefab].Release(projectile.Instance);
            }
            projectiles.Clear();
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

        /// <summary>도착 효과음을 내고 스킬 데이터의 효과를 차례로 실행한다.</summary>
        /// <param name="context">시전 정보</param>
        private static void Hit(SkillContext context)
        {
            PlaySfx(context.Data.HitSfxKey);
            foreach (SkillEffect effect in context.Data.Effects)
            {
                if (effect != null)
                {
                    effect.Apply(context);
                }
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

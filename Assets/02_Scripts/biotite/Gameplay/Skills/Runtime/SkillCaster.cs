using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Skills
{
    // 병사나 포탑의 스킬을 몸으로 보여 준다: 평타를 공격 속도마다 쏘아 맞히고, 스킬을 쓰거나 받은 모습을 내며 VFX를 풀링한다
    public class SkillCaster : IDisposable
    {
        private readonly ISkillUser self;
        private SkillData basicAttackSource;   // 평타를 만들 데이터, 없으면 평타를 치지 않는다
        private BasicAttackSkill basicAttack;
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private int impactCount;   // 효과 양 '보통'에서 번갈아 건너뛰려고 센 도착 VFX 수
        private readonly List<(GameObject prefab, GameObject instance, float remaining)> impacts = new List<(GameObject prefab, GameObject instance, float remaining)>();   // 도착 VFX와 반납까지 남은 시간
        private readonly List<(GameObject prefab, GameObject instance, Vector3 offset, float remaining)> bodyVfx = new List<(GameObject prefab, GameObject instance, Vector3 offset, float remaining)>();   // 몸을 따라다니는 스킬 VFX와 반납까지 남은 시간
        private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
        private readonly List<IDamageable> hitBuffer = new List<IDamageable>();   // 한 번 판정에서 맞은 적
        private readonly List<Vector3> impactBuffer = new List<Vector3>();        // 한 번 판정에서 도착 VFX를 낼 위치
        private readonly List<(SkillContext context, int left, float wait)> bursts = new List<(SkillContext context, int left, float wait)>();   // 연발로 남은 발 수와 다음 발까지 시간
        private readonly HashSet<Projectile> followUps = new HashSet<Projectile>();   // 연발의 뒷발, 피해 없이 보여 주기만 한다
        private float rate = 1f;     // 지금 평타 간격이 흐르는 빠르기
        private bool dirty = true;   // 목록이 바뀌어 다시 만들어야 하는지

        public bool IsBasicAttackReady => basicAttack != null && basicAttack.IsReady;   // 평타 간격이 지났는지
        public bool HasPendingHit => projectiles.Exists(projectile => !projectile.HasArrived);   // 아직 날아가는 공격이 있는지
        public Vector3? BeamPoint   // 뿜는 중인 빔이 향한 곳, 없으면 null
        {
            get
            {
                foreach (Projectile projectile in projectiles) if (projectile.IsBeaming) return projectile.EndPosition;
                return null;
            }
        }
        public event Action<ITargetable, Vector3> OnLaunched;   // 공격 하나를 쏨 (노린 대상, 조준점), 연발은 한 번만 알린다
        public event Action<SkillData, bool> OnSkillShown;     // 스킬을 쓰거나 받은 모습을 냄 (스킬, 받은 쪽인지)
        public event Action OnBasicAttacked;   // 평타를 휘둘렀음 (맞았는지와 상관없음)

        #region 준비와 정리

        /// <summary>시전자를 받아 만든다.</summary>
        /// <param name="self">시전자</param>
        public SkillCaster(ISkillUser self)
        {
            this.self = self;
        }

        /// <summary>평타 데이터를 받고, 다음 BuildIfDirty에서 다시 만들게 표시한다.</summary>
        /// <param name="data">평타 데이터 (null이면 평타 없음)</param>
        public void SetBasicAttack(SkillData data)
        {
            basicAttackSource = data;
            dirty = true;
        }

        /// <summary>데이터가 바뀌었을 때만 평타를 다시 만든다.</summary>
        public void BuildIfDirty()
        {
            if (!dirty) return;
            dirty = false;
            basicAttack = basicAttackSource != null ? new BasicAttackSkill(basicAttackSource, this) : null;
        }

        /// <summary>남은 연발을 버리고 날아가던 투사체와 도착 VFX를 모두 풀에 돌려준다. 씬 종료로 먼저 파괴된 VFX는 건너뛴다.</summary>
        public void Stop()
        {
            bursts.Clear();
            followUps.Clear();
            foreach (Projectile projectile in projectiles)
            {
                if (projectile.Instance != null) pools[projectile.Prefab].Release(projectile.Instance);
            }
            projectiles.Clear();
            foreach ((GameObject prefab, GameObject instance, float remaining) impact in impacts)
            {
                if (impact.instance != null) pools[impact.prefab].Release(impact.instance);
            }
            impacts.Clear();
            foreach ((GameObject prefab, GameObject instance, Vector3 offset, float remaining) worn in bodyVfx) if (worn.instance != null) pools[worn.prefab].Release(worn.instance);
            bodyVfx.Clear();
        }

        /// <summary>풀의 VFX를 모두 없앤다. 씬 종료로 먼저 파괴된 VFX는 건너뛴다.</summary>
        public void Dispose()
        {
            bursts.Clear();
            followUps.Clear();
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
            foreach ((GameObject prefab, GameObject instance, Vector3 offset, float remaining) worn in bodyVfx) if (worn.instance != null) Object.Destroy(worn.instance);
            bodyVfx.Clear();
            foreach (ObjectPool<GameObject> pool in pools.Values)
            {
                pool.Dispose();
            }
            pools.Clear();
            basicAttack = null;
        }

        #endregion

        #region 평타

        /// <summary>평타 간격이 지났으면 평타를 친다.</summary>
        /// <param name="aimPoint">평타를 노린 대상이 없을 때 쏠 조준점</param>
        /// <param name="attackTarget">평타가 노릴 대상, 없으면 null</param>
        /// <param name="multiplier">평타의 피해 배율</param>
        /// <param name="critChance">평타의 크리티컬 확률, 음수면 시전자 스탯</param>
        /// <returns>평타를 쳤는지</returns>
        public bool TryBasicAttack(Vector3 aimPoint, ITargetable attackTarget, double multiplier = 1d, double critChance = -1d)
        {
            basicAttack?.SetShot(multiplier, critChance);
            if (basicAttack == null || !basicAttack.TryCast(self, attackTarget, aimPoint)) return false;
            OnBasicAttacked?.Invoke();
            return true;
        }

        /// <summary>평타 간격과 상관없이 평타를 한 번 더 쏜다.</summary>
        /// <param name="target">노릴 대상</param>
        /// <param name="multiplier">이번 공격의 피해 배율</param>
        /// <param name="critChance">이번 공격의 크리티컬 확률, 음수면 시전자 스탯</param>
        public void FireExtra(ITargetable target, double multiplier, double critChance = -1d)
        {
            if (basicAttackSource == null || basicAttackSource.Vfx == null) return;
            Launch(new SkillContext(self, basicAttackSource, basicAttackSource.SkillDamage * multiplier, target.Position, target, null, critChance));
        }

        /// <summary>쏘지 않고 평타 간격만 다시 센다 (빗나간 공격).</summary>
        public void SkipBasicAttack()
        {
            basicAttack?.Skip(self);
        }

        #endregion

        #region 투사체 날리기

        /// <summary>평타 간격을 돌리고 투사체를 움직이며, 판정이 나면 도착 VFX를 내고 맞은 적에게 효과를 주고, 시간이 끝난 VFX는 풀에 돌려준다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="attackRate">평타 간격이 흐르는 빠르기 (투사체는 그대로)</param>
        public void Tick(float deltaTime, float attackRate = 1f)
        {
            rate = attackRate;
            basicAttack?.Tick(deltaTime * attackRate, self);
            TickBursts(deltaTime);
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                if (i >= projectiles.Count) continue;   // 앞선 판정에서 Stop이 불려 목록이 줄었으면 건너뛴다
                Projectile projectile = projectiles[i];
                hitBuffer.Clear();
                impactBuffer.Clear();
                bool finished = projectile.Tick(deltaTime, hitBuffer, impactBuffer);
                if (followUps.Contains(projectile)) hitBuffer.Clear();   // 연발 뒷발은 도착 VFX만 낸다
                ApplyStrike(projectile.Context, projectile);
                if (i >= projectiles.Count || projectiles[i] != projectile) continue;   // 맞힌 결과로 Stop이 불려 이미 정리됨
                if (finished)
                {
                    projectiles.RemoveAt(i);
                    followUps.Remove(projectile);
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
            TickBodyVfx(deltaTime);
        }

        /// <summary>첫 발을 쏘고, 연발이면 남은 발을 간격마다 쏘도록 맡긴다 (피해와 명중은 첫 발에만 있다).</summary>
        /// <param name="context">시전 정보</param>
        public void Launch(SkillContext context)
        {
            OnLaunched?.Invoke(context.AimTarget, context.AimPoint);
            LaunchShot(context);
            int shots = context.Data.Vfx.ShotsPerCast;
            if (shots > 1) bursts.Add((context, shots - 1, context.Data.Vfx.ShotInterval));
        }

        /// <summary>연발로 남은 발을 간격이 될 때마다 쏜다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        private void TickBursts(float deltaTime)
        {
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                (SkillContext context, int left, float wait) burst = bursts[i];
                burst.wait -= deltaTime;
                if (burst.wait > 0f)
                {
                    bursts[i] = burst;
                    continue;
                }
                bursts.RemoveAt(i);
                if (burst.context.Self == null || burst.context.Self.IsDead) continue;
                Projectile followUp = LaunchShot(burst.context);
                if (followUp != null) followUps.Add(followUp);
                if (burst.left > 1) bursts.Add((burst.context, burst.left - 1, burst.context.Data.Vfx.ShotInterval));
            }
        }

        /// <summary>시전 효과음을 내고, VFX 프리팹이 있으면 풀에서 꺼내 투사체로 날리고 없으면 바로 판정한다.</summary>
        /// <param name="context">시전 정보</param>
        /// <returns>날린 투사체, 바로 판정했으면 null</returns>
        private Projectile LaunchShot(SkillContext context)
        {
            PlaySfx(context.Data.CastSfxKey);
            GameObject prefab = context.Data.Vfx.Prefab;
            if (prefab != null)
            {
                Projectile projectile = new Projectile(context, GetPool(prefab, context.Data.Vfx.Scale).Get(), prefab, self.TargetMask, GetBeamLimit());
                projectiles.Add(projectile);
                return projectile;
            }
            hitBuffer.Clear();
            impactBuffer.Clear();
            Projectile.StrikeInstant(context, self.TargetMask, hitBuffer, impactBuffer);
            ApplyStrike(context, null);
            return null;
        }

        /// <summary>빔이 다음 평타와 겹치지 않을 최대 시간을 구한다.</summary>
        /// <returns>지금 평타 간격 (초)</returns>
        private float GetBeamLimit()
        {
            return basicAttack != null && basicAttack.Interval > 0f && rate > 0f ? basicAttack.Interval / rate : float.MaxValue;
        }

        /// <summary>뿜던 빔의 판정과 방출을 바로 끝낸다 (남은 불길은 자연스럽게 사라진다).</summary>
        public void StopBeams()
        {
            foreach (Projectile projectile in projectiles) if (projectile.IsBeaming) projectile.Arrive();
        }

        /// <summary>버퍼에 모인 판정대로 도착 VFX와 효과음을 내고, 맞은 적마다 한 번 몫의 배율로 피해를 준다.</summary>
        /// <param name="context">시전 정보</param>
        /// <param name="projectile">때린 투사체, 바로 판정했으면 null</param>
        private void ApplyStrike(SkillContext context, Projectile projectile)
        {
            if (impactBuffer.Count == 0 && hitBuffer.Count == 0) return;
            foreach (Vector3 position in impactBuffer) SpawnImpact(context.Data.Vfx, position);
            PlaySfx(context.Data.HitSfxKey);
            double perHit = context.SkillDamage / context.Data.Vfx.HitsPerCast;
            foreach (IDamageable target in hitBuffer)
            {
                if (!self.CanHit(target)) continue;
                DealDamage(context.WithHit(target, perHit, projectile != null ? projectile.TakeHitWeight(target) : 1));
            }
        }

        /// <summary>맞은 적이 남아 있으면 시전자 스탯과 스킬 배율로 피해를 준다.</summary>
        /// <param name="context">시전자·맞은 적·스킬 정보</param>
        private static void DealDamage(SkillContext context)
        {
            IDamageable damageable = context.Target;
            if (damageable == null || (damageable as Object) == null) return;
            StatContainer stats = context.Self.Stats;
            damageable.TakeDamage(new DamageContext(
                stats.GetValue(EStatType.Attack),
                context.SkillDamage,
                context.Data.Grade,
                stats.GetValue(EStatType.Damage),
                1d,
                context.CritChance >= 0d ? context.CritChance : stats.GetValue(EStatType.CritChance),
                stats.GetValue(EStatType.CritDamage),
                stats.GetValue(EStatType.KnockbackPower),
                context.Self,
                hitWeight: context.HitWeight));
        }

        #endregion

        #region 스킬을 쓰고 받는 모습

        /// <summary>스킬을 쓰는 모습과 소리를 자기 몸에 낸다 (이미 나오는 중이면 이어지기만 한다).</summary>
        /// <param name="skill">쓴 스킬</param>
        public void ShowCast(SkillData skill)
        {
            if (skill.Vfx == null || skill.Vfx.Prefab == null) return;
            OnSkillShown?.Invoke(skill, false);
            if (Wear(skill.Vfx.Prefab, skill.Vfx.Scale, skill.Vfx.SpawnOffset, skill.Vfx.Lifetime)) PlaySfx(skill.CastSfxKey);
        }

        /// <summary>스킬을 받은 모습을 자기 몸에 낸다 (효과 양이 줄임이면 내지 않는다).</summary>
        /// <param name="skill">받은 스킬</param>
        public void ShowHit(SkillData skill)
        {
            if (skill.Vfx == null || skill.Vfx.ImpactPrefab == null) return;
            OnSkillShown?.Invoke(skill, true);   // 보는 사람의 효과 양은 다를 수 있어 거르기 전에 알린다
            if (Managers.Settings.Graphics.Effects == SettingsSystem.EEffectAmount.Low) return;
            if (Wear(skill.Vfx.ImpactPrefab, skill.Vfx.ImpactScale, skill.Vfx.SpawnOffset, skill.Vfx.ImpactLifetime)) PlaySfx(skill.HitSfxKey);
        }

        /// <summary>몸을 따라다닐 VFX를 내고, 같은 것이 되풀이되는 중이면 남은 시간만 다시 채운다.</summary>
        /// <param name="prefab">VFX 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <param name="offset">발밑에서 떨어진 자리</param>
        /// <param name="lifetime">나와 있을 시간 (초)</param>
        /// <returns>새로 냈는지</returns>
        private bool Wear(GameObject prefab, float scale, Vector3 offset, float lifetime)
        {
            int index = bodyVfx.FindIndex(worn => worn.prefab == prefab);
            if (index >= 0)
            {
                ParticleSystem particle = bodyVfx[index].instance.GetComponentInChildren<ParticleSystem>();
                if (particle != null && particle.main.loop) bodyVfx[index] = (prefab, bodyVfx[index].instance, offset, lifetime);
                return false;   // 한 번 터지는 VFX는 늘리지 않고 끝난 뒤 새로 낸다
            }
            GameObject instance = GetPool(prefab, scale).Get();
            instance.transform.position = self.Position + offset;
            Play(instance);
            bodyVfx.Add((prefab, instance, offset, lifetime));
            return true;
        }

        /// <summary>스킬 VFX를 몸에 붙여 옮기고 시간이 끝난 것을 풀에 돌려준다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        private void TickBodyVfx(float deltaTime)
        {
            for (int i = bodyVfx.Count - 1; i >= 0; i--)
            {
                (GameObject prefab, GameObject instance, Vector3 offset, float remaining) worn = bodyVfx[i];
                worn.remaining -= deltaTime;
                bodyVfx[i] = worn;
                worn.instance.transform.position = self.Position + worn.offset;
                if (worn.remaining > 0f) continue;
                bodyVfx.RemoveAt(i);
                pools[worn.prefab].Release(worn.instance);
            }
        }

        #endregion

        #region 소리와 VFX

        /// <summary>도착 VFX가 있으면 풀에서 꺼내 그 자리에서 처음부터 재생한다.</summary>
        /// <param name="vfx">스킬 VFX 데이터, 없으면 무시</param>
        /// <param name="position">낼 위치</param>
        private void SpawnImpact(SkillVfxData vfx, Vector3 position)
        {
            if (vfx == null || vfx.ImpactPrefab == null)
            {
                return;
            }
            SettingsSystem.EEffectAmount effects = Managers.Settings.Graphics.Effects;
            if (effects == SettingsSystem.EEffectAmount.Low || effects == SettingsSystem.EEffectAmount.Medium && impactCount++ % 2 == 1)
            {
                return;   // 효과 양: 줄임은 내지 않고, 보통은 두 번에 한 번만 낸다
            }
            GameObject instance = GetPool(vfx.ImpactPrefab, vfx.ImpactScale).Get();
            instance.transform.position = position;
            Play(instance);
            impacts.Add((vfx.ImpactPrefab, instance, vfx.ImpactLifetime));
        }

        /// <summary>풀에서 꺼낸 VFX의 파티클을 처음부터 재생한다.</summary>
        /// <param name="instance">VFX</param>
        private static void Play(GameObject instance)
        {
            ParticleSystem particle = instance.GetComponentInChildren<ParticleSystem>();
            if (particle == null) return;
            particle.Clear(true);
            particle.Play(true);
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

        /// <summary>VFX를 만들고 크기 배율을 건다 (파티클이 모두 부모 크기를 따르게 바꾼다).</summary>
        /// <param name="prefab">VFX 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <returns>만든 VFX</returns>
        public static GameObject CreateVfx(GameObject prefab, float scale)
        {
            GameObject instance = Object.Instantiate(prefab);
            if (Mathf.Approximately(scale, 1f)) return instance;
            instance.transform.localScale *= scale;
            foreach (ParticleSystem particle in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particle.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            return instance;
        }

        /// <summary>프리팹의 풀을 가져오고 없으면 만든다.</summary>
        /// <param name="prefab">VFX 프리팹</param>
        /// <param name="scale">새로 만들 때 줄 크기 배율</param>
        /// <returns>프리팹 전용 풀</returns>
        private ObjectPool<GameObject> GetPool(GameObject prefab, float scale)
        {
            if (!pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
            {
                pool = new ObjectPool<GameObject>(
                    () => CreateVfx(prefab, scale),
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

        #endregion
    }
}

using System;
using System.Collections.Generic;
using Combat;
using Skills;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 마차 포탑의 공격, 기물의 스탯으로 행동력을 써서 사거리 안 가장 가까운 상대를 쏜다 (마차면 상대 쪽 줄의 기물부터, 타워는 행동력을 쓰지 않는다)
    public class Turret : ISkillUser, IPartAttacker, IPartAction
    {
        private const string MODEL_HEAD = "Head";       // 포탑 모형에서 도는 머리 자식 이름
        private const string MODEL_MUZZLE = "Muzzle";   // 머리 아래 포구 자식 이름
        private const double AIR_DAMAGE_BONUS = 0.5d;   // 떠 있는 공중군에게 주는 피해 증가
        private const float EXTRA_INTERVAL = 0.1f;      // 능력으로 이어 쏘는 간격 (초)

        private readonly Transform head;        // 적을 향해 도는 머리
        private readonly Transform muzzle;      // 투사체가 나가는 곳
        private readonly TurretMotion motion;   // 발사 동작, 동작이 없는 모형이면 null

        private readonly PartBody body;          // 이 포탑을 단 기물의 몸
        public IStatusTarget Striker => body;    // 가시·반사는 포탑을 단 기물이 받는다
        private readonly TurretPieceData piece;
        private readonly Wagon wagon;            // 행동력을 같이 쓰는 우리 마차
        private readonly DuelEventQueue duelEventQueue;  // 쏜 것을 알릴 사건 줄
        private readonly IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원

        private readonly List<StatModifier> bonuses = new List<StatModifier>();
        private readonly object statSource = new object();   // 기물 스탯·패시브·마차 성장분 수정자의 출처
        private float attackRate;                // 지금 초당 공격 횟수
        private bool isFiring;                   // 싸우는 중인지

        private readonly Queue<double> extraShots = new Queue<double>();   // 능력으로 더 쏠 공격의 피해 배율
        private float extraWait;                 // 다음 추가 발사까지 남은 시간 (초)

        // 이번 대결의 기록 (ResetRecord가 비운다)
        private int shots;              // 이번 대결에서 쏜 횟수
        private float lastShotTime = float.NegativeInfinity;   // 마지막으로 쏜 시각 (쉬었는지 볼 때)
        private int sureCrits;          // 남은 확정 치명타
        private bool? isNextCritical;     // 다음 공격이 치명타인지, 아직 굴리지 않았으면 null
        private int sinceCritical;      // 마지막 치명타 뒤로 쏜 횟수
        private int chain;              // 행동력이 마르지 않고 이어 쏜 횟수
        private double rushRate = 1d;   // 마지막 공격에 효과가 적은 속도 배율
        private float waited;           // 행동력을 기다린 시간 (초)
        private ITargetable lastTarget;   // 직전에 쏜 대상
        private int streak;               // 같은 대상을 이어 쏜 횟수
        private readonly AttackDraft attackDraft = new AttackDraft();   // 이번 공격, 쏠 때마다 다시 적는다

        public PlacedPart Part => body.Part;
        public StatContainer Stats => body.Stats;
        public StatContainer UnitBonusStats => null;   // 포탑은 병사에게 줄 보너스가 없다
        public SkillCaster Caster { get; }
        public Transform CastPoint => muzzle;
        public Vector3 Position => body.Position;
        public LayerMask TargetMask => wagon.TargetMask;
        public bool IsDead => false;   // 부서져도 이미 시작한 연발은 마저 쏜다
        private ETurretRole Role => piece.Role;   // 노리는 상대
        private double ShotCost => piece.EnergyCost * Stats.GetValue(EStatType.EnergyCost) * wagon.EnergyCostRate;   // 기물·마차 배율을 곱한 한 발의 행동력

        #region 준비와 정리

        /// <summary>기물의 몸에서 머리와 포구를 찾고 평타를 준비한다.</summary>
        /// <param name="body">이 포탑을 단 기물의 몸</param>
        /// <param name="piece">포탑 기물 데이터</param>
        /// <param name="owner">노릴 상대와 행동력을 가진 마차</param>
        public Turret(PartBody body, TurretPieceData piece, WagonController owner)
        {
            this.body = body;
            this.piece = piece;
            wagon = owner.Wagon;
            duelEventQueue = owner.DuelEventQueue;
            hostiles = owner.Hostiles;
            head = body.Model.Find(MODEL_HEAD);
            muzzle = head.Find(MODEL_MUZZLE);
            motion = body.Model.GetComponentInChildren<TurretMotion>();
            Caster = new SkillCaster(this);
            Caster.SetBasicAttack(piece.Attack);
            Caster.BuildIfDirty();
        }

        /// <summary>날아가던 투사체와 시전기를 정리한다.</summary>
        public void Dispose()
        {
            Caster.Dispose();
        }

        /// <summary>쏠지 정하고 이번 대결에 쌓인 것을 비운다.</summary>
        /// <param name="isOn">쏠지</param>
        public void SetActive(bool isOn)
        {
            isFiring = isOn;
            if (!isOn) Caster.StopBeams();
            extraShots.Clear();
            ResetRecord();
        }

        /// <summary>쏘던 공격과 날아가던 투사체를 치운다.</summary>
        public void Cancel()
        {
            Caster.Stop();
        }

        /// <summary>이번 대결에 쌓인 발사 기록을 비운다.</summary>
        private void ResetRecord()
        {
            shots = 0;
            lastShotTime = float.NegativeInfinity;
            sureCrits = 0;
            isNextCritical = null;
            sinceCritical = 0;
            chain = 0;
            rushRate = 1d;
            waited = 0f;
            lastTarget = null;
            streak = 0;
        }

        #endregion

        #region 스탯

        /// <summary>기물 스탯·강화·이웃 보너스와 마차의 피해·치명타 성장분을 다시 건다.</summary>
        public void RefreshStats()
        {
            CollectBonuses();
            wagon.AppendGrowth(bonuses);
            Stats.RemoveModifier(statSource);
            foreach (StatModifier stat in bonuses) Stats.AddModifier(stat, statSource);
        }

        /// <summary>기물 스탯(타워는 마차로 가서 뺀다)·강화·받은 이웃 보너스 가운데 포탑에 쓰이는 것을 모은다.</summary>
        private void CollectBonuses()
        {
            bonuses.Clear();
            if (!Part.Data.IsTower) body.EffectAccount.AppendOwnStats(bonuses);
            body.EffectAccount.AppendPieceStats(bonuses);
            bonuses.RemoveAll(stat => StatRoute.StaysOnPiece(stat.Type));
        }

        /// <summary>실제로 쏘는 스탯을 돌려준다.</summary>
        /// <returns>포탑 스탯</returns>
        public StatContainer GetCombatStats()
        {
            return Stats;
        }

        /// <summary>쉬지 않고 쏠 때 1초에 쓰는 행동력을 구한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            return ShotCost * Stats.GetValue(EStatType.AttackSpeed) * body.Speed;
        }

        #endregion

        #region 발사 시점

        /// <summary>쏘는 중이면 노린 적을 보고 평타와 능력으로 더 쏠 공격을 쏜다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            float speedRate = (float)(body.Speed * rushRate);
            attackRate = (float)Stats.GetValue(EStatType.AttackSpeed) * speedRate;
            Caster.Tick(deltaTime, speedRate);
            extraWait -= deltaTime;
            if (!CanShoot())
            {
                Caster.StopBeams();
                return;
            }
            ITargetable target = FindTarget();
            if (target == null) return;
            Face(Caster.BeamPoint ?? target.Position);
            ShootExtraIfReady(target);
            ShootBasicIfReady(target, deltaTime);
        }

        /// <summary>능력으로 더 쏠 공격이 있고 간격이 지났으면 행동력 없이 한 발 쏜다.</summary>
        /// <param name="target">쏠 대상</param>
        private void ShootExtraIfReady(ITargetable target)
        {
            if (extraShots.Count == 0 || extraWait > 0f) return;
            extraWait = EXTRA_INTERVAL;
            PrepareShot(target);
            Shoot(extraShots.Dequeue(), true);
        }

        /// <summary>평타가 준비됐으면 행동력을 내고 쏜다 (못 내면 기다리며 이어 쏘기가 끊긴다).</summary>
        /// <param name="target">쏠 대상</param>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        private void ShootBasicIfReady(ITargetable target, float deltaTime)
        {
            if (!Caster.IsBasicAttackReady) return;
            PrepareShot(target);
            if (!TryPay())
            {
                waited += deltaTime;
                chain = 0;
                rushRate = 1d;
                return;
            }
            Shoot(1d, false);
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, wagon.Side, Part, target.Position));
        }

        /// <summary>노릴 적이 있으면 행동력 없이 이어 쏜다.</summary>
        /// <param name="count">쏠 횟수</param>
        /// <param name="multiplier">피해 배율</param>
        /// <param name="wait">첫 발을 늦출 시간 (초)</param>
        public void Activate(int count, double multiplier, float wait)
        {
            ITargetable target = CanShoot() ? FindTarget() : null;
            if (target == null) return;
            extraWait = Mathf.Max(extraWait, wait);
            for (int i = 0; i < count; i++)
            {
                extraShots.Enqueue(multiplier);
                duelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, wagon.Side, Part, target.Position));
            }
        }

        /// <summary>쏠 수 있는 상태인지 확인한다.</summary>
        /// <returns>쏠 수 있는지</returns>
        private bool CanShoot()
        {
            return isFiring && !Part.PartDuelState.Status.HasFlag(EStatusFlag.StopsAction) && body.EffectAccount.Get(EStatType.HoldsFire) <= 0d;
        }

        #endregion

        #region 한 발 쏘기

        /// <summary>다음 공격의 정보를 적고 걸린 효과들이 고치게 한다.</summary>
        /// <param name="target">쏠 대상</param>
        private void PrepareShot(ITargetable target)
        {
            attackDraft.Reset(target, Position, Stats, body.Hp, body.MaxHp, shots + 1);
            attackDraft.Idle = Time.time - lastShotTime;
            attackDraft.Waited = waited;
            attackDraft.Streak = target == lastTarget ? streak + 1 : 0;
            attackDraft.SinceCritical = sinceCritical;
            attackDraft.Chain = chain + 1;
            attackDraft.SpeedRate = body.EffectAccount.Speed;
            if (target is Unit flyer && flyer.IsAirborne) attackDraft.Add(EStatType.Damage, AIR_DAMAGE_BONUS);
            body.EffectAccount.ModifyAttack(attackDraft);
        }

        /// <summary>한 발의 행동력을 낸다 (모자라면 패시브에 따라 자기 체력을 낸다).</summary>
        /// <returns>냈는지</returns>
        private bool TryPay()
        {
            isNextCritical ??= RollCritical();
            double cost = isNextCritical.Value && attackDraft.IsCriticalFree ? 0d : ShotCost;
            if (wagon.Energy.TrySpend(cost * Math.Max(0d, 1d - attackDraft.CostCut))) return true;
            if (attackDraft.HpCost <= 0d) return false;
            body.Lose(body.MaxHp * attackDraft.HpCost);
            return true;
        }

        /// <summary>적힌 대로 한 번 공격한다: 빗나가지 않으면 피해 배율과 치명타를 정해 발 수만큼 쏜다.</summary>
        /// <param name="multiplier">피해 배율</param>
        /// <param name="isExtra">능력으로 더 쏘는 공격인지</param>
        private void Shoot(double multiplier, bool isExtra)
        {
            ITargetable target = attackDraft.Target;
            if (Part.PartDuelState.Status.HasFlag(EStatusFlag.Misses))
            {
                if (!isExtra) Caster.SkipBasicAttack();
                return;
            }
            bool isCritical = isExtra ? RollCritical() : isNextCritical ?? RollCritical();
            if (!isExtra) isNextCritical = null;
            multiplier *= GetMultiplier(isCritical);
            shots++;
            streak = attackDraft.Streak;
            lastTarget = target;
            lastShotTime = Time.time;
            double critChance = isCritical ? 1d : 0d;
            if (isExtra) Caster.FireExtra(target, multiplier, critChance);
            else Caster.TryBasicAttack(target.Position, target, multiplier, critChance);
            for (int i = attackDraft.Pellets; i > 1; i--) Caster.FireExtra(target, multiplier, critChance);
            if (attackDraft.IsSplit) FireSplit(target, multiplier, critChance);
            PlayMotion();
            if (isCritical && sureCrits > 0) sureCrits--;
            sinceCritical = isCritical ? 0 : sinceCritical + 1;
            chain++;
            rushRate = attackDraft.Get(EStatType.ActionSpeed, 1d);
            waited = 0f;
        }

        /// <summary>기물을 쏘는 중이면 가장 가까운 다른 기물에도 같은 피해로 한 발 쏜다.</summary>
        /// <param name="target">쏜 대상</param>
        /// <param name="multiplier">피해 배율</param>
        /// <param name="critChance">크리티컬 확률</param>
        private void FireSplit(ITargetable target, double multiplier, double critChance)
        {
            PartBody other = target is PartBody hit ? Wagon.FindAlive(hostiles)?.Lineup.FindNearest(hit) : null;
            if (other != null) Caster.FireExtra(other, multiplier, critChance);
        }

        /// <summary>모형에 발사 동작이 있으면 연발 수와 지금 공격 속도에 맞춰 움직인다.</summary>
        private void PlayMotion()
        {
            if (motion == null) return;
            SkillVfxData vfx = piece.Attack.Vfx;
            if (vfx != null) motion.Play(vfx.ShotsPerCast, vfx.ShotInterval, attackRate);
        }

        #endregion

        #region 치명타와 피해 배율

        /// <summary>다음 공격 몇 번을 치명타로 만든다.</summary>
        /// <param name="count">횟수</param>
        public void AddSureCrits(int count)
        {
            sureCrits += count;
        }

        /// <summary>이번 공격이 치명타인지 정한다.</summary>
        /// <returns>치명타인지</returns>
        private bool RollCritical()
        {
            if (sureCrits > 0) return true;
            double chance = attackDraft.Get(EStatType.CritChance, Stats.GetValue(EStatType.CritChance));
            if (attackDraft.Target is IStatusTarget holder) chance += holder.Stats.GetValue(EStatType.CritTaken);
            return Random.value < chance;
        }

        /// <summary>이번 공격의 피해 배율을 구한다.</summary>
        /// <param name="isCritical">치명타인지</param>
        /// <returns>피해 배율</returns>
        private double GetMultiplier(bool isCritical)
        {
            double bonus = attackDraft.Get(EStatType.Damage, 1d);
            if (isCritical) bonus *= CritDamageRate();
            return bonus * Stats.GetValue(EStatType.DamageDealt);
        }

        /// <summary>이번 공격에 더할 크리티컬 데미지를 치명타 배율에 대한 비율로 구한다.</summary>
        /// <returns>피해에 곱할 비율</returns>
        private double CritDamageRate()
        {
            double critDamage = Stats.GetValue(EStatType.CritDamage);
            return critDamage > 0d ? attackDraft.Get(EStatType.CritDamage, critDamage) / critDamage : 1d;
        }

        #endregion

        #region 대상 찾기

        /// <summary>대인 포탑은 병사만, 공성 포탑은 병사를 뺀 상대만 맞힌다.</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>피해를 주는지</returns>
        public bool CanHit(IDamageable hit)
        {
            return Role switch
            {
                ETurretRole.AntiUnit => hit is Unit,
                ETurretRole.Siege => hit is not Unit,
                _ => true,
            };
        }

        /// <summary>표식이 걸린 기물, 가장 약한 기물(패시브가 있으면), 사거리 안 가장 가까운 공중군, 가장 가까운 상대 순서로 고른다 (공성은 병사를, 대인은 기물을 건너뛴다).</summary>
        /// <returns>쏠 대상, 없으면 null</returns>
        private ITargetable FindTarget()
        {
            Wagon hostile = Wagon.FindAlive(hostiles);
            if (Role == ETurretRole.AntiUnit) hostile = null;   // 대인은 기물을 노리지 않는다
            PartBody marked = hostile?.Lineup.FindTargeted();
            if (marked != null) return marked;
            ITargetable aimed = hostile != null ? hostile.FindAimed(body.EffectAccount.Aim) : null;
            if (aimed != null) return aimed;
            float range = (float)Stats.GetValue(EStatType.AttackRange);
            Entity flyer = FindNearest(Position, range, true);
            if (flyer != null) return flyer;
            Entity nearest = FindNearest(Position, range, false);
            return nearest is Wagon found ? found.GetTarget(Position) : nearest;
        }

        /// <summary>중심에서 반경 안의 가장 가까운 살아 있는 상대 전투원을 찾는다.</summary>
        /// <param name="center">중심</param>
        /// <param name="radius">반경 (m)</param>
        /// <param name="isAirOnly">떠 있는 공중군만 볼지</param>
        /// <returns>상대, 없으면 null</returns>
        private Entity FindNearest(Vector3 center, float radius, bool isAirOnly)
        {
            float nearestSqr = radius * radius;
            Entity nearest = null;
            foreach (Entity enemy in hostiles)
            {
                if (enemy == null || !enemy.IsTargetable) continue;
                if (Role == ETurretRole.Siege && enemy is Unit || Role == ETurretRole.AntiUnit && enemy is Wagon) continue;
                if (isAirOnly && !(enemy is Unit flyer && flyer.IsAirborne)) continue;
                float gap = Mathf.Max(0f, (enemy.Position - center).magnitude - enemy.BodyRadius);
                float sqr = gap * gap;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }

        /// <summary>머리를 그 점 쪽으로 돌린다.</summary>
        /// <param name="point">바라볼 곳</param>
        private void Face(Vector3 point)
        {
            Vector3 look = point - head.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);
        }

        #endregion
    }
}

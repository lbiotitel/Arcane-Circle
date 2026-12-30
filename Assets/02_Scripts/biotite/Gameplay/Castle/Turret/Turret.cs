using System;
using System.Collections.Generic;
using Combat;
using Skills;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 성 포탑의 공격, 기물의 스탯으로 사거리 안의 적 병사를 쏜다 (공성은 체력이 많은 병사, 대인은 체력이 적은 병사, 일반은 가까운 병사부터)
    public class Turret : ISkillUser, IPartAttacker, IPartAction
    {
        private const string MODEL_HEAD = "Head";       // 포탑 모형에서 도는 머리 자식 이름
        private const string MODEL_MUZZLE = "Muzzle";   // 머리 아래 포구 자식 이름
        private const double AIR_DAMAGE_BONUS = 0.5d;   // 떠 있는 공중군에게 주는 피해 증가
        private const float EXTRA_INTERVAL = 0.1f;      // 능력으로 이어 쏘는 간격 (초)
        private const float SPLIT_RADIUS = 4f;          // 함께 맞힐 다른 병사를 찾는 거리 (m)

        private readonly Transform head;        // 적을 향해 도는 머리
        private readonly Transform muzzle;      // 투사체가 나가는 곳
        private readonly TurretMotion motion;   // 발사 동작, 동작이 없는 모형이면 null

        private readonly PartBody body;          // 이 포탑을 단 기물의 몸
        public IStatusTarget Striker => body;    // 포탑은 가시·반사를 받지 않는다
        private readonly TurretPieceData piece;
        private readonly Castle castle;            // 우리 성
        private readonly DuelEventQueue duelEventQueue;  // 쏜 것을 알릴 사건 줄
        private readonly CastleController castleController;   // 우리 병사가 노리는 적을 볼 성
        private readonly IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원

        private readonly List<StatModifier> bonuses = new List<StatModifier>();
        private readonly object statSource = new object();   // 기물 스탯·패시브·성 성장분 수정자의 출처
        private float attackRate;                // 지금 초당 공격 횟수
        private bool isFiring;                   // 싸우는 중인지

        private readonly Queue<double> extraShots = new Queue<double>();   // 능력으로 더 쏠 공격의 피해 배율
        private float extraWait;                 // 다음 추가 발사까지 남은 시간 (초)

        // 이번 대결의 기록 (ResetRecord가 비운다)
        private int shots;              // 이번 대결에서 쏜 횟수
        private float lastShotTime = float.NegativeInfinity;   // 마지막으로 쏜 시각 (쉬었는지 볼 때)
        private int sureCrits;          // 남은 확정 치명타
        private int sinceCritical;      // 마지막 치명타 뒤로 쏜 횟수
        private double rushRate = 1d;   // 마지막 공격에 효과가 적은 속도 배율
        private ITargetable lastTarget;   // 직전에 쏜 대상
        private int streak;               // 같은 대상을 이어 쏜 횟수
        private readonly AttackDraft attackDraft = new AttackDraft();   // 이번 공격, 쏠 때마다 다시 적는다

        public PlacedPart Part => body.Part;
        public StatContainer Stats => body.Stats;
        public StatContainer UnitBonusStats => null;   // 포탑은 병사에게 줄 보너스가 없다
        public SkillCaster Caster { get; }
        public Transform CastPoint => muzzle;
        public Vector3 Position => body.Position;
        public LayerMask TargetMask => castle.TargetMask;
        public bool IsDead => false;   // 기물은 부서지지 않는다
        private EAim RoleAim => piece.Role switch { ETurretRole.Siege => EAim.Strongest, ETurretRole.AntiUnit => EAim.Weakest, _ => EAim.None };   // 따로 정하지 않았을 때 역할이 노리는 병사

        #region 준비와 정리

        /// <summary>기물의 몸에서 머리와 포구를 찾고 평타를 준비한다.</summary>
        /// <param name="body">이 포탑을 단 기물의 몸</param>
        /// <param name="piece">포탑 기물 데이터</param>
        /// <param name="owner">노릴 상대를 가진 성</param>
        public Turret(PartBody body, TurretPieceData piece, CastleController owner)
        {
            this.body = body;
            this.piece = piece;
            castle = owner.Castle;
            castleController = owner;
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

        /// <summary>쏠지 정하고 발사 기록을 비운다 (줄 서는 동안 능력으로 더 받은 공격은 돌격할 때 쏘도록 남긴다).</summary>
        /// <param name="isOn">쏠지</param>
        public void SetActive(bool isOn)
        {
            isFiring = isOn;
            ResetRecord();
            if (isOn) return;
            Caster.StopBeams();
            extraShots.Clear();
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
            sinceCritical = 0;
            rushRate = 1d;
            lastTarget = null;
            streak = 0;
        }

        #endregion

        #region 스탯

        /// <summary>기물 스탯·강화·이웃 보너스와 성의 피해·치명타 성장분을 다시 건다.</summary>
        public void RefreshStats()
        {
            CollectBonuses();
            castle.AppendGrowth(bonuses);
            Stats.RemoveModifier(statSource);
            foreach (StatModifier stat in bonuses) Stats.AddModifier(stat, statSource);
        }

        /// <summary>기물 스탯(타워는 성으로 가서 뺀다)·강화·받은 이웃 보너스 가운데 포탑에 쓰이는 것을 모은다.</summary>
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
                if (isFiring) Caster.StopBeams();   // 싸우지 않을 때는 받은 대로 보여 주는 빔일 수 있다
                return;
            }
            ITargetable target = FindTarget();
            if (target == null) return;
            Face(Caster.BeamPoint ?? target.Position);
            ShootExtraIfReady(target);
            ShootBasicIfReady(target);
        }

        /// <summary>능력으로 더 쏠 공격이 있고 간격이 지났으면 한 발 쏜다.</summary>
        /// <param name="target">쏠 대상</param>
        private void ShootExtraIfReady(ITargetable target)
        {
            if (extraShots.Count == 0 || extraWait > 0f) return;
            extraWait = EXTRA_INTERVAL;
            PrepareShot(target);
            Shoot(extraShots.Dequeue(), true);
        }

        /// <summary>평타가 준비됐으면 쏜다.</summary>
        /// <param name="target">쏠 대상</param>
        private void ShootBasicIfReady(ITargetable target)
        {
            if (!Caster.IsBasicAttackReady) return;
            PrepareShot(target);
            Shoot(1d, false);
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, castle.Side, Part, target.Position));
        }

        /// <summary>노릴 적이 있으면 이어 쏜다.</summary>
        /// <param name="count">쏠 횟수</param>
        /// <param name="multiplier">피해 배율</param>
        /// <param name="wait">첫 발을 늦출 시간 (초)</param>
        public void Activate(int count, double multiplier, float wait)
        {
            ITargetable target = IsBlocked() ? null : FindTarget();
            if (target == null) return;
            extraWait = Mathf.Max(extraWait, wait);
            for (int i = 0; i < count; i++)
            {
                extraShots.Enqueue(multiplier);
                duelEventQueue.Enqueue(new DuelEvent(ETrigger.Fired, castle.Side, Part, target.Position));
            }
        }

        /// <summary>쏠 수 있는 상태인지 확인한다.</summary>
        /// <returns>쏠 수 있는지</returns>
        private bool CanShoot()
        {
            return isFiring && !IsBlocked();
        }

        /// <summary>기절하거나 발사를 멈추는 효과를 받았는지 확인한다.</summary>
        /// <returns>막혔는지</returns>
        private bool IsBlocked()
        {
            return Part.PartDuelState.Status.HasFlag(EStatusFlag.StopsAction) || body.EffectAccount.Get(EStatType.HoldsFire) > 0d;
        }

        #endregion

        #region 한 발 쏘기

        /// <summary>다음 공격의 정보를 적고 걸린 효과들이 고치게 한다.</summary>
        /// <param name="target">쏠 대상</param>
        private void PrepareShot(ITargetable target)
        {
            attackDraft.Reset(target, Position, Stats, castleController.Castle.Hp, castleController.Castle.MaxHp, shots + 1);
            attackDraft.Idle = Time.time - lastShotTime;
            attackDraft.Streak = target == lastTarget ? streak + 1 : 0;
            attackDraft.SinceCritical = sinceCritical;
            attackDraft.SpeedRate = body.EffectAccount.Speed;
            Castle hostile = Castle.Find(hostiles);
            if (hostile != null && hostile.MaxHp > 0d) attackDraft.FortLoss = 1d - hostile.Hp / hostile.MaxHp;
            attackDraft.IsAllyTarget = body.EffectAccount.Aim.HasFlag(EAim.WithUnits) && target is Unit && IsAllyTarget(target);
            if (target is Unit flyer && flyer.IsAirborne) attackDraft.Add(EStatType.Damage, AIR_DAMAGE_BONUS);
            body.EffectAccount.ModifyAttack(attackDraft);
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
            bool isCritical = RollCritical();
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
            rushRate = attackDraft.Get(EStatType.ActionSpeed, 1d);
        }

        /// <summary>남이 계산한 발사를 피해 없이 보여 준다.</summary>
        /// <param name="target">쏠 대상</param>
        public void ShowShot(ITargetable target)
        {
            Face(target.Position);
            Caster.FireExtra(target, 0d);
            PlayMotion();
        }

        /// <summary>쏜 병사 가까이 있는 다른 병사에게도 같은 피해로 한 발 쏜다.</summary>
        /// <param name="target">쏜 대상</param>
        /// <param name="multiplier">피해 배율</param>
        /// <param name="critChance">크리티컬 확률</param>
        private void FireSplit(ITargetable target, double multiplier, double critChance)
        {
            Unit other = target is Unit hit ? castleController.Army.HostileField.FindOther(hit, SPLIT_RADIUS) : null;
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

        /// <summary>때릴 수 있는 층의 병사만 맞힌다.</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>피해를 주는지</returns>
        public bool CanHit(IDamageable hit)
        {
            return hit is Unit unit && piece.AttackLayer.CanReach(unit);
        }


        /// <summary>사거리 안에서 표식·노리기로 정한 병사, 우리 병사가 때리는 병사, 역할이 노리는 병사, 떠 있는 병사, 가장 가까운 병사 순서로 고른다.</summary>
        /// <returns>쏠 병사, 없으면 null</returns>
        private ITargetable FindTarget()
        {
            RivalField rivals = castleController.Army.HostileField;
            float range = (float)Stats.GetValue(EStatType.AttackRange);
            EAim aim = body.EffectAccount.Aim;
            EAttackLayer layer = piece.AttackLayer;
            Unit aimed = rivals.FindAimed(aim, Position, range, layer);
            if (aimed != null) return aimed;
            Unit shared = aim.HasFlag(EAim.WithUnits) ? FindAllyTarget(range) : null;
            if (shared != null) return shared;
            Unit favored = rivals.FindAimed(RoleAim, Position, range, layer);
            if (favored != null) return favored;
            Unit flyer = rivals.FindNearest(Position, range, true, false, layer);
            return flyer != null ? flyer : rivals.FindNearest(Position, range, false, false, layer);
        }


        /// <summary>우리 병사가 노리는 적 병사 중 가장 가까운 것을 찾는다.</summary>
        /// <param name="range">사거리 (m)</param>
        /// <returns>적 병사, 없으면 null</returns>
        private Unit FindAllyTarget(float range)
        {
            Unit nearest = null;
            float nearestSqr = range * range;
            foreach (Unit ally in castleController.Army.Alive)
            {
                if (ally == null || !(ally.Target is Unit foe) || !UnitArmy.IsFighting(foe) || !piece.AttackLayer.CanReach(foe)) continue;
                float sqr = (foe.Position - Position).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = foe;
            }
            return nearest;
        }

        /// <summary>우리 병사가 그 적을 노리는지 본다.</summary>
        /// <param name="target">대상</param>
        /// <returns>노리는 병사가 있는지</returns>
        private bool IsAllyTarget(ITargetable target)
        {
            foreach (Unit ally in castleController.Army.Alive) if (ally != null && ally.Target == target) return true;
            return false;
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

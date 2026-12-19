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
        private readonly Transform head;     // 적을 향해 도는 머리
        private readonly Transform muzzle;   // 투사체가 나가는 곳
        private readonly TurretMotion motion;   // 발사 동작, 동작이 없는 모형이면 null
        private float attackRate;      // 지금 초당 공격 횟수

        private readonly IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private readonly WagonLayout layout;   // 기물 스탯과 이웃 보너스를 읽을 조립 모델
        private readonly List<EquipmentStat> bonuses = new List<EquipmentStat>();
        private readonly object statSource = new object();   // 기물 스탯·규칙·마차 성장분 수정자의 출처
        private bool firing;

        private readonly Wagon wagon;        // 행동력을 같이 쓰는 우리 마차
        private readonly RunnerPart body;    // 이 포탑을 단 기물의 몸
        public RunnerPart Body => body;
        private readonly TurretPieceData piece;
        private readonly double baseCost;    // 배율을 곱하기 전 한 발의 행동력
        private const float HUNGRY_ENERGY = 3f;   // 행동력이 이보다 적으면 배고픈 포탑이 빨라진다
        private const double AIR_DAMAGE_BONUS = 0.5d;   // 떠 있는 공중군에게 주는 피해 증가

        private const float EXTRA_INTERVAL = 0.1f;   // 능력으로 이어 쏘는 간격 (초)
        private readonly Queue<double> extraShots = new Queue<double>();   // 능력으로 더 쏠 공격의 피해 배율
        private float extraWait;

        private int shots;              // 이번 대결에서 쏜 횟수
        private float lastShotTime = float.NegativeInfinity;   // 마지막으로 쏜 시각 (쉬었는지 볼 때)
        private int sureCrits;          // 남은 확정 치명타
        private bool? nextCritical;     // 다음 공격이 치명타인지, 아직 굴리지 않았으면 null
        private double critBuildup;     // 쏠수록 쌓인 크리티컬 확률
        private double heat;            // 쏠수록 쌓인 공격 속도
        private float waited;           // 행동력을 기다린 시간 (초)
        private ITargetable lastTarget;   // 직전에 쏜 대상
        private int streak;               // 같은 대상을 이어 쏜 횟수

        public event Action<ETrigger, PlacedPart, Vector3> OnActed;   // 쏨 (자리는 노린 곳)

        public PlacedPart Part => body.Part;
        public StatContainer Stats => body.Stats;
        public SkillCaster Caster { get; }
        public Transform CastPoint => muzzle;
        public Vector3 Position => body.Position;
        public LayerMask TargetMask => wagon.TargetMask;
        public bool IsDead => false;   // 부서져도 이미 시작한 연발은 마저 쏜다
        private PartTraits Traits => Part.Traits;
        private ETurretRole Role => piece.Role;   // 노리는 상대

        /// <summary>기물의 몸에서 머리와 포구를 찾고 평타를 준비한다.</summary>
        /// <param name="body">이 포탑을 단 기물의 몸</param>
        /// <param name="piece">포탑 기물 데이터</param>
        /// <param name="owner">노릴 상대와 행동력을 가진 마차</param>
        public Turret(RunnerPart body, TurretPieceData piece, RunnerWagon owner)
        {
            this.body = body;
            this.piece = piece;
            wagon = owner.WagonEntity;
            hostiles = owner.Hostiles;
            layout = owner.Layout;
            head = body.Model.Find(MODEL_HEAD);
            muzzle = head.Find(MODEL_MUZZLE);
            motion = body.Model.GetComponentInChildren<TurretMotion>();
            baseCost = piece.EnergyCost;
            Caster = new SkillCaster(this);
            Caster.SetBasicAttack(piece.Attack);
            Caster.BuildIfDirty();
        }

        /// <summary>날아가던 투사체와 시전기를 정리한다.</summary>
        public void Dispose()
        {
            Caster.Dispose();
        }

        /// <summary>대인 포탑이면 병사만 맞힌다.</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>피해를 주는지</returns>
        public bool CanHit(IDamageable hit)
        {
            return Role != ETurretRole.AntiUnit || hit is RunnerEscort;
        }

        /// <summary>기물 스탯·강화·이웃 보너스와 마차의 피해·치명타 성장분을 다시 건다.</summary>
        public void RefreshStats()
        {
            CollectBonuses();
            Stats.RemoveModifier(statSource);
            foreach (EquipmentStat stat in bonuses) Stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, statSource));
            foreach (EStatType type in Wagon.GrowthStats)
            {
                double growth = wagon.GetGrowth(type);
                if (growth != 0d) Stats.AddModifier(type, new StatModifier(growth, EStatModType.Flat, statSource));
            }
        }

        /// <summary>기물 스탯(타워는 마차로 가서 뺀다)·강화·받은 이웃 보너스를 모은다.</summary>
        private void CollectBonuses()
        {
            if (Part.Data.IsTower) bonuses.Clear();
            else layout.GetPieceStats(Part, bonuses);
            layout.AppendBoostStats(Part, bonuses);
            layout.GetReceivedBonuses(Part, bonuses);
            bonuses.RemoveAll(stat => WagonLayout.IsPartStat(stat.Type));
        }

        /// <summary>실제로 쏘는 스탯을 돌려준다.</summary>
        /// <returns>포탑 스탯</returns>
        public StatContainer GetCombatStats()
        {
            return Stats;
        }

        /// <summary>쏘던 공격과 날아가던 투사체를 치운다.</summary>
        public void Cancel()
        {
            Caster.Stop();
        }

        /// <summary>쉬지 않고 쏠 때 1초에 쓰는 행동력을 구한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            return baseCost * Stats.GetValue(EStatType.EnergyCost) * wagon.Stats.GetValue(EStatType.EnergyCost) * Stats.GetValue(EStatType.AttackSpeed);
        }

        /// <summary>쏠지 정하고 이번 대결에 쌓인 것을 비운다.</summary>
        /// <param name="on">쏠지</param>
        public void SetActive(bool on)
        {
            firing = on;
            if (!on) Caster.StopBeams();
            extraShots.Clear();
            shots = 0;
            lastShotTime = float.NegativeInfinity;
            sureCrits = 0;
            nextCritical = null;
            critBuildup = 0d;
            heat = 0d;
            waited = 0f;
            lastTarget = null;
            streak = 0;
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
                OnActed?.Invoke(ETrigger.Fired, Part, target.Position);
            }
        }

        /// <summary>다음 공격 몇 번을 치명타로 만든다.</summary>
        /// <param name="count">횟수</param>
        public void AddSureCrits(int count)
        {
            sureCrits += count;
        }

        /// <summary>쏘는 중이면 노린 적을 보고 평타와 능력으로 더 쏠 공격을 쏜다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            double hungry = wagon.Energy.Current < HUNGRY_ENERGY ? Traits.Sum(ETrait.Hungry) : 0d;
            float speedRate = (float)(Stats.GetValue(EStatType.ActionSpeed) * (1d + heat + hungry));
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
            if (extraShots.Count > 0 && extraWait <= 0f)
            {
                extraWait = EXTRA_INTERVAL;
                Shoot(target, extraShots.Dequeue(), true);
            }
            if (!Caster.IsBasicAttackReady) return;
            if (!TryPay(target))
            {
                waited += deltaTime;
                heat = 0d;
                return;
            }
            Shoot(target, 1d, false);
            OnActed?.Invoke(ETrigger.Fired, Part, target.Position);
        }

        /// <summary>쏠 수 있는 상태인지 확인한다.</summary>
        /// <returns>쏠 수 있는지</returns>
        private bool CanShoot()
        {
            return firing && !Part.Status.HasFlag(EStatusFlag.StopsAction) && !Traits.Has(ETrait.Silenced);
        }

        /// <summary>한 발의 행동력을 낸다 (모자라면 규칙에 따라 자기 체력을 낸다).</summary>
        /// <param name="target">쏠 대상</param>
        /// <returns>냈는지</returns>
        private bool TryPay(ITargetable target)
        {
            nextCritical ??= RollCritical(target);
            double cost = nextCritical.Value && Traits.Has(ETrait.CritFree) ? 0d : baseCost * Stats.GetValue(EStatType.EnergyCost) * wagon.Stats.GetValue(EStatType.EnergyCost);
            if (target is RunnerEscort flyer && flyer.IsAirborne) cost *= System.Math.Max(0d, 1d - Traits.Sum(ETrait.AirCostCut));
            if (wagon.Energy.TrySpend(cost)) return true;
            if (!Traits.Has(ETrait.BloodPay)) return false;
            body.Lose(body.MaxHp * Traits.Sum(ETrait.BloodPay));
            return true;
        }

        /// <summary>한 번 공격한다: 불발·빗나감을 굴리고 피해 배율과 치명타를 정해 발 수만큼 쏜다.</summary>
        /// <param name="target">쏠 대상</param>
        /// <param name="multiplier">피해 배율</param>
        /// <param name="extra">능력으로 더 쏘는 공격인지</param>
        private void Shoot(ITargetable target, double multiplier, bool extra)
        {
            if (Part.Status.HasFlag(EStatusFlag.Misses) || Random.value < Traits.Sum(ETrait.Misfire))
            {
                if (!extra) Caster.SkipBasicAttack();
                return;
            }
            bool critical = extra ? RollCritical(target) : nextCritical ?? RollCritical(target);
            if (!extra) nextCritical = null;
            shots++;
            multiplier *= GetMultiplier(target, critical);
            double critChance = critical ? 1d : 0d;
            if (extra) Caster.FireExtra(target, multiplier, critChance);
            else Caster.TryBasicAttack(target.Position, target, multiplier, critChance);
            for (int i = GetPellets(target); i > 1; i--) Caster.FireExtra(target, multiplier, critChance);
            if (Traits.Has(ETrait.Pierce) && target is RunnerPart pierced) foreach (RunnerPart other in FindHostileWagon().GetLine(pierced)) Caster.FireExtra(other, multiplier, critChance);
            PlayMotion();
            if (critical && sureCrits > 0) sureCrits--;
            critBuildup = critical ? 0d : critBuildup + Traits.Sum(ETrait.CritBuildup);
            heat = Math.Min(Traits.Limit(ETrait.Overheat), heat + Traits.Sum(ETrait.Overheat));
            waited = 0f;
        }

        /// <summary>모형에 발사 동작이 있으면 연발 수와 지금 공격 속도에 맞춰 움직인다.</summary>
        private void PlayMotion()
        {
            if (motion == null) return;
            SkillVfxData vfx = piece.Attack.Vfx;
            if (vfx != null) motion.Play(vfx.ShotsPerCast, vfx.ShotInterval, attackRate);
        }

        /// <summary>이번 공격이 치명타인지 정한다.</summary>
        /// <param name="target">쏠 대상</param>
        /// <returns>치명타인지</returns>
        private bool RollCritical(ITargetable target)
        {
            int nth = (int)Traits.Sum(ETrait.NthCrit);
            if (sureCrits > 0 || (nth > 0 && (shots + 1) % nth == 0)) return true;
            double chance = Stats.GetValue(EStatType.CritChance) + critBuildup;
            if (target is IStatusTarget holder) chance += Traits.SumVersus(ETrait.CritVsStatus, holder.Status) + holder.Stats.GetValue(EStatType.CritTaken);
            return Random.value < chance;
        }

        /// <summary>대상의 상태와 쏜 횟수로 피해 배율을 구한다.</summary>
        /// <param name="target">쏠 대상</param>
        /// <param name="critical">치명타인지</param>
        /// <returns>피해 배율</returns>
        private double GetMultiplier(ITargetable target, bool critical)
        {
            streak = target == lastTarget ? streak + 1 : 0;
            lastTarget = target;
            double bonus = 1d;
            if (target is IStatusTarget holder)
            {
                int statuses = holder.Status.Count();
                bonus += Traits.SumVersus(ETrait.DamageVsStatus, holder.Status);
                if (statuses > 0) bonus += Traits.Sum(ETrait.DamageVsAnyStatus);
                if (Traits.Has(ETrait.DamageVsMultiStatus) && statuses >= Traits.Limit(ETrait.DamageVsMultiStatus)) bonus += Traits.Sum(ETrait.DamageVsMultiStatus);
            }
            if (target is RunnerPart armor && armor.Part.Data.Kind == EWagonPartKind.Armor) bonus += Traits.Sum(ETrait.DamageVsArmor);
            if (target is RunnerPart part && part.Shield > 0d) bonus += Traits.Sum(ETrait.DamageVsShield);
            if (target is RunnerEscort flyer && flyer.IsAirborne) bonus += AIR_DAMAGE_BONUS;
            bonus += Math.Min(Traits.Limit(ETrait.Streak), streak * Traits.Sum(ETrait.Streak));
            bonus += Math.Min(Traits.Limit(ETrait.Patience), Math.Floor(waited) * Traits.Sum(ETrait.Patience));
            int nth = (int)Traits.Sum(ETrait.NthPower);
            if (nth > 0 && shots % nth == 0) bonus *= Traits.Limit(ETrait.NthPower);
            if (Random.value < Traits.Sum(ETrait.Jackpot)) bonus *= Traits.Limit(ETrait.Jackpot);
            if (shots <= Traits.Limit(ETrait.FirstShots)) bonus += Traits.Sum(ETrait.FirstShots);
            if (Time.time - lastShotTime >= Traits.Limit(ETrait.Rested)) bonus += Traits.Sum(ETrait.Rested);
            lastShotTime = Time.time;
            if (Traits.Has(ETrait.CoinFlip)) bonus *= Random.value < 0.5f ? 2d : 0.5d;
            if (critical && target is IStatusTarget afflicted && afflicted.Status.Count() > 0) bonus *= CritDamageRate();
            return bonus * Stats.GetValue(EStatType.DamageDealt);
        }

        /// <summary>상태이상에 걸린 적에게 더할 크리티컬 데미지를 치명타 배율에 대한 비율로 구한다.</summary>
        /// <returns>피해에 곱할 비율</returns>
        private double CritDamageRate()
        {
            double critDamage = Stats.GetValue(EStatType.CritDamage);
            return critDamage > 0d ? (critDamage + Traits.Sum(ETrait.CritDamageVsStatus)) / critDamage : 1d;
        }

        /// <summary>한 번에 쏠 발 수를 구한다.</summary>
        /// <param name="target">쏠 대상</param>
        /// <returns>발 수</returns>
        private int GetPellets(ITargetable target)
        {
            int count = Traits.Has(ETrait.DoubleShot) ? 2 : 1;
            if (!Traits.Has(ETrait.Scatter)) return count;
            float closeness = 1f - Mathf.Clamp01((target.Position - Position).magnitude / (float)Stats.GetValue(EStatType.AttackRange));
            return Mathf.RoundToInt(Mathf.Lerp((float)Traits.Sum(ETrait.Scatter), Traits.Limit(ETrait.Scatter), closeness));
        }

        /// <summary>표식이 걸린 기물, 가장 약한 기물(규칙이 있으면), 사거리 안 가장 가까운 공중군, 가장 가까운 상대 순서로 고른다 (공성은 병사를, 대인은 기물을 건너뛴다).</summary>
        /// <returns>쏠 대상, 없으면 null</returns>
        private ITargetable FindTarget()
        {
            Wagon hostile = FindHostileWagon();
            if (Role == ETurretRole.AntiUnit) hostile = null;   // 대인은 기물을 노리지 않는다
            RunnerPart marked = hostile?.FindTargeted();
            if (marked != null) return marked;
            if (hostile != null && Traits.Has(ETrait.BackRow))
            {
                ITargetable back = hostile.GetBackTarget();
                if (back != null) return back;
            }
            if (hostile != null && Traits.Has(ETrait.HuntWeakest))
            {
                RunnerPart weakest = hostile.GetWeakest();
                if (weakest != null) return weakest;
            }
            float range = (float)Stats.GetValue(EStatType.AttackRange);
            Entity flyer = FindNearest(Position, range, true);
            if (flyer != null) return flyer;
            Entity nearest = FindNearest(Position, range, false);
            return nearest is Wagon found ? found.GetTarget(Position) : nearest;
        }

        /// <summary>남은 적 마차를 찾는다.</summary>
        /// <returns>적 마차, 없으면 null</returns>
        private Wagon FindHostileWagon()
        {
            foreach (Entity enemy in hostiles) if (enemy is Wagon found && found.IsTargetable) return found;
            return null;
        }

        /// <summary>머리를 그 점 쪽으로 돌린다.</summary>
        /// <param name="point">바라볼 곳</param>
        private void Face(Vector3 point)
        {
            Vector3 look = point - head.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);
        }

        /// <summary>중심에서 반경 안의 가장 가까운 살아 있는 상대 전투원을 찾는다.</summary>
        /// <param name="center">중심</param>
        /// <param name="radius">반경 (m)</param>
        /// <param name="airOnly">떠 있는 공중군만 볼지</param>
        /// <returns>상대, 없으면 null</returns>
        private Entity FindNearest(Vector3 center, float radius, bool airOnly)
        {
            float nearestSqr = radius * radius;
            Entity nearest = null;
            foreach (Entity enemy in hostiles)
            {
                if (enemy == null || !enemy.IsTargetable) continue;
                if (Role == ETurretRole.Siege && enemy is RunnerEscort || Role == ETurretRole.AntiUnit && enemy is Wagon) continue;
                if (airOnly && !(enemy is RunnerEscort flyer && flyer.IsAirborne)) continue;
                float gap = Mathf.Max(0f, (enemy.Position - center).magnitude - enemy.BodyRadius);
                float sqr = gap * gap;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }
    }
}

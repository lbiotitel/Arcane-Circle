using System;
using System.Collections.Generic;
using Combat;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차에 놓인 기물 하나의 몸, 자기 체력·보호막을 들고 효과를 직접 받으며 맞은 피해는 마차에 넘겨 나누게 한다 (0이 되면 대결이 끝날 때까지 부서진다)
    public class RunnerPart : MonoBehaviour, IDamageable, IStatusTarget
    {
        private const float BODY_HEIGHT = 1f;      // 판정 상자 높이 (m)
        private const float AIM_HEIGHT = 0.45f;    // 바닥에서 노릴 지점까지 높이 (m)
        private const float BODY_INSET = 0.86f;    // 차지 칸에서 판정 상자가 채우는 비율 (옆 기물과 겹치지 않게)

        private Wagon wagon;
        public double HpScale => wagon != null ? wagon.HpScale : 1d;   // 시트 체력을 대결 체력으로 바꾸는 배율
        private readonly List<BoxCollider> bodies = new List<BoxCollider>();   // 네모난 기물은 하나, 빈 칸이 있는 모양은 칸마다 하나
        private Transform center;

        public PlacedPart Part { get; private set; }
        public IPartAction Action { get; private set; }   // 포탑의 공격이나 막사의 소환, 행동이 없는 기물이면 null
        public Transform Model { get; private set; }
        private readonly List<Renderer> liftedRenderers = new List<Renderer>();   // 집어 들어 숨긴 렌더러
        public StatusHolder Status => Part.Status;

        public StatContainer Stats { get; private set; }   // 기물 하나의 스탯, 포탑도 이것을 함께 쓴다
        private StatusStatApplier statusStats;

        public double Hp { get; private set; }
        public double MaxHp { get; private set; }
        public float HpRatio => MaxHp > 0d ? (float)(Hp / MaxHp) : 0f;
        public double Shield { get; private set; }             // 체력보다 먼저 깎이는 보호막
        private int freeHits;                                  // 피해 없이 맞은 횟수
        public bool IsInvincible => Status.HasFlag(EStatusFlag.Invincible);

        public event Action<RunnerPart, double> OnHpChanged;     // 회복으로 체력이 바뀜 (회복한 양)
        public event Action<RunnerPart> OnShieldChanged;         // 보호막 양이 바뀜
        public event Action<RunnerPart, double> OnShielded;      // 보호막을 얻음 (얻은 양)

        public float HalfWidth { get; private set; }   // 좌우 절반 폭 (m)
        public float HalfDepth { get; private set; }   // 앞뒤 절반 폭 (m)
        public Transform TargetPoint => center;
        public Vector3 Position => transform.position;
        public bool IsTargetable => Hp > 0d && bodies.Count > 0 && bodies[0].enabled && wagon.IsTargetable;

        /// <summary>기물과 마차, 모형을 받아 스탯과 행동, 차지 칸 크기의 판정 상자, 노릴 지점을 만든다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="owner">기물을 실은 마차</param>
        /// <param name="model">기물 모형</param>
        public void Init(PlacedPart part, RunnerWagon owner, Transform model)
        {
            Part = part;
            wagon = owner.WagonEntity;
            Model = model;
            gameObject.layer = owner.gameObject.layer;
            Stats = DefaultStats.CreateContainer(part.Data.BodyStats);
            statusStats = new StatusStatApplier(Status, Stats);
            Action = part.Data.CreateAction(this, owner);
            Vector2 size = (Vector2)part.Size * WagonGrid.CELL_SIZE;
            HalfWidth = size.x * 0.5f;
            HalfDepth = size.y * 0.5f;
            if (part.Cells.Count == part.Size.x * part.Size.y) AddBody(Vector2.zero, size);
            else foreach (Vector2Int cell in part.Cells) AddBody(cell - (Vector2)(part.Size - Vector2Int.one) * 0.5f, Vector2.one * WagonGrid.CELL_SIZE);
            center = new GameObject("AimPoint").transform;
            center.SetParent(transform, false);
            center.localPosition = Vector3.up * AIM_HEIGHT;
        }

        /// <summary>상점에서 집어 들면 자리의 모형을 숨기고, 놓으면 숨긴 것만 되돌린다.</summary>
        /// <param name="on">집어 들었는지</param>
        public void SetLifted(bool on)
        {
            foreach (Renderer hidden in liftedRenderers) if (hidden != null) hidden.enabled = true;
            liftedRenderers.Clear();
            if (!on) return;
            foreach (Renderer shown in GetComponentsInChildren<Renderer>())
            {
                if (!shown.enabled) continue;
                shown.enabled = false;
                liftedRenderers.Add(shown);
            }
        }

        /// <summary>판정 상자 하나를 단다.</summary>
        /// <param name="cellOffset">기물 가운데에서 떨어진 칸 수 (y는 뒤쪽)</param>
        /// <param name="size">상자 크기 (m)</param>
        private void AddBody(Vector2 cellOffset, Vector2 size)
        {
            BoxCollider body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(cellOffset.x * WagonGrid.CELL_SIZE, BODY_HEIGHT * 0.5f, -cellOffset.y * WagonGrid.CELL_SIZE);
            body.size = new Vector3(size.x * BODY_INSET, BODY_HEIGHT, size.y * BODY_INSET);
            bodies.Add(body);
        }

        /// <summary>공격이 날아온 쪽에서 가장 가까운 겉면 위치를 구한다.</summary>
        /// <param name="from">공격한 쪽 위치</param>
        /// <returns>맞은 위치</returns>
        public Vector3 GetHitPoint(Vector3 from)
        {
            Vector3 local = transform.InverseTransformPoint(from);
            local.y = AIM_HEIGHT;
            Vector3 best = center.localPosition;
            float nearest = float.MaxValue;
            foreach (BoxCollider body in bodies)
            {
                Vector3 point = new Bounds(body.center, body.size).ClosestPoint(local);
                float distance = (point - local).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = point;
            }
            return transform.TransformPoint(best);
        }

        /// <summary>상태이상의 시간을 재고 화상·독 피해를 받은 뒤 행동을 돌린다.</summary>
        private void Update()
        {
            (double burn, double poison) = Status.Tick(Time.deltaTime);
            TakeDot(burn, EStatus.Burn, EDamageKind.Burn);
            TakeDot(poison * Stats.GetValue(EStatType.PoisonTaken), EStatus.Poison, EDamageKind.Poison);
            Action?.Tick(Time.deltaTime);
        }

        /// <summary>행동을 정리하고, 조립 모델에 남는 상태이상 모음의 구독을 풀고 스탯을 정리한다.</summary>
        private void OnDestroy()
        {
            Action?.Dispose();
            statusStats?.Dispose();
            Stats?.Dispose();
        }

        /// <summary>남아 있으면 화상·독 피해를 받는다.</summary>
        /// <param name="amount">피해</param>
        /// <param name="status">피해를 준 상태이상</param>
        /// <param name="kind">피해 종류</param>
        private void TakeDot(double amount, EStatus status, EDamageKind kind)
        {
            if (amount > 0d && IsTargetable) TakeDamage(new DamageContext(amount, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, Status.SourceOf(status), true, kind));
        }

        /// <summary>최대 체력을 정하고 가득 채워 고친다 (보호막·무적은 사라진다).</summary>
        /// <param name="maxHp">최대 체력</param>
        public void Repair(double maxHp)
        {
            MaxHp = maxHp;
            Hp = maxHp;
            Part.IsBroken = maxHp <= 0d;
            Status.Remove(EStatus.Invincible);
            freeHits = 0;
            SetShield(0d);
        }

        /// <summary>싸우는 중 최대 체력이 바뀌면 늘어난 만큼 체력도 늘리고, 줄면 넘치지 않게 자른다.</summary>
        /// <param name="maxHp">최대 체력</param>
        public void SetMaxHp(double maxHp)
        {
            double gained = maxHp - MaxHp;
            MaxHp = maxHp;
            if (Hp > 0d) Hp = gained > 0d ? Hp + gained : Math.Min(Hp, maxHp);
        }

        /// <summary>부서진 기물을 최대 체력 비율만큼 채워 되살린다.</summary>
        /// <param name="ratio">되살아날 체력 비율</param>
        public void Revive(double ratio)
        {
            Hp = MaxHp * ratio;
            Part.IsBroken = false;
        }

        /// <summary>상대가 맞힐 수 있는지 정한다 (성은 다른 기물이 다 부서져야 맞는다).</summary>
        /// <param name="on">맞힐 수 있는지</param>
        public void SetExposed(bool on)
        {
            foreach (BoxCollider body in bodies) body.enabled = on;
        }

        /// <summary>맞은 피해를 마차에 넘긴다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            wagon.Strike(this, context);
        }

        /// <summary>보호막을 거치지 않고 체력을 잃는다 (대가로 내는 체력).</summary>
        /// <param name="amount">잃을 양</param>
        public void Lose(double amount)
        {
            wagon.Drain(this, amount);
        }

        /// <summary>무적이거나 피해 없이 맞을 횟수가 남았으면 막는다.</summary>
        /// <param name="direct">공격에 직접 맞은 것인지</param>
        /// <returns>막았는지</returns>
        public bool TryBlock(bool direct)
        {
            if (IsInvincible) return true;
            if (!direct || freeHits >= (int)Part.Traits.Sum(ETrait.FirstHits)) return false;
            freeHits++;
            return true;
        }

        /// <summary>보호막, 체력 순서로 깎고 0이 되면 부서진 것으로 표시한다.</summary>
        /// <param name="amount">받을 피해</param>
        /// <param name="piercing">보호막과 무적을 무시할지</param>
        /// <returns>부서지고 남은 피해</returns>
        public double Absorb(double amount, bool piercing = false)
        {
            if (!piercing)
            {
                if (IsInvincible) return 0d;
                double blocked = Math.Min(Shield, amount);
                if (blocked > 0d) SetShield(Shield - blocked);
                amount -= blocked;
            }
            double taken = Math.Min(Hp, amount);
            Hp -= taken;
            if (Hp <= 0d)
            {
                Part.IsBroken = true;
                Status.Clear();
                SetShield(0d);
            }
            return amount - taken;
        }

        /// <summary>효과로 체력을 회복한다 (넘친 회복은 규칙이 있으면 보호막이 된다).</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount)
        {
            double before = Hp;
            double left = Restore(amount);
            OnHpChanged?.Invoke(this, Hp - before);
            if (left > 0d && Hp > 0d && Part.Traits.Has(ETrait.OverhealShield)) AddShield(left);
        }

        /// <summary>부서지지 않았으면 알리지 않고 체력을 채운다.</summary>
        /// <param name="amount">채울 양</param>
        /// <returns>쓰고 남은 양</returns>
        public double Restore(double amount)
        {
            if (Hp <= 0d) return amount;
            amount *= Stats.GetValue(EStatType.HealTaken);
            if (Status.Has(EStatus.Corrode) && Part.Layout != null && Part.Layout.Rival != null) amount *= Math.Max(0d, 1d - Part.Layout.Rival.SumTrait(ETrait.Wither));
            double healed = Math.Min(MaxHp - Hp, amount);
            Hp += healed;
            return amount - healed;
        }

        /// <summary>보호막을 정한 양까지 빼앗긴다.</summary>
        /// <param name="amount">빼앗을 최대 양</param>
        /// <returns>실제로 빼앗긴 양</returns>
        public double TakeShield(double amount)
        {
            double taken = Math.Min(Shield, Math.Max(0d, amount));
            if (taken > 0d) SetShield(Shield - taken);
            return taken;
        }

        /// <summary>남아 있으면 보호막을 얻는다.</summary>
        /// <param name="amount">얻을 양</param>
        public void AddShield(double amount)
        {
            if (Hp <= 0d || amount <= 0d) return;
            SetShield(Shield + amount);
            OnShielded?.Invoke(this, amount);
        }

        /// <summary>남아 있으면 정해진 시간 동안 피해를 받지 않는다.</summary>
        /// <param name="seconds">시간 (초)</param>
        public void MakeInvincible(float seconds)
        {
            if (Hp > 0d) Status.TryAdd(EStatus.Invincible, 0d, Part, seconds);
        }

        /// <summary>남은 보호막 중 다음 대결로 가져갈 만큼 적어 둔다.</summary>
        public void KeepShield()
        {
            Part.KeptShield = Shield * Math.Min(1d, Part.Traits.Sum(ETrait.ShieldKeep));
        }

        /// <summary>행동이 있는 기물이면 바로 행동하게 한다.</summary>
        /// <param name="count">횟수</param>
        /// <param name="multiplier">포탑 피해 배율</param>
        /// <param name="wait">늦출 시간 (초)</param>
        public void Activate(int count, double multiplier, float wait = 0f)
        {
            Action?.Activate(count, multiplier, wait);
        }

        /// <summary>보호막 양을 바꾸고, 있고 없음에 맞춰 보호막 상태를 걸거나 푼다.</summary>
        /// <param name="amount">보호막 양</param>
        private void SetShield(double amount)
        {
            if (amount <= 0d) Status.Remove(EStatus.Shield);
            else if (!Status.Has(EStatus.Shield)) Status.TryAdd(EStatus.Shield, 0d, Part);
            if (Shield == amount) return;
            Shield = amount;
            OnShieldChanged?.Invoke(this);
        }
    }
}

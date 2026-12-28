using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차에 놓인 기물 하나의 몸, 자기 체력·보호막을 들고 효과를 직접 받으며 맞은 것은 알려서 마차가 나누게 한다 (0이 되면 대결이 끝날 때까지 부서진다)
    public class PartBody : MonoBehaviour, IDamageable, IStatusTarget
    {
        private const float BODY_HEIGHT = 1f;      // 판정 상자 높이 (m)
        private const float AIM_HEIGHT = 0.45f;    // 바닥에서 노릴 지점까지 높이 (m)
        private const float BODY_INSET = 0.86f;    // 차지 칸에서 판정 상자가 채우는 비율 (옆 기물과 겹치지 않게)

        public PlacedPart Part { get; private set; }
        public IPartAction PartAction { get; private set; }   // 포탑의 공격이나 막사의 소환, 행동이 없는 기물이면 null
        public Transform Model { get; private set; }
        private readonly List<Renderer> liftedRenderers = new List<Renderer>();   // 집어 들어 숨긴 렌더러

        public StatContainer Stats { get; private set; }   // 기물 하나의 스탯, 포탑도 이것을 함께 쓴다
        private StatusStatApplier statusStats;
        public StatusHolder Status => Part.PartDuelState.Status;
        public EffectBank EffectBank { get; private set; }              // 두 마차의 효과를 보관하는 은행
        public EffectAccount EffectAccount => EffectBank.Of(Part);      // 이 기물의 효과 통장
        public StatBoosts Boosts => EffectAccount.StatBoosts;
        public double Speed => EffectAccount.Speed * Stats.GetValue(EStatType.ActionSpeed);   // 하는 일의 지금 속도 배율 (받은 속도 × 둔화·기절)

        public double Hp { get; private set; }
        public double MaxHp { get; private set; }
        public double HpScale { get; private set; } = 1d;   // 시트 체력을 대결 체력으로 바꾸는 배율
        public float HpRatio => MaxHp > 0d ? (float)(Hp / MaxHp) : 0f;
        public double Shield { get; private set; }             // 체력보다 먼저 깎이는 보호막
        public bool IsInvincible => Status.HasFlag(EStatusFlag.Invincible);
        private readonly HealDraft healDraft = new HealDraft();   // 이번 회복, 회복할 때마다 다시 적는다

        private readonly List<BoxCollider> hitBoxes = new List<BoxCollider>();   // 네모난 기물은 하나, 빈 칸이 있는 모양은 칸마다 하나
        private Transform aimPoint;                    // 상대가 노릴 지점
        public float HalfWidth { get; private set; }   // 좌우 절반 폭 (m)
        public float HalfDepth { get; private set; }   // 앞뒤 절반 폭 (m)
        public Transform TargetPoint => aimPoint;
        public Vector3 Position => transform.position;
        public bool IsTargetable => Hp > 0d && hitBoxes.Count > 0 && hitBoxes[0].enabled && gameObject.activeInHierarchy;

        private DuelEventQueue duelEventQueue;   // 회복과 보호막을 알릴 사건 줄
        private EDuelSide side;          // 실린 마차의 진영
        public event Action<PartBody, DamageContext> OnHit;   // 공격에 맞음, 마차가 받아 피해를 나눈다
        public event Action<PartBody, double> OnDrained;      // 대가로 체력을 잃어야 함, 마차가 받아 깎는다
        public event Action<PartBody> OnHpChanged;            // 회복으로 체력이 바뀜
        public event Action<PartBody> OnShieldChanged;        // 보호막 양이 바뀜

        #region 준비와 정리

        /// <summary>기물과 모형을 받아 스탯과 차지 칸 크기의 판정 상자, 노릴 지점을 만든다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="model">기물 모형</param>
        /// <param name="effectBank">효과 은행</param>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        /// <param name="duelSide">실린 마차의 진영</param>
        public void Init(PlacedPart part, Transform model, EffectBank effectBank, DuelEventQueue duelEventQueue, EDuelSide duelSide)
        {
            Part = part;
            Model = model;
            EffectBank = effectBank;
            this.duelEventQueue = duelEventQueue;
            side = duelSide;
            Stats = DefaultStats.CreateContainer(part.Data.BodyStats);
            statusStats = new StatusStatApplier(Status, Stats);
            Vector2 size = (Vector2)part.Size * WagonGrid.CELL_SIZE;
            HalfWidth = size.x * 0.5f;
            HalfDepth = size.y * 0.5f;
            if (part.Cells.Count == part.Size.x * part.Size.y) AddHitBox(Vector2.zero, size);
            else foreach (Vector2Int cell in part.Cells) AddHitBox(cell - (Vector2)(part.Size - Vector2Int.one) * 0.5f, Vector2.one * WagonGrid.CELL_SIZE);
            aimPoint = new GameObject("AimPoint").transform;
            aimPoint.SetParent(transform, false);
            aimPoint.localPosition = Vector3.up * AIM_HEIGHT;
        }

        /// <summary>포탑의 공격이나 막사의 소환을 붙인다.</summary>
        /// <param name="partAction">행동, 없으면 null</param>
        public void SetAction(IPartAction partAction)
        {
            PartAction = partAction;
        }

        /// <summary>행동을 정리하고, 조립 모델에 남는 상태이상 모음의 구독을 풀고 스탯을 정리한다.</summary>
        private void OnDestroy()
        {
            PartAction?.Dispose();
            statusStats?.Dispose();
            Stats?.Dispose();
        }

        #endregion

        #region 겉모습과 맞는 범위

        /// <summary>상점에서 집어 들면 자리의 모형을 숨기고, 놓으면 숨긴 것만 되돌린다.</summary>
        /// <param name="isOn">집어 들었는지</param>
        public void SetLifted(bool isOn)
        {
            foreach (Renderer hidden in liftedRenderers) if (hidden != null) hidden.enabled = true;
            liftedRenderers.Clear();
            if (!isOn) return;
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
        private void AddHitBox(Vector2 cellOffset, Vector2 size)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(cellOffset.x * WagonGrid.CELL_SIZE, BODY_HEIGHT * 0.5f, -cellOffset.y * WagonGrid.CELL_SIZE);
            box.size = new Vector3(size.x * BODY_INSET, BODY_HEIGHT, size.y * BODY_INSET);
            hitBoxes.Add(box);
        }

        /// <summary>공격이 날아온 쪽에서 가장 가까운 겉면 위치를 구한다.</summary>
        /// <param name="from">공격한 쪽 위치</param>
        /// <returns>맞은 위치</returns>
        public Vector3 GetHitPoint(Vector3 from)
        {
            Vector3 local = transform.InverseTransformPoint(from);
            local.y = AIM_HEIGHT;
            Vector3 best = aimPoint.localPosition;
            float nearest = float.MaxValue;
            foreach (BoxCollider box in hitBoxes)
            {
                Vector3 point = new Bounds(box.center, box.size).ClosestPoint(local);
                float distance = (point - local).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = point;
            }
            return transform.TransformPoint(best);
        }

        /// <summary>상대가 맞힐 수 있는지 정한다 (성은 다른 기물이 다 부서져야 맞는다).</summary>
        /// <param name="isOn">맞힐 수 있는지</param>
        public void SetExposed(bool isOn)
        {
            foreach (BoxCollider box in hitBoxes) box.enabled = isOn;
        }

        #endregion

        #region 매 프레임과 발동

        /// <summary>상태이상의 시간을 재고 도트 피해를 받은 뒤 행동을 돌린다.</summary>
        private void Update()
        {
            foreach (StatusInstance dot in Status.Tick(Time.deltaTime)) TakeDot(dot);
            PartAction?.Tick(Time.deltaTime);
        }

        /// <summary>쌓인 도트 피해를 꺼내 남아 있으면 받는다.</summary>
        /// <param name="dot">피해가 쌓인 상태이상</param>
        private void TakeDot(StatusInstance dot)
        {
            double amount = dot.TakePending() * dot.Data.TakenRate(Stats);
            if (amount > 0d && IsTargetable) TakeDamage(DamageContext.Fixed(amount, dot.Source, dot.Data.DamageKind));
        }

        /// <summary>행동이 있는 기물이면 바로 행동하게 한다.</summary>
        /// <param name="count">횟수</param>
        /// <param name="multiplier">포탑 피해 배율</param>
        /// <param name="wait">늦출 시간 (초)</param>
        public void Activate(int count, double multiplier, float wait = 0f)
        {
            PartAction?.Activate(count, multiplier, wait);
        }

        #endregion

        #region 체력

        /// <summary>최대 체력을 정하고 가득 채워 고친다 (보호막·무적은 사라진다).</summary>
        /// <param name="maxHp">최대 체력</param>
        /// <param name="hpScale">시트 체력에 곱한 배율</param>
        public void Repair(double maxHp, double hpScale = 1d)
        {
            HpScale = hpScale;
            MaxHp = maxHp;
            Hp = maxHp;
            if (maxHp > 0d) Part.PartDuelState.Mend();
            else Part.PartDuelState.Break();
            Status.Remove(EStatus.Invincible);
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
            Part.PartDuelState.Mend();
        }

        /// <summary>맞은 피해를 마차에 넘긴다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            OnHit?.Invoke(this, context);
        }

        /// <summary>보호막을 거치지 않고 체력을 잃는다 (대가로 내는 체력).</summary>
        /// <param name="amount">잃을 양</param>
        public void Lose(double amount)
        {
            OnDrained?.Invoke(this, amount);
        }

        /// <summary>보호막, 체력 순서로 깎고 0이 되면 부서진 것으로 표시한다.</summary>
        /// <param name="amount">받을 피해</param>
        /// <param name="isPiercing">보호막과 무적을 무시할지</param>
        /// <returns>부서지고 남은 피해</returns>
        public double Absorb(double amount, bool isPiercing = false)
        {
            if (!isPiercing)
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
                Part.PartDuelState.Break();
                Status.Clear();
                SetShield(0d);
            }
            return amount - taken;
        }

        /// <summary>효과로 체력을 회복한다 (넘친 회복은 패시브가 있으면 보호막이 된다).</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount)
        {
            double before = Hp;
            double left = Restore(amount);
            OnHpChanged?.Invoke(this);
            if (Hp > before) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Restored, side, Part, Position, null, Hp - before));
            double extra = Math.Min(left, healDraft.ShieldLimit - Shield);
            if (extra > 0d && Hp > 0d) AddShield(extra);
        }

        /// <summary>부서지지 않았으면 알리지 않고 체력을 채운다.</summary>
        /// <param name="amount">채울 양</param>
        /// <returns>쓰고 남은 양</returns>
        public double Restore(double amount)
        {
            if (Hp <= 0d) return amount;
            amount *= Stats.GetValue(EStatType.HealTaken);
            healDraft.Reset(this);
            EffectAccount.ModifyHeal(healDraft);
            amount *= Math.Max(0d, 1d - healDraft.Cut);
            double healed = Math.Min(MaxHp - Hp, amount);
            Hp += healed;
            return amount - healed;
        }

        #endregion

        #region 보호막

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
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.Shielded, side, Part, Position, null, amount));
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

        #endregion
    }
}

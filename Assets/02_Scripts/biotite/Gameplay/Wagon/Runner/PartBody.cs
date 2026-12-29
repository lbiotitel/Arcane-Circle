using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 성에 놓인 기물 하나의 몸: 상태이상을 들고, 기물의 효과로 회복하거나 잃는 체력을 성에 넘긴다 (기물은 맞지 않는다)
    public class PartBody : MonoBehaviour, IStatusTarget
    {
        private const float AIM_HEIGHT = 0.45f;    // 바닥에서 노릴 지점까지 높이 (m)

        public PlacedPart Part { get; private set; }
        public IPartAction PartAction { get; private set; }   // 포탑의 공격이나 막사의 소환, 행동이 없는 기물이면 null
        public Transform Model { get; private set; }
        private readonly List<Renderer> liftedRenderers = new List<Renderer>();   // 집어 들어 숨긴 렌더러

        public StatContainer Stats { get; private set; }   // 기물 하나의 스탯, 포탑도 이것을 함께 쓴다
        private StatusStatApplier statusStats;
        public StatusHolder Status => Part.PartDuelState.Status;
        public EffectBank EffectBank { get; private set; }              // 두 성의 효과를 보관하는 은행
        public EffectAccount EffectAccount => EffectBank.Of(Part);      // 이 기물의 효과 통장
        public StatBoosts Boosts => EffectAccount.StatBoosts;
        public double Speed => EffectAccount.Speed * Stats.GetValue(EStatType.ActionSpeed);   // 하는 일의 지금 속도 배율 (받은 속도 × 둔화·기절)

        private Castle castle;                          // 체력과 보호막을 가진 성
        public double Hp => castle.Hp;                  // 성의 전체 체력
        public double MaxHp => castle.StartHp;          // 대결을 시작할 때 전체 체력, %로 회복하거나 잃는 양의 기준
        public float HpRatio => castle.MaxHp > 0d ? (float)(castle.Hp / castle.MaxHp) : 0f;
        public double Shield => castle.Shield;          // 성의 전체 보호막

        private Transform aimPoint;                    // 상대가 노릴 지점
        public float HalfWidth { get; private set; }   // 좌우 절반 폭 (m)
        public float HalfDepth { get; private set; }   // 앞뒤 절반 폭 (m)
        public Transform TargetPoint => aimPoint;
        public Vector3 Position => transform.position;
        public bool IsTargetable => gameObject.activeInHierarchy;
        public bool IsAirborne => false;
        public bool IsLow => true;

        #region 준비와 정리

        /// <summary>기물과 모형을 받아 스탯과 효과를 띄울 지점을 만든다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="model">기물 모형</param>
        /// <param name="effectBank">효과 은행</param>
        /// <param name="castle">이 기물이 놓인 성</param>
        public void Init(PlacedPart part, Transform model, EffectBank effectBank, Castle castle)
        {
            Part = part;
            Model = model;
            EffectBank = effectBank;
            this.castle = castle;
            Stats = DefaultStats.CreateContainer(part.Data.BodyStats);
            statusStats = new StatusStatApplier(Status, Stats);
            Vector2 size = (Vector2)part.Size * CastleGrid.CELL_SIZE;
            HalfWidth = size.x * 0.5f;
            HalfDepth = size.y * 0.5f;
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

        #endregion

        #region 매 프레임과 발동

        /// <summary>상태이상의 시간을 재고 도트 피해를 받은 뒤 행동을 돌린다.</summary>
        private void Update()
        {
            Status.Tick(Time.deltaTime);
            PartAction?.Tick(Time.deltaTime);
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

        #region 맞고 회복하기

        /// <summary>성의 전체 체력을 대가로 낸다.</summary>
        /// <param name="amount">잃을 양</param>
        public void Lose(double amount)
        {
            castle.Pay(this, amount);
        }

        /// <summary>성의 전체 체력을 회복한다.</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount)
        {
            castle.Heal(this, amount);
        }

        /// <summary>성의 전체 보호막을 얻는다.</summary>
        /// <param name="amount">얻을 양</param>
        public void AddShield(double amount)
        {
            castle.AddShield(this, amount);
        }

        #endregion
    }
}

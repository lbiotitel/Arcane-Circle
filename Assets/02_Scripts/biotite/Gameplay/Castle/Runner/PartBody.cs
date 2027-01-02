using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 성에 놓인 기물 하나의 몸: 기물의 효과로 회복하거나 잃는 체력을 부대에 넘긴다 (기물은 맞지 않고 상태이상도 걸리지 않는다)
    public class PartBody : MonoBehaviour, IEffectTarget
    {
        private const float AIM_HEIGHT = 0.45f;    // 바닥에서 노릴 지점까지 높이 (m)

        public PlacedPart Part { get; private set; }
        public IPartAction PartAction { get; private set; }   // 포탑의 공격이나 막사의 소환, 행동이 없는 기물이면 null
        public Transform Model { get; private set; }
        private readonly List<Renderer> liftedRenderers = new List<Renderer>();   // 집어 들어 숨긴 렌더러

        public StatContainer Stats { get; private set; }   // 기물 하나의 스탯, 포탑도 이것을 함께 쓴다
        public EffectBank EffectBank { get; private set; }              // 두 성의 효과를 보관하는 은행
        public EffectAccount EffectAccount => EffectBank.Of(Part);      // 이 기물의 효과 통장
        public StatBoosts Boosts => EffectAccount.StatBoosts;
        private EffectAccount watched;                                  // 바뀌는 것을 듣는 통장
        public double Speed => EffectAccount.Speed * Stats.GetValue(EStatType.ActionSpeed) * DuelHaste;   // 하는 일의 지금 속도 배율 (받은 속도 × 몸의 속도 × 길어진 대결의 가속)

        public double DuelHaste { get; set; } = 1d;     // 대결이 길어질수록 커지는 속도 배율, 처음에는 1이다

        private UnitArmy army;                          // 회복·보호막·대가를 나누고, 강화가 바뀐 것을 알릴 부대
        public double MaxHp => army.Health.StartHp;     // 대결을 시작할 때 부대의 체력 합, %로 회복하거나 잃는 양의 기준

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
        /// <param name="army">이 성의 부대</param>
        public void Init(PlacedPart part, Transform model, EffectBank effectBank, UnitArmy army)
        {
            Part = part;
            Model = model;
            EffectBank = effectBank;
            this.army = army;
            Stats = DefaultStats.CreateContainer(part.Data.BodyStats);
            watched = EffectAccount;
            watched.OnChanged += HandleEffectsChanged;
            Vector2 size = (Vector2)part.Size * CastleGrid.CELL_SIZE;
            HalfWidth = size.x * 0.5f;
            HalfDepth = size.y * 0.5f;
            aimPoint = new GameObject("AimPoint").transform;
            aimPoint.SetParent(transform, false);
            aimPoint.localPosition = Vector3.up * AIM_HEIGHT;
        }

        /// <summary>포탑의 공격이나 막사의 소환을 붙이고 지금 스탯을 건다.</summary>
        /// <param name="partAction">행동, 없으면 null</param>
        public void SetAction(IPartAction partAction)
        {
            PartAction = partAction;
            PartAction?.RefreshStats();
        }

        /// <summary>통장이 바뀌면 자기 행동의 스탯을 다시 걸고 부대에 알린다.</summary>
        private void HandleEffectsChanged()
        {
            PartAction?.RefreshStats();
            army.Refresh(Part);
        }

        /// <summary>행동을 정리하고, 조립 모델에 남는 통장의 구독을 풀고 스탯을 정리한다.</summary>
        private void OnDestroy()
        {
            if (watched != null) watched.OnChanged -= HandleEffectsChanged;
            PartAction?.Dispose();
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

        /// <summary>기물의 행동을 돌린다.</summary>
        private void Update()
        {
            PartAction?.Tick(Time.deltaTime);
        }

        /// <summary>행동이 있는 기물이면 바로 행동하게 한다.</summary>
        /// <param name="count">횟수</param>
        /// <param name="multiplier">포탑 피해 배율</param>
        public void Activate(int count, double multiplier)
        {
            PartAction?.Activate(count, multiplier);
        }

        #endregion

        #region 부대의 체력

        /// <summary>부대의 체력을 대가로 낸다.</summary>
        /// <param name="amount">잃을 양</param>
        public void Lose(double amount)
        {
            army.Health.Pay(amount);
        }

        /// <summary>부대의 체력을 회복한다.</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount)
        {
            army.Health.Heal(amount);
        }

        /// <summary>부대가 보호막을 얻는다.</summary>
        /// <param name="amount">얻을 양</param>
        public void AddShield(double amount)
        {
            army.Health.AddShield(amount);
        }

        #endregion
    }
}

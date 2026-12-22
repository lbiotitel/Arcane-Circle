using System.Collections.Generic;
using DG.Tweening;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물 하나, 능력이 부를 때마다 부대를 불러 병사를 하나씩 줄지어 내보낸다 (언제 부를지는 막사의 본 행동 능력이 정한다)
    public class Barracks : IPartAction
    {
        private const float SPAWN_PUNCH = 0.15f;      // 병사가 나올 때 막사가 들썩이는 비율
        private const float SPAWN_DURATION = 0.3f;    // 들썩이는 시간 (초)

        private const float SPAWN_INTERVAL = 0.12f;   // 부대 안에서 병사가 나오는 간격 (초)
        private const int MAX_PENDING = 30;           // 밀려 있을 수 있는 병사 수
        private int pending;       // 아직 안 나온 병사 수
        private float spawnWait;   // 다음 병사까지 남은 시간 (초)

        private readonly PartBody body;        // 막사의 몸
        private readonly PlacedPart part;
        private readonly Transform building;   // 막사 기물 루트
        private readonly WagonLayout layout;   // 막사가 놓인 조립 모델
        private readonly UnitArmy army;      // 병사를 만들고 치우는 부대
        private readonly Wagon wagon;          // 행동력을 같이 쓰는 우리 마차
        private readonly DuelEventQueue duelEventQueue;    // 부대를 부른 것을 알릴 사건 줄

        public StatContainer UnitBonusStats { get; } = new StatContainer();   // 이 막사의 병사에게 줄 보너스, 값은 쓰지 않고 모디파이어만 담는다
        private readonly object bonusSource = new object();
        private readonly List<StatModifier> bonusBuffer = new List<StatModifier>();

        private bool isActive;

        #region 준비와 정리

        /// <summary>막사의 몸과 실린 마차를 받는다.</summary>
        /// <param name="body">막사의 몸</param>
        /// <param name="owner">병사 부대와 행동력을 가진 마차</param>
        public Barracks(PartBody body, WagonController owner)
        {
            this.body = body;
            part = body.Part;
            building = body.transform;
            layout = owner.Layout;
            army = owner.Army;
            wagon = owner.Wagon;
            duelEventQueue = owner.DuelEventQueue;
        }

        /// <summary>부대를 부를지 정한다 (나가 있는 병사는 그대로 둔다).</summary>
        /// <param name="isOn">부를지</param>
        public void SetActive(bool isOn)
        {
            isActive = isOn;
            pending = 0;
        }

        /// <summary>나간 병사는 마차가 부대째 치워 할 일이 없다.</summary>
        public void Cancel()
        {
        }

        /// <summary>정리할 것이 없다.</summary>
        public void Dispose()
        {
        }

        #endregion

        #region 스탯

        /// <summary>막사에 쌓인 강화와 다른 기물의 패시브에서 병사에게 줄 보너스를 다시 모은다.</summary>
        public void RefreshStats()
        {
            bonusBuffer.Clear();
            body.EffectBank.GetUnitBonuses(layout.Board, part, bonusBuffer);
            UnitBonusStats.RemoveModifier(bonusSource);
            foreach (StatModifier bonus in bonusBuffer)
            {
                if (!UnitBonusStats.Contains(bonus.Type)) UnitBonusStats.AddStat(new ModifierStat(bonus.Type, 0d));
                UnitBonusStats.AddModifier(bonus, bonusSource);
            }
        }

        /// <summary>내보낼 병사의 스탯을 구한다.</summary>
        /// <returns>병사 하나의 스탯</returns>
        public StatContainer GetCombatStats()
        {
            RefreshStats();
            return army.PreviewStats(part, UnitBonusStats);
        }

        /// <summary>부대를 준비하며 1초에 쓰는 행동력을 구한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            if (!body.EffectAccount.UnitPiece.IsCallingSquads) return 0d;
            return body.EffectAccount.UnitPiece.Action.EnergyPerSecond * wagon.EnergyCostRate;
        }

        #endregion

        #region 부대 부르기

        /// <summary>싸우는 중이면 그 횟수만큼 바로 부대를 부른다.</summary>
        /// <param name="count">횟수</param>
        /// <param name="multiplier">쓰지 않음</param>
        /// <param name="wait">쓰지 않음</param>
        public void Activate(int count, double multiplier, float wait)
        {
            if (isActive) for (int i = 0; i < count; i++) CallSquad();
        }

        /// <summary>막사를 들썩이며 부대 수와 능력에 맞는 병사 수만큼 새 부대를 부른다.</summary>
        private void CallSquad()
        {
            pending = Mathf.Min(MAX_PENDING, pending + Mathf.Max(1, body.EffectAccount.UnitPiece.SquadSize + part.PartDuelState.SquadBonus + (int)body.EffectAccount.Get(EStatType.SquadSize)));
            building.DOKill(true);
            building.DOPunchScale(Vector3.one * SPAWN_PUNCH, SPAWN_DURATION, 6, 0.6f).SetLink(building.gameObject);
            duelEventQueue.Raise(new DuelEvent(ETrigger.SquadOut, wagon.Side, part, building.position));
        }

        /// <summary>싸우는 중이면 부른 병사를 진영에 자리가 남는 만큼 하나씩 내보낸다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!isActive || !body.EffectAccount.UnitPiece.IsCallingSquads) return;
            spawnWait -= deltaTime;
            if (pending == 0 || spawnWait > 0f || !army.HasRoom) return;
            spawnWait = SPAWN_INTERVAL;
            pending--;
            RefreshStats();   // 적이 부서져도 바뀌는 보너스가 있어 내보내기 직전에 다시 모은다
            army.Spawn(part, body.EffectAccount.UnitPiece, UnitBonusStats, building.position, building.rotation, true);
        }

        #endregion
    }
}

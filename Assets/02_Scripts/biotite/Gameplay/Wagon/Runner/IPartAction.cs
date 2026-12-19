using System;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 대결 중 기물이 직접 하는 행동 (포탑은 쏘고 막사는 부대를 부른다), 기물의 몸이 많아야 하나를 들고 매 프레임 돌린다
    public interface IPartAction : IDisposable
    {
        public event Action<ETrigger, PlacedPart, Vector3> OnActed;   // 행동함 (능력이 반응할 사건, 기물, 자리)

        public StatContainer UnitBonusStats { get; }   // 이 기물이 부르는 병사에게 줄 보너스, 주지 않으면 null

        /// <summary>한 프레임 행동한다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public void Tick(float deltaTime);

        /// <summary>행동을 켜거나 끄고 이번 대결에 쌓인 것을 비운다.</summary>
        /// <param name="on">행동할지</param>
        public void SetActive(bool on);

        /// <summary>기다리지 않고 바로 행동한다.</summary>
        /// <param name="count">횟수</param>
        /// <param name="multiplier">피해 배율 (피해를 주는 행동만)</param>
        /// <param name="wait">첫 행동을 늦출 시간 (초)</param>
        public void Activate(int count, double multiplier, float wait);

        /// <summary>쉬지 않고 행동할 때 1초에 쓰는 행동력을 구한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse();

        /// <summary>강화나 이웃 보너스가 바뀐 뒤 행동에 쓰는 스탯을 다시 건다.</summary>
        public void RefreshStats();

        /// <summary>실제로 싸울 때 쓰는 스탯을 구한다 (툴팁용).</summary>
        /// <returns>전투 스탯</returns>
        public StatContainer GetCombatStats();

        /// <summary>대결이 끝나 이미 시작한 행동까지 치운다.</summary>
        public void Cancel();
    }
}

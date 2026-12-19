using System;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 장비 하나가 거는 스탯 한 줄
    [Serializable]
    public struct EquipmentStat
    {
        [SerializeField] private EStatType type;   // 바꿀 스탯 종류
        [SerializeField] private EStatModType modType;   // 값을 더할지 비율로 곱할지 합산 방식
        [SerializeField] private double value;   // 퍼센트는 소수 (10% = 0.1)

        public EStatType Type => type;
        public EStatModType ModType => modType;
        public double Value => value;

        /// <summary>스탯 한 줄을 만든다.</summary>
        /// <param name="type">올릴 스탯</param>
        /// <param name="modType">합산 방식</param>
        /// <param name="value">값 (퍼센트는 소수)</param>
        public EquipmentStat(EStatType type, EStatModType modType, double value)
        {
            this.type = type;
            this.modType = modType;
            this.value = value;
        }
    }
}

using System;
using UnityEngine;

namespace WagonSystem
{
    // 수치에 곱할 개수: 무엇을 세고, 몇 개마다 1로 보고, 몇까지 세는지
    [Serializable]
    public struct AmountScale
    {
        [SerializeField] private EAmountSource source;
        [SerializeField] private EWagonPartKind kind;
        [SerializeField] private EPieceTag tag;
        [SerializeField] private EStatus status;
        [SerializeField, Min(0f)] private float unit;   // 이만큼마다 1로 센다, 0이면 1
        [SerializeField, Min(0f)] private float max;    // 셀 수 있는 최대, 0이면 제한 없음

        public EAmountSource Source => source;
        public EStatus Status => status;
        public bool CountsAdjacent => source == EAmountSource.AdjacentKindCount || source == EAmountSource.AdjacentTagCount || source == EAmountSource.AdjacentAttack;   // 맞닿은 기물을 세는지

        /// <summary>센 값을 단위로 나누고 최대로 자른다.</summary>
        /// <param name="raw">센 값</param>
        /// <returns>곱할 개수</returns>
        public double Convert(double raw)
        {
            double count = unit > 0f ? Math.Floor(raw / unit) : raw;
            return max > 0f ? Math.Min(max, count) : count;
        }

        /// <summary>조립 상태만으로 셀 수 있는 개수를 구한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="owner">규칙이나 능력을 가진 기물</param>
        /// <returns>곱할 개수</returns>
        public double Count(WagonLayout layout, PlacedPart owner)
        {
            if (source == EAmountSource.One) return 1d;
            if (source == EAmountSource.Rounds) return Convert(owner.Growth - 1);
            double raw = 0d;
            foreach (PlacedPart part in layout.Placed) raw += CountPart(part, owner);
            return Convert(raw);
        }

        /// <summary>그 이웃이 수치를 키우는 데 세어지는지 확인한다.</summary>
        /// <param name="owner">규칙이나 능력을 가진 기물</param>
        /// <param name="other">볼 이웃</param>
        /// <returns>세어지는지</returns>
        public bool CountsNeighbor(PlacedPart owner, PlacedPart other)
        {
            return CountsAdjacent && CountPart(other, owner) > 0d;
        }

        /// <summary>기물 하나가 개수에 더하는 값을 구한다.</summary>
        /// <param name="part">셀 기물</param>
        /// <param name="owner">규칙이나 능력을 가진 기물</param>
        /// <returns>더할 값</returns>
        private double CountPart(PlacedPart part, PlacedPart owner)
        {
            if (source == EAmountSource.BrokenCount) return part.IsBroken ? 1d : 0d;
            if (part.IsBroken) return 0d;
            switch (source)
            {
                case EAmountSource.KindCount:
                    return part.Data.Kind == kind ? 1d : 0d;
                case EAmountSource.TagCount:
                    return part.Data.HasTag(tag) ? 1d : 0d;
                case EAmountSource.AdjacentKindCount:
                    return part.Data.Kind == kind && WagonLayout.IsInArea(owner, part, ENeighborArea.Adjacent) ? 1d : 0d;
                case EAmountSource.AdjacentTagCount:
                    return part.Data.HasTag(tag) && WagonLayout.IsInArea(owner, part, ENeighborArea.Adjacent) ? 1d : 0d;
                case EAmountSource.AdjacentAttack:
                    return part.Data.Kind == EWagonPartKind.Turret && part.Data is TurretPieceData turret && WagonLayout.IsInArea(owner, part, ENeighborArea.Adjacent) ? turret.TurretStats.GetBaseValue(Stats.EStatType.Attack) * part.LevelScale : 0d;
                default:
                    return 0d;
            }
        }

        /// <summary>무엇마다인지 쓴다.</summary>
        /// <returns>예: "마차의 #방어 하나마다 ", 고정이면 빈 글</returns>
        public string Describe()
        {
            string text = source switch
            {
                EAmountSource.One => string.Empty,
                EAmountSource.KindCount => $"마차의 {EquipmentText.KindName(kind)} 하나마다",
                EAmountSource.TagCount => $"마차의 #{EquipmentText.TagName(tag)} 하나마다",
                EAmountSource.AdjacentKindCount => $"맞닿은 {EquipmentText.KindName(kind)} 하나마다",
                EAmountSource.AdjacentTagCount => $"맞닿은 기물에 #{EquipmentText.TagName(tag)}이 있으면",
                EAmountSource.AdjacentAttack => "맞닿은 포탑의 공격력 1마다",
                EAmountSource.BrokenCount => "부서진 우리 기물 하나마다",
                EAmountSource.Rounds => "지난 판마다",
                EAmountSource.HeldGold => $"가진 골드 {Math.Max(1f, unit):0}마다",
                EAmountSource.LostHp => "잃은 체력만큼",
                EAmountSource.EventPower => "그 위력만큼",
                EAmountSource.EventPrice => "그 기물 가격만큼",
                EAmountSource.BlastCount => "이번 대결에서 터진 폭발마다",
                _ => $"{StatusStyle.GetName(status)}에 걸린 적 기물 하나마다",
            };
            if (text.Length == 0) return text;
            return max > 1f ? $"{text} (최대 {max:0.#}번) " : $"{text} ";
        }
    }
}

using System;
using System.Collections.Generic;
using Currencies;
using UnityEngine;

namespace WagonSystem
{
    // 수치에 곱할 개수: 무엇을 세고, 몇 개마다 1로 보고, 몇까지 세는지
    [Serializable]
    public struct CountMultiplier
    {
        [SerializeField] private EAmountSource source;   // 무엇을 세어 수치에 곱할지, One이면 곱하지 않음
        [ShowIf(nameof(source), EAmountSource.KindCount, EAmountSource.AdjacentKindCount, EAmountSource.DistinctKindCount)]
        [SerializeField] private EWagonPartKind kind;   // 셀 기물 종류
        [ShowIf(nameof(source), EAmountSource.TagCount, EAmountSource.AdjacentTagCount)]
        [SerializeField] private EPieceTag tag;   // 셀 기물 태그
        [ShowIf(nameof(source), EAmountSource.EnemyStatusCount)]
        [SerializeField] private EStatus status;   // 셀 적 기물에 걸린 상태이상
        [ShowIf(nameof(source), EAmountSource.RowNameCount)]
        [SerializeField] private string nameKey;        // 이름에 이 글자가 든 기물만 센다 (같은 줄 이름 세기)
        [ShowIf(nameof(source), EAmountSource.One, EAmountSource.AdjacentAlone, Not = true)]
        [SerializeField, Min(0f)] private float unit;   // 이만큼마다 1로 센다, 0이면 1
        [ShowIf(nameof(source), EAmountSource.One, EAmountSource.AdjacentAlone, Not = true)]
        [SerializeField, Min(0f)] private float max;    // 셀 수 있는 최대, 0이면 제한 없음

        public EAmountSource Source => source;
        public bool CountsAdjacent => source == EAmountSource.AdjacentKindCount || source == EAmountSource.AdjacentTagCount || source == EAmountSource.AdjacentAttack;   // 맞닿은 기물을 세는지

        private bool NeedsDuel => source == EAmountSource.HeldGold || source == EAmountSource.LostHp || source == EAmountSource.EventPower || source == EAmountSource.EventPrice || source == EAmountSource.BlastCount || source == EAmountSource.EnemyStatusCount;   // 발동할 때만 셀 수 있는지

        /// <summary>능력이 발동할 때 개수를 센다 (대결 중에만 있는 값도 센다).</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>곱할 개수</returns>
        public double Count(TriggerContext context)
        {
            switch (source)
            {
                case EAmountSource.HeldGold:
                    return context.Team.Wallet != null ? Convert(context.Team.Wallet.Get(ECurrencyType.Gold)) : 0d;
                case EAmountSource.LostHp:
                    return Convert(context.OwnerBody.MaxHp - context.OwnerBody.Hp);
                case EAmountSource.EventPower:
                    return Convert(context.Event.Amount);
                case EAmountSource.EventPrice:
                    return context.Source != null ? Convert(context.Source.Data.Price) : 0d;
                case EAmountSource.BlastCount:
                    return Convert(context.Team.BlastCount);
                case EAmountSource.EnemyStatusCount:
                    int afflicted = 0;
                    foreach (PartBody body in context.Rival.Bodies) if (!body.Part.Duel.IsBroken && body.Status.Has(status)) afflicted++;
                    return Convert(afflicted);
                default:
                    return Count(context.Team.Layout.Board, context.Owner);
            }
        }

        /// <summary>센 값을 단위로 나누고 최대로 자른다.</summary>
        /// <param name="raw">센 값</param>
        /// <returns>곱할 개수</returns>
        private double Convert(double raw)
        {
            double count = unit > 0f ? Math.Floor(raw / unit) : raw;
            return max > 0f ? Math.Min(max, count) : count;
        }

        /// <summary>조립 상태만으로 셀 수 있는 개수를 구한다 (규칙은 늘 이것으로 센다).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="owner">규칙이나 능력을 가진 기물</param>
        /// <returns>곱할 개수</returns>
        public double Count(WagonBoard board, PlacedPart owner)
        {
            if (source == EAmountSource.One) return 1d;
            if (NeedsDuel)
            {
                Debug.LogError($"{owner.Data.DisplayName}: {source}는 대결 중 능력에서만 셀 수 있어 규칙에는 쓰지 못한다.");
                return 0d;
            }
            if (source == EAmountSource.Rounds) return Convert(owner.Growth - 1);
            if (source == EAmountSource.DistinctKindCount) return Convert(CountDistinct(board));
            if (source == EAmountSource.AdjacentAlone) return CountAdjacent(board, owner) == 1 ? 1d : 0d;
            double raw = 0d;
            foreach (PlacedPart part in board.Placed) raw += CountPart(part, owner);
            return Convert(raw);
        }

        /// <summary>맞닿은 기물을 센다 (판자 제외).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="owner">가운데 기물</param>
        /// <returns>기물 수</returns>
        private static int CountAdjacent(WagonBoard board, PlacedPart owner)
        {
            int count = 0;
            foreach (PlacedPart part in board.Placed) if (part != owner && !part.Duel.IsBroken && part.Data.Kind != EWagonPartKind.Plank && PieceArea.IsInArea(owner, part, ENeighborArea.Adjacent)) count++;
            return count;
        }

        /// <summary>그 종류 기물 중 이름이 다른 것을 센다.</summary>
        /// <param name="board">바닥판</param>
        /// <returns>이름 가짓수</returns>
        private int CountDistinct(WagonBoard board)
        {
            HashSet<WagonPartData> names = new HashSet<WagonPartData>();
            foreach (PlacedPart part in board.Placed) if (!part.Duel.IsBroken && part.Data.Kind == kind) names.Add(part.Data);
            return names.Count;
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
            if (source == EAmountSource.BrokenCount) return part.Duel.IsBroken ? 1d : 0d;
            if (part.Duel.IsBroken) return 0d;
            switch (source)
            {
                case EAmountSource.KindCount:
                    return part.Data.Kind == kind ? 1d : 0d;
                case EAmountSource.TagCount:
                    return part.Data.HasTag(tag) ? 1d : 0d;
                case EAmountSource.AdjacentKindCount:
                    return part.Data.Kind == kind && PieceArea.IsInArea(owner, part, ENeighborArea.Adjacent) ? 1d : 0d;
                case EAmountSource.AdjacentTagCount:
                    return part.Data.HasTag(tag) && PieceArea.IsInArea(owner, part, ENeighborArea.Adjacent) ? 1d : 0d;
                case EAmountSource.PartCount:
                    return part.Data.Kind != EWagonPartKind.Plank ? 1d : 0d;
                case EAmountSource.RowNameCount:
                    return part != owner && !string.IsNullOrEmpty(nameKey) && part.Data.DisplayName.Contains(nameKey) && PieceArea.IsInArea(owner, part, ENeighborArea.Row) ? 1d : 0d;
                case EAmountSource.AdjacentAttack:
                    return part.Data.Kind == EWagonPartKind.Turret && part.Data is TurretPieceData turret && PieceArea.IsInArea(owner, part, ENeighborArea.Adjacent) ? turret.TurretStats.GetBaseValue(Stats.EStatType.Attack) : 0d;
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
                EAmountSource.KindCount => $"{EquipmentText.KindName(kind)}당",
                EAmountSource.TagCount => $"#{EquipmentText.TagName(tag)}당",
                EAmountSource.AdjacentKindCount => $"맞닿은 {EquipmentText.KindName(kind)}당",
                EAmountSource.AdjacentTagCount => $"맞닿은 #{EquipmentText.TagName(tag)} 있으면",
                EAmountSource.AdjacentAttack => "맞닿은 포탑 공격력 1당",
                EAmountSource.BrokenCount => "부서진 우리 기물당",
                EAmountSource.Rounds => "지난 판당",
                EAmountSource.HeldGold => $"가진 골드 {Math.Max(1f, unit):0}당",
                EAmountSource.LostHp => "잃은 체력만큼",
                EAmountSource.EventPower => "그 위력만큼",
                EAmountSource.EventPrice => "그 기물 가격만큼",
                EAmountSource.BlastCount => "터진 폭발당",
                EAmountSource.DistinctKindCount => $"이름이 다른 {EquipmentText.KindName(kind)}당",
                EAmountSource.PartCount => "마차의 기물당",
                EAmountSource.RowNameCount => $"같은 줄 {nameKey}당",
                EAmountSource.AdjacentAlone => "맞닿은 기물이 하나뿐이면",
                _ => $"{StatusStyle.GetName(status)} 걸린 적 기물당",
            };
            if (text.Length == 0) return text;
            if (unit > 1f && max == 1f && text.EndsWith("당")) return $"{text.Substring(0, text.Length - 1)} {unit:0}개 이상이면 ";
            return max > 1f ? $"{text} (최대 {max:0.#}번) " : $"{text} ";
        }
    }
}

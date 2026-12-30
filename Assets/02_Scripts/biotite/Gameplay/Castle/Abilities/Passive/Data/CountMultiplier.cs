using System;
using System.Collections.Generic;
using Currencies;
using UnityEngine;

namespace CastleSystem
{
    // 수치에 곱할 개수: 무엇을 세고, 몇 개마다 1로 보고, 몇까지 세는지
    [Serializable]
    public struct CountMultiplier
    {
        private const float NEARBY_RADIUS = 2.5f;   // 주변으로 보는 거리 (m)

        [SerializeField] private EAmountSource source;   // 무엇을 세어 수치에 곱할지, One이면 곱하지 않음
        [ShowIf(nameof(source), EAmountSource.KindCount, EAmountSource.StarKindCount, EAmountSource.DistinctKindCount)]
        [SerializeField] private EPieceKind kind;   // 셀 기물 종류
        [ShowIf(nameof(source), EAmountSource.TagCount, EAmountSource.StarTagCount)]
        [SerializeField] private EPieceTag tag;   // 셀 기물 태그
        [ShowIf(nameof(source), EAmountSource.EnemyStatusCount)]
        [SerializeField] private EStatus status;   // 셀 적 병사에 걸린 상태이상
        [ShowIf(nameof(source), EAmountSource.StarNameCount)]
        [SerializeField] private string nameKey;        // 이름에 이 글자가 든 기물만 센다 (별 칸 이름 세기)
        [ShowIf(nameof(source), EAmountSource.One, EAmountSource.StarAlone, Not = true)]
        [SerializeField, Min(0f)] private float unit;   // 이만큼마다 1로 센다, 0이면 1
        [ShowIf(nameof(source), EAmountSource.One, EAmountSource.StarAlone, Not = true)]
        [SerializeField, Min(0f)] private float max;    // 셀 수 있는 최대, 0이면 제한 없음

        public EAmountSource Source => source;
        public bool IsCounted => source != EAmountSource.One;                                  // 무언가를 세는지
        public bool IsSwitch => max == 1f || source == EAmountSource.StarAlone;   // 개수가 아니라 켜지고 꺼지기만 하는지
        private bool IsStarCounted => source is EAmountSource.StarKindCount or EAmountSource.StarTagCount or EAmountSource.StarAttack   // 별 칸에 놓인 기물을 세는지
            or EAmountSource.StarNameCount or EAmountSource.StarPrice or EAmountSource.StarPieces;
        private bool IsDuelOnly => source is EAmountSource.HeldGold or EAmountSource.LostHp or EAmountSource.EventPower or EAmountSource.EventPrice   // 발동할 때만 셀 수 있는지
            or EAmountSource.BlastCount or EAmountSource.EnemyStatusCount or EAmountSource.NearbyUnits or EAmountSource.UnitsAlive or EAmountSource.SquadUnits;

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
                    return Convert(Math.Max(0d, context.CastleController.Castle.MaxHp - context.CastleController.Castle.Hp));
                case EAmountSource.EventPower:
                    return Convert(context.Event.Amount);
                case EAmountSource.EventPrice:
                    return context.Source != null ? Convert(context.Source.Data.Price) : 0d;
                case EAmountSource.BlastCount:
                    return Convert(context.Team.BlastCount);
                case EAmountSource.EnemyStatusCount:
                    int afflicted = 0;
                    foreach (Unit unit in context.Hostile.Army.Alive) if (UnitArmy.IsFighting(unit) && unit.Status.Has(status)) afflicted++;
                    return Convert(afflicted);
                case EAmountSource.NearbyUnits:
                    return Convert(CountNearby(context));
                case EAmountSource.UnitsAlive:
                    return Convert(context.CastleController.Army.Alive.Count);
                case EAmountSource.SquadUnits:
                    return Convert(context.CastleController.Army.CountMain(context.Owner));
                default:
                    return Count(context.Team.Layout.Board, context.Owner);
            }
        }

        /// <summary>사건의 병사 주변에 같은 막사 병사가 몇인지 센다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>자기를 뺀 수</returns>
        private static int CountNearby(TriggerContext context)
        {
            int count = 0;
            foreach (Unit unit in context.CastleController.Army.Alive)
                if (UnitArmy.IsFighting(unit) && unit != context.Event.Unit && unit.Part == context.Source && (unit.Position - context.Position).sqrMagnitude <= NEARBY_RADIUS * NEARBY_RADIUS) count++;
            return count;
        }

        /// <summary>센 값을 단위로 나누고 최대로 자른다.</summary>
        /// <param name="raw">센 값</param>
        /// <returns>곱할 개수</returns>
        private double Convert(double raw)
        {
            double count = unit > 0f ? Math.Floor(raw / unit) : raw;
            return max > 0f ? Math.Min(max, count) : count;
        }

        /// <summary>조립 상태만으로 셀 수 있는 개수를 구한다 (패시브는 늘 이것으로 센다).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="owner">패시브나 능력을 가진 기물</param>
        /// <returns>곱할 개수</returns>
        public double Count(CastleBoard board, PlacedPart owner)
        {
            if (source == EAmountSource.One) return 1d;
            if (IsDuelOnly)
            {
                Debug.LogError($"{owner.Data.DisplayName}: {source}는 대결 중 능력에서만 셀 수 있어 패시브에는 쓰지 못한다.");
                return 0d;
            }
            if (source == EAmountSource.Rounds) return Convert(owner.Growth - 1);
            if (source == EAmountSource.DistinctKindCount) return Convert(CountDistinct(board));
            if (source == EAmountSource.StarAlone) return board.CountStarred(owner) == 1 ? 1d : 0d;
            double raw = 0d;
            foreach (PlacedPart part in board.Placed) raw += CountPart(board, part, owner);
            return Convert(raw);
        }

        /// <summary>그 종류 기물 중 이름이 다른 것을 센다.</summary>
        /// <param name="board">바닥판</param>
        /// <returns>이름 가짓수</returns>
        private int CountDistinct(CastleBoard board)
        {
            HashSet<PieceData> names = new HashSet<PieceData>();
            foreach (PlacedPart part in board.Placed) if (part.Data.Kind == kind) names.Add(part.Data);
            return names.Count;
        }

        /// <summary>그 이웃이 수치를 키우는 데 세어지는지 확인한다.</summary>
        /// <param name="board">두 기물이 놓인 바닥판</param>
        /// <param name="owner">패시브나 능력을 가진 기물</param>
        /// <param name="other">볼 이웃</param>
        /// <returns>세어지는지</returns>
        public bool CountsNeighbor(CastleBoard board, PlacedPart owner, PlacedPart other)
        {
            return IsStarCounted && CountPart(board, other, owner) > 0d;
        }

        /// <summary>기물 하나가 개수에 더하는 값을 구한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="part">셀 기물</param>
        /// <param name="owner">패시브나 능력을 가진 기물</param>
        /// <returns>더할 값</returns>
        private double CountPart(CastleBoard board, PlacedPart part, PlacedPart owner)
        {
            switch (source)
            {
                case EAmountSource.KindCount:
                    return part.Data.Kind == kind ? 1d : 0d;
                case EAmountSource.TagCount:
                    return part.Data.HasTag(tag) ? 1d : 0d;
                case EAmountSource.StarKindCount:
                    return part.Data.Kind == kind && board.IsInArea(owner, part, ENeighborArea.Star) ? 1d : 0d;
                case EAmountSource.StarTagCount:
                    return part.Data.HasTag(tag) && board.IsInArea(owner, part, ENeighborArea.Star) ? 1d : 0d;
                case EAmountSource.PartCount:
                    return part.Data.IsPlank ? 0d : 1d;
                case EAmountSource.StarNameCount:
                    return part != owner && !string.IsNullOrEmpty(nameKey) && part.Data.DisplayName.Contains(nameKey) && board.IsInArea(owner, part, ENeighborArea.Star) ? 1d : 0d;
                case EAmountSource.StarPrice:
                    return part != owner && board.IsInArea(owner, part, ENeighborArea.Star) ? part.Data.Price : 0d;
                case EAmountSource.StarPieces:
                    return part != owner && !part.Data.IsPlank && board.IsInArea(owner, part, ENeighborArea.Star) ? 1d : 0d;
                case EAmountSource.OnTopPieces:
                    return !part.Data.IsPlank && board.IsInArea(owner, part, ENeighborArea.OnTop) ? 1d : 0d;
                case EAmountSource.StarAttack:
                    return part.Data.Kind == EPieceKind.Turret && part.Data is TurretPieceData turret && board.IsInArea(owner, part, ENeighborArea.Star) ? turret.TurretStats.GetBaseValue(Stats.EStatType.Attack) : 0d;
                default:
                    return 0d;
            }
        }

        /// <summary>무엇마다인지 쓴다.</summary>
        /// <returns>예: "성의 #방어 하나마다 ", 고정이면 빈 글</returns>
        public string Describe()
        {
            string text = source switch
            {
                EAmountSource.One => string.Empty,
                EAmountSource.KindCount => $"{EquipmentText.KindName(kind)}당",
                EAmountSource.TagCount => $"#{EquipmentText.TagName(tag)}당",
                EAmountSource.StarKindCount => $"★ {EquipmentText.KindName(kind)}당",
                EAmountSource.StarTagCount => $"★ #{EquipmentText.TagName(tag)} 있으면",
                EAmountSource.StarAttack => "★ 포탑 공격력 1당",
                EAmountSource.Rounds => "지난 판당",
                EAmountSource.HeldGold => $"가진 골드 {Math.Max(1f, unit):0}당",
                EAmountSource.LostHp => "잃은 체력만큼",
                EAmountSource.EventPower => "그 위력만큼",
                EAmountSource.EventPrice => "그 기물 가격만큼",
                EAmountSource.BlastCount => "터진 폭발당",
                EAmountSource.DistinctKindCount => $"이름이 다른 {EquipmentText.KindName(kind)}당",
                EAmountSource.PartCount => "성의 기물당",
                EAmountSource.StarNameCount => $"★ {nameKey}당",
                EAmountSource.NearbyUnits => "주변의 같은 분대 병사당",
                EAmountSource.UnitsAlive => "살아남은 병사당",
                EAmountSource.SquadUnits => $"이곳 병사 {Math.Max(1f, unit):0}명당",
                EAmountSource.StarPrice => "★ 기물 가격당",
                EAmountSource.StarPieces => "★ 기물당",
                EAmountSource.OnTopPieces => "위에 놓인 기물당",
                EAmountSource.StarAlone => "★ 기물이 하나뿐이면",
                _ => $"{StatusStyle.GetName(status)} 걸린 적 병사당",
            };
            if (text.Length == 0) return text;
            if (unit > 1f && max == 1f && text.EndsWith("당")) return $"{text.Substring(0, text.Length - 1)} {unit:0}개 이상이면 ";
            return max > 1f ? $"{text} (최대 {max:0.#}번) " : $"{text} ";
        }
    }
}

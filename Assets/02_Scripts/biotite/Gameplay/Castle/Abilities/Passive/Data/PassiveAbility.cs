using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using UnityEngine;

namespace CastleSystem
{
    // 늘 켜져 있는 기물 능력(패시브) 하나: 어느 범위의 어떤 기물에게, 몇 배로, 어떤 효과들을 거는지
    [Serializable]
    public class PassiveAbility
    {
        [SerializeField] private ENeighborArea area = ENeighborArea.Self;   // 패시브가 걸릴 기물의 범위
        [SerializeField] private List<EPieceKind> kinds = new List<EPieceKind>();   // 비우면 전부
        [SerializeField] private List<EPieceTag> tags = new List<EPieceTag>();              // 하나라도 있으면 된다, 비우면 전부
        [SerializeField] private List<EItemGrade> grades = new List<EItemGrade>();          // 비우면 전부
        [SerializeField] private string nameKey;                                            // 이름에 이 글자가 든 기물만, 비우면 전부
        [SerializeField] private bool isDuplicatesOnly;                                       // 성에 같은 이름이 2개 이상인 기물만
        [SerializeField] private bool isPriciestOnly;                                       // 받을 수 있는 기물 중 가장 비싼 하나만
        [SerializeField] private CountMultiplier per;                                           // 수치에 곱할 개수
        [SerializeReference] private List<PassiveEffect> effects = new List<PassiveEffect>();    // 걸 효과들

        public ENeighborArea Area => area;
        public IReadOnlyList<PassiveEffect> Effects => effects;
        public bool IsRoundCounted => per.Source == EAmountSource.Rounds || effects.Exists(effect => effect.IsRoundCounted);   // 놓은 뒤 지난 판을 세는지

        /// <summary>그 기물에 패시브가 걸리는지 확인한다.</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="receiver">받을 기물</param>
        /// <param name="board">두 기물이 놓인 바닥판</param>
        /// <returns>걸리는지</returns>
        public bool Affects(PlacedPart giver, PlacedPart receiver, CastleBoard board)
        {
            if (!board.IsInArea(giver, receiver, area) || !Accepts(receiver, board)) return false;   // 대부분 범위에서 걸러지므로 먼저 본다
            return !isPriciestOnly || receiver == FindPriciest(giver, board);
        }

        /// <summary>패시브를 받을 수 있는 기물 중 가장 비싼 것을 찾는다 (값이 같으면 먼저 놓은 것).</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="board">바닥판</param>
        /// <returns>가장 비싼 기물, 없으면 null</returns>
        private PlacedPart FindPriciest(PlacedPart giver, CastleBoard board)
        {
            PlacedPart priciest = null;
            foreach (PlacedPart part in board.Placed)
                if (Accepts(part, board) && board.IsInArea(giver, part, area) && (priciest == null || part.Data.Price > priciest.Data.Price)) priciest = part;
            return priciest;
        }

        /// <summary>자리와 상관없이 그 기물이 패시브를 받을 조건에 맞는지 확인한다.</summary>
        /// <param name="receiver">받을 기물</param>
        /// <param name="board">받을 기물이 놓인 바닥판</param>
        /// <returns>맞는지</returns>
        public bool Accepts(PlacedPart receiver, CastleBoard board)
        {
            PieceData data = receiver.Data;
            if (data.IsPlank || (area != ENeighborArea.Self && !PartFilter.Matches(data, kinds, tags))) return false;
            if (grades.Count > 0 && !grades.Contains(data.Grade)) return false;
            if (!string.IsNullOrEmpty(nameKey) && !data.DisplayName.Contains(nameKey)) return false;
            return !isDuplicatesOnly || (board.Placed.Contains(receiver) && board.Placed.Count(other => other.Data == data) >= 2);
        }

        /// <summary>효과의 수치에 곱할 개수를 센다.</summary>
        /// <param name="board">패시브를 가진 기물이 놓인 바닥판</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <returns>개수, 세지 않는 패시브면 1</returns>
        public double GetAmount(CastleBoard board, PlacedPart giver)
        {
            return per.Count(board, giver);
        }

        /// <summary>그 이웃이 수치를 키우는 데 세어지는지 확인한다.</summary>
        /// <param name="board">두 기물이 놓인 바닥판</param>
        /// <param name="owner">패시브를 가진 기물</param>
        /// <param name="other">볼 이웃</param>
        /// <returns>세어지는지</returns>
        public bool CountsNeighbor(CastleBoard board, PlacedPart owner, PlacedPart other)
        {
            return per.CountsNeighbor(board, owner, other);
        }

        /// <summary>누구에게 걸리는지 쓴다.</summary>
        /// <returns>예: "★ 포탑·막사", 자기 자신이면 "항상"</returns>
        public string Header()
        {
            if (area == ENeighborArea.Self) return "항상";
            string grade = grades.Count == 0 ? string.Empty : $"{UISystem.GradeStyle.GetName(grades[0])}{(grades.Count > 1 ? " 이상" : string.Empty)} ";
            if (isDuplicatesOnly) return "성에 이름이 같은 기물이 2개 이상이면 그 기물들";
            return $"{EquipmentText.AreaName(area)} {(isPriciestOnly ? "가장 비싼 " : string.Empty)}{grade}{(string.IsNullOrEmpty(nameKey) ? PartFilter.Describe(kinds, tags) : nameKey)}";
        }

        /// <summary>효과 하나가 하는 일을 무엇을 세는지와 함께 쓴다.</summary>
        /// <param name="effect">이 패시브의 효과</param>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public string Describe(PassiveEffect effect, double scale)
        {
            return per.Describe() + effect.Describe(scale);
        }

        /// <summary>효과 문구 뒤에 지금 배치와 지난 판으로 계산한 값을 붙인다 (늘 같은 효과면 문구 그대로).</summary>
        /// <param name="effect">이 패시브의 효과</param>
        /// <param name="power">수치 배율</param>
        /// <param name="board">바닥판</param>
        /// <param name="giver">패시브를 가진 놓인 기물</param>
        /// <returns>예: "짐칸당 공격력 +10% (지금 +30%)"</returns>
        public string DescribeNow(PassiveEffect effect, double power, CastleBoard board, PlacedPart giver)
        {
            string text = Describe(effect, power);
            if (!per.IsCounted && !effect.IsRoundCounted) return text;
            double amount = GetAmount(board, giver);
            string now = !per.IsSwitch ? effect.DescribeValue(giver, power, amount) : amount > 0d ? "켜짐" : "꺼짐";
            return text.EndsWith(")") ? $"{text.Substring(0, text.Length - 1)}, 지금 {now})" : $"{text} (지금 {now})";
        }
    }
}

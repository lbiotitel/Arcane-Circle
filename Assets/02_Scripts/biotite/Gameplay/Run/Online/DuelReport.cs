using System;
using System.Collections.Generic;
using CastleSystem;
using Currencies;
using RunSystem;
using UnityEngine;

namespace OnlineSystem
{
    // 대결을 계산한 사람이 상대에게 돌려주는 것: 바뀐 골드 하나와, 피해를 준 기물마다 칸 x·y·기물 피해·병사 피해
    public static class DuelReport
    {
        private const int ENTRY_SIZE = 4;   // 기물 하나에 쓰는 숫자 수

        /// <summary>상대에게 돌려줄 것을 숫자로 적는다.</summary>
        /// <param name="goldChange">대결 중 상대가 얻거나 쓴 골드</param>
        /// <param name="tally">상대 기물이 준 피해</param>
        /// <returns>숫자 목록</returns>
        public static List<int> Create(double goldChange, DuelTally tally)
        {
            List<int> numbers = new List<int> { (int)goldChange };
            foreach ((PlacedPart part, double piece, double unit) in tally.GetRanking())
            {
                Vector2Int cell = part.Position + part.Cells[0];
                numbers.Add(cell.x);
                numbers.Add(cell.y);
                numbers.Add((int)Math.Round(piece));
                numbers.Add((int)Math.Round(unit));
            }
            return numbers;
        }

        /// <summary>대결에서 얻거나 쓴 골드를 지갑에 넣는다.</summary>
        /// <param name="numbers">받은 숫자, 싸우지 않았으면 빈 목록</param>
        /// <param name="wallet">지갑</param>
        public static void ApplyGold(IReadOnlyList<int> numbers, CurrencyContainer wallet)
        {
            if (numbers.Count == 0) return;
            int gold = numbers[0];
            if (gold > 0) wallet.Add(ECurrencyType.Gold, gold);
            else if (gold < 0) wallet.TrySpend(ECurrencyType.Gold, -gold);
        }

        /// <summary>내 기물이 준 피해를 기물마다 채운다.</summary>
        /// <param name="numbers">받은 숫자, 싸우지 않았으면 빈 목록</param>
        /// <param name="layout">내 조립 모델</param>
        /// <param name="tally">채울 곳</param>
        public static void ApplyTally(IReadOnlyList<int> numbers, CastleLayout layout, DuelTally tally)
        {
            for (int i = 1; i + ENTRY_SIZE <= numbers.Count; i += ENTRY_SIZE)
            {
                PlacedPart part = layout.Board.GetPartAt(new Vector2Int(numbers[i], numbers[i + 1]));
                if (part == null) continue;
                tally.Add(part, numbers[i + 2], false);
                tally.Add(part, numbers[i + 3], true);
            }
        }
    }
}

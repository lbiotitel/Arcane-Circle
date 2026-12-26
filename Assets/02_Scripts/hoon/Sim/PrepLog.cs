using System.Collections.Generic;
using RunSystem;
using WagonSystem;

namespace Sim
{
    // 준비 한 번의 기록: 시작 골드, 산 것·판 것, 다시 뽑기, 쓴 골드
    public class PrepLog
    {
        public double GoldStart { get; }
        public List<string> Bought { get; } = new List<string>();
        public List<string> Sold { get; } = new List<string>();
        public int Rerolls { get; private set; }
        public double GoldSpent { get; private set; }   // 사기·다시 뽑기에 쓴 골드
        public double SoldGold { get; private set; }    // 팔아서 받은 골드

        /// <summary>준비를 시작할 때의 골드로 만든다.</summary>
        /// <param name="goldStart">시작 골드</param>
        public PrepLog(double goldStart)
        {
            GoldStart = goldStart;
        }

        /// <summary>산 기물을 적는다.</summary>
        /// <param name="piece">산 기물</param>
        public void Buy(WagonPartData piece)
        {
            Bought.Add(piece.Id);
            GoldSpent += piece.Price;
        }

        /// <summary>판 기물을 적는다.</summary>
        /// <param name="piece">판 기물</param>
        /// <param name="gold">받은 골드</param>
        public void Sell(WagonPartData piece, double gold)
        {
            Sold.Add(piece.Id);
            SoldGold += gold;
        }

        /// <summary>다시 뽑기를 적는다.</summary>
        public void Reroll()
        {
            Rerolls++;
            GoldSpent += RunShop.REROLL_COST;
        }
    }
}

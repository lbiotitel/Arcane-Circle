using System;
using System.Collections.Generic;
using Sim;

namespace PvpStats
{
    // 가치 학습 결과: 기물마다 배운 가치, 가격 1의 영향 k, 우리 쪽 유리함 b, 남겨 둔 대결로 잰 정확도(가격만 쓴 예측과 비교)
    public class LearnResult
    {
        public List<PieceValue> Values { get; } = new List<PieceValue>();
        public double PriceScale { get; set; }   // k: 가격 차 1이 승률 로짓에 주는 영향
        public double SideBias { get; set; }     // b: 같은 배치끼리일 때 우리 쪽 로짓
        public int TrainSamples { get; set; }
        public int TestSamples { get; set; }
        public double Accuracy { get; set; }
        public double BaselineAccuracy { get; set; }   // 가격만 쓴 예측
        public double LogLoss { get; set; }
        public double BaselineLogLoss { get; set; }
        public bool IsBetter => TestSamples > 0 && PriceScale > 0d && LogLoss < BaselineLogLoss;   // 남겨 둔 대결에서 가격만 쓴 예측보다 나은지

        /// <summary>배운 가치를 가치표 파일 모양으로 바꾼다.</summary>
        /// <param name="source">배운 기록 설명</param>
        /// <returns>가치표</returns>
        public PieceValueBook ToBook(string source)
        {
            PieceValueBook book = new PieceValueBook(source, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            foreach (PieceValue value in Values)
            {
                book.Entries.Add(new PieceValueEntry(value.Id, value.Value));
            }
            return book;
        }
    }
}

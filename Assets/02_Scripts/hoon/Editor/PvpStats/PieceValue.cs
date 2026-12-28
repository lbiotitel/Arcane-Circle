namespace PvpStats
{
    // 배운 가치 표의 기물 한 줄: 가격, 배운 가치, 차이, 나온 대결 수
    public class PieceValue
    {
        public string Id { get; }
        public int Price { get; }
        public double Value { get; }   // 가격과 같은 단위
        public double Gap => Value - Price;   // 양수면 가격보다 센 기물
        public int Games { get; }      // 우리나 상대 쪽에 나온 대결 수

        /// <summary>기물 한 줄을 담는다.</summary>
        /// <param name="id">기물 id</param>
        /// <param name="price">가격</param>
        /// <param name="value">배운 가치</param>
        /// <param name="games">나온 대결 수</param>
        public PieceValue(string id, int price, double value, int games)
        {
            Id = id;
            Price = price;
            Value = value;
            Games = games;
        }
    }
}

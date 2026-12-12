namespace Customer
{
    // 도매상 요청: 많이 가진 전리품을 한꺼번에 싸게 사 간다
    public class BulkLootRequest : LootRequest
    {
        public override string Text => $"{Loot.DisplayName} {Count}개 한꺼번에 살게요.\n{(1d - PriceScale) * 100d:0}% 깎아 <color=#FFD54A>{Gold:N0}G</color> 어때요?";

        /// <summary>전리품·개수·가격 배율로 도매 요청을 만든다.</summary>
        /// <param name="loot">원하는 전리품</param>
        /// <param name="count">원하는 개수</param>
        /// <param name="priceScale">기본가에 곱하는 배율</param>
        public BulkLootRequest(Items.LootData loot, int count, double priceScale) : base(loot, count, priceScale)
        {
        }
    }
}

using Currencies;
using Cysharp.Threading.Tasks;
using Items;

namespace Customer
{
    // 손님이 전리품을 개수만큼 사 가는 요청, 골드는 기본가 × 개수 × 가격 배율
    public class LootRequest : CustomerRequest
    {
        public LootData Loot { get; }
        public int Count { get; }
        public double PriceScale { get; }
        public double Gold { get; }

        public override string Text => $"{Loot.DisplayName} {Count}개를 사고 싶어요.\n<color=#FFD54A>{Gold:N0}G</color> 드릴게요.";
        public override string AcceptLabel => "팔기";
        public override string BlockedReason => "전리품 부족";

        /// <summary>전리품·개수·가격 배율로 요청을 만든다. 골드는 소수점을 버린다.</summary>
        /// <param name="loot">원하는 전리품</param>
        /// <param name="count">원하는 개수</param>
        /// <param name="priceScale">기본가에 곱하는 배율</param>
        public LootRequest(LootData loot, int count, double priceScale = 1d)
        {
            Loot = loot;
            Count = count;
            PriceScale = priceScale;
            Gold = System.Math.Floor((double)loot.Price * count * priceScale);
        }

        /// <summary>요청 개수 이상 가졌는지 반환한다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <returns>수락할 수 있으면 true</returns>
        public override bool CanAccept(PlayerProgress progress)
        {
            return progress.Loot.Get(Loot) >= Count;
        }

        /// <summary>전리품을 빼고 손님에게 하나씩 던져, 닿을 때마다 골드를 나눠 받는다.</summary>
        /// <param name="context">창구가 넘겨주는 진행 데이터·연출 도구</param>
        /// <returns>던지기 연출이 끝나면 완료되는 작업</returns>
        public override async UniTask Accept(CustomerContext context)
        {
            if (!context.Progress.Loot.TrySpend(Loot, Count))
            {
                return;
            }
            CurrencyContainer currency = context.Progress.Currency;
            await context.ThrowEffect.PlayAsync(Loot.Icon, Count, Gold, context.Customer, share => currency.Add(ECurrencyType.Gold, share));
        }
    }
}

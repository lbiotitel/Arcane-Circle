using Currencies;
using Cysharp.Threading.Tasks;
using Items;

namespace Customer
{
    // 손님이 전리품을 개수만큼 사 가는 요청, 골드는 기본가 × 개수
    public class LootRequest : CustomerRequest
    {
        public LootData Loot { get; }
        public int Count { get; }
        public double Gold { get; }

        public override string Text => $"{Loot.DisplayName} {Count}개를 사고 싶어요.\n{Gold:N0}G 드릴게요.";

        /// <summary>전리품과 개수로 요청을 만든다.</summary>
        /// <param name="loot">원하는 전리품</param>
        /// <param name="count">원하는 개수</param>
        public LootRequest(LootData loot, int count)
        {
            Loot = loot;
            Count = count;
            Gold = (double)loot.Price * count;
        }

        /// <summary>요청 개수 이상 가졌는지 반환한다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <returns>수락할 수 있으면 true</returns>
        public override bool CanAccept(PlayerProgress progress)
        {
            return progress.Loot.Get(Loot) >= Count;
        }

        /// <summary>전리품을 빼고 골드를 준다.</summary>
        /// <param name="context">창구가 넘겨주는 진행 데이터·연출 도구</param>
        /// <returns>끝나면 완료되는 작업</returns>
        public override UniTask Accept(CustomerContext context)
        {
            if (context.Progress.Loot.TrySpend(Loot, Count))
            {
                // 임시: 던지기 연출(LootThrowEffect)은 창구 작업 때 붙이고 골드도 닿을 때마다 나눠 준다
                context.Progress.Currency.Add(ECurrencyType.Gold, Gold);
            }
            return UniTask.CompletedTask;
        }
    }
}

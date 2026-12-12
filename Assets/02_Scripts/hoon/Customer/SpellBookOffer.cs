using Currencies;
using Cysharp.Threading.Tasks;
using GameEvents;
using Items;
using UnityEngine;

namespace Customer
{
    // 손님이 플레이어에게 마법서를 파는 요청, 판매가는 기본가 × 가격 배율
    public class SpellBookOffer : CustomerRequest
    {
        public SpellBookData Book { get; }
        public double Price { get; }

        public override string Text => $"{Book.DisplayName}을(를) 팔고 싶어요.\n<color=#FFD54A>{Price:N0}G</color>에 사실래요?";
        public override string AcceptLabel => "사기";
        public override string BlockedReason => "골드 부족";

        /// <summary>마법서와 가격 배율로 판매 요청을 만든다.</summary>
        /// <param name="book">팔 마법서</param>
        /// <param name="priceScale">기본가에 곱할 배율</param>
        public SpellBookOffer(SpellBookData book, double priceScale)
        {
            Book = book;
            Price = book.Price * priceScale;
        }

        /// <summary>골드가 판매가 이상인지 반환한다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <returns>수락할 수 있으면 true</returns>
        public override bool CanAccept(PlayerProgress progress)
        {
            return progress.Currency.Get(ECurrencyType.Gold) >= Price;
        }

        /// <summary>골드를 내고 카운터에 책을 만들어 플레이어 손에 들려 달라고 요청한다.</summary>
        /// <param name="context">창구가 넘겨주는 진행 데이터·연출 도구</param>
        /// <returns>끝나면 완료되는 작업</returns>
        public override UniTask Accept(CustomerContext context)
        {
            if (!context.Progress.Currency.TrySpend(ECurrencyType.Gold, Price))
            {
                return UniTask.CompletedTask;
            }
            GameObject book = Object.Instantiate(Book.Prefab, context.Counter.position, context.Counter.rotation);
            if (book.TryGetComponent(out PickableItem pickable))
            {
                pickable.Init(Book);
                Managers.Event.Publish(new HoldItemRequestedEvent { Item = pickable });
            }
            return UniTask.CompletedTask;
        }
    }
}

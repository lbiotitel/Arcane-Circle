using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 거래: 가방 전리품을 팔고 덱에서 뽑힌 카드를 사게 하고, 끝나면 성장형 부품을 키운 뒤 마차 손질로 넘긴다
    public class TradeState : State
    {
        private readonly RunContext context;

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public TradeState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>거래 창을 띄운다.</summary>
        public override void Enter()
        {
            context.ShopUI.Show(context.Shop, context.Wallet, context.Run.Backpack, context.Layout, context.Deck.Cards, HandleDone);
        }

        /// <summary>룬석이 하루만큼 자라고 손질로 넘긴다.</summary>
        private void HandleDone()
        {
            context.Layout.Grow();
            context.Machine.ChangeState<PrepState>();
        }
    }
}

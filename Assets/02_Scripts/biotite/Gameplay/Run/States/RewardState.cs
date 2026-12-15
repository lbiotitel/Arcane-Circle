using System.Collections.Generic;
using RunSystem;
using StateMachineSystem;
using WagonSystem;

namespace RunStates
{
    // 보상 페이즈: 한 화면에서 이긴 적의 부품 카드 1장을 고르고 화물을 가방에 정리하게 한 뒤, 길을 나아가 영주 도시 장사나 마차 손질로 넘긴다
    public class RewardState : State
    {
        private const int OPTION_COUNT = 3;   // 보여 줄 카드 수

        private readonly RunContext context;
        private readonly List<WagonPartData> options = new List<WagonPartData>();

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public RewardState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>카드 고르기와 짐칸에 맞춘 가방 정리를 함께 열고, 카드를 고르기 전에는 끝내지 못하게 한다.</summary>
        public override void Enter()
        {
            context.StopWorld();
            context.Deck.RollSpoils(context.Duel.EnemyLayout, context.Route.Enemy.Faction, OPTION_COUNT, options);
            context.Run.Backpack.SetUnlockedCount(context.BagSlots());
            context.BackpackUI.Show(context.Run);
            context.BackpackUI.BeginSorting(Finish);
            context.BackpackUI.SetFinishable(options.Count == 0);
            if (options.Count > 0) context.CardUI.Show(options, HandlePicked);
        }

        /// <summary>카드 창과 가방 창을 닫는다.</summary>
        public override void Exit()
        {
            context.CardUI.Hide();
            context.BackpackUI.Hide();
        }

        /// <summary>고른 카드를 창고와 덱에 넣고 정리를 끝낼 수 있게 한다.</summary>
        /// <param name="card">고른 카드</param>
        private void HandlePicked(WagonPartData card)
        {
            context.Layout.AddToStorage(card);
            context.Deck.Add(card);
            context.BackpackUI.SetFinishable(true);
        }

        /// <summary>정리가 끝나면(못 넣은 화물은 버려짐) 길을 나아가고 성장형 부품을 키운 뒤 도시 장사나 마차 손질로 넘긴다.</summary>
        private void Finish()
        {
            if (context.Route.AtCity)
            {
                context.Route.Advance();
                context.EnterRegion(false);
            }
            else context.Route.ClearEncounter();
            context.Layout.Grow();
            if (context.Route.AtCity) context.Machine.ChangeState<TradeState>();
            else context.Machine.ChangeState<PrepState>();
        }
    }
}

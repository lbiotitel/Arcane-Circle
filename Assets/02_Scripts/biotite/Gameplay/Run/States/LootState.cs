using RunSystem;
using StateMachineSystem;

namespace RunStates
{
    // 화물 정리: 뺏은 화물을 가방에 골라 담게 하고, 하루치 성장을 올린 뒤 상단을 다 꺾었으면 영주 도시 장사로, 아니면 마차 손질로 넘긴다
    public class LootState : State
    {
        private readonly RunContext context;

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public LootState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>화물이 있으면 짐칸에 맞춘 가방으로 정리 창을 열고, 없으면 바로 넘긴다.</summary>
        public override void Enter()
        {
            context.StopWorld();
            if (context.Run.RoomLoot.Counts.Count == 0)
            {
                HandleSorted();
                return;
            }
            context.Run.Backpack.SetUnlockedCount(context.BagSlots());
            context.BackpackUI.Show(context.Run);
            context.BackpackUI.BeginSorting(HandleSorted);
        }

        /// <summary>가방 창을 닫는다.</summary>
        public override void Exit()
        {
            context.BackpackUI.Hide();
        }

        /// <summary>정리가 끝나면(못 넣은 화물은 버려짐) 성장형 부품을 키우고 도시 장사나 마차 손질로 넘긴다.</summary>
        private void HandleSorted()
        {
            context.Layout.Grow();
            if (context.Route.AtCity) context.Machine.ChangeState<TradeState>();
            else context.Machine.ChangeState<PrepState>();
        }
    }
}

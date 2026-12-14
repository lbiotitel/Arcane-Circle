using RunSystem;
using StateMachineSystem;
using Stats;

namespace RunStates
{
    // 밤 야영: 세상을 멈추고 체력을 채운 뒤 짐 더미를 가방에 정리하게 하고, 끝나면 거래로 넘긴다
    public class NightState : State
    {
        private readonly RunContext context;

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public NightState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>쉬어 체력을 채우고 짐칸에 맞춘 가방으로 정리 창을 연다.</summary>
        public override void Enter()
        {
            context.StopWorld();
            context.WagonEntity.Stats.Increase(EStatType.Hp, context.WagonEntity.MaxHp * context.NightHeal);
            context.Run.Backpack.SetUnlockedCount(context.BagSlots());
            context.BackpackUI.Show(context.Run);
            context.BackpackUI.BeginSorting(HandleSorted);
        }

        /// <summary>가방 창을 닫는다.</summary>
        public override void Exit()
        {
            context.BackpackUI.Hide();
        }

        /// <summary>정리가 끝나면(못 넣은 짐은 버려짐) 거래로 넘긴다.</summary>
        private void HandleSorted()
        {
            context.Machine.ChangeState<TradeState>();
        }
    }
}

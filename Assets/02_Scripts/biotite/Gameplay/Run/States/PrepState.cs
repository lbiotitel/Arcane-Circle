using RunSystem;
using StateMachineSystem;
using WagonSystem;

namespace RunStates
{
    // 마차 손질: 세상을 멈추고 옆 패널을 뺀 뒤 카메라로 마차를 내려다보며 조립 창을 띄워 카드를 붙이게 하고, 출발을 누르면 낮이 된다
    public class PrepState : State
    {
        private readonly RunContext context;

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public PrepState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>세상을 멈추고 옆 패널을 빼고 내려다보는 시점으로 바꾼 뒤 첫날이면 계약 문구, 아니면 손질 문구로 준비 창을 띄운다.</summary>
        public override void Enter()
        {
            context.StopWorld();
            context.ScreenLayout.SetSidePanelShown(false);
            context.Camera.SetPrepView(true);
            context.UpgradeUI.gameObject.SetActive(true);
            string title = context.Day == 0 ? $"출발 준비 · {EquipmentText.FactionName(context.Faction)} 종족과 계약" : $"{context.Day + 1}일째 아침 · 마차 손질";
            RunnerRegion region = context.Route.Current;
            string land = region != null ? $" · 다음: {EquipmentText.FactionName(region.Faction)}의 땅" : string.Empty;
            context.PrepPanel.Show(title + land, "출발");
            context.PrepPanel.OnDepartClicked += Depart;
        }

        /// <summary>출발 구독을 풀고 준비 창을 닫은 뒤 옆 패널을 다시 넣고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            context.PrepPanel.OnDepartClicked -= Depart;
            context.PrepPanel.Hide();
            context.ScreenLayout.SetSidePanelShown(true);
            context.Camera.SetPrepView(false);
        }

        /// <summary>낮으로 넘긴다.</summary>
        private void Depart()
        {
            context.Machine.ChangeState<DayState>();
        }
    }
}

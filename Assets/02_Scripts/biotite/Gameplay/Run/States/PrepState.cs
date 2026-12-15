using System.Collections.Generic;
using Currencies;
using RunSystem;
using StateMachineSystem;
using WagonSystem;

namespace RunStates
{
    // 마차 손질: 세상을 멈추고 이번에 싸울 적 마차를 옆에 세운 뒤 카메라로 내려다보며 조립 창을 띄워 카드를 붙이게 하고(골드를 내면 같은 땅의 다른 적으로 바꾼다), 출발을 누르면 바로 대결한다 (영주 도시에서는 영주와)
    public class PrepState : State
    {
        private const int REROLL_ATTEMPTS = 8;   // 부품이 다른 적이 나올 때까지 다시 짜는 횟수

        private readonly RunContext context;
        private int rerolls;   // 이번 준비에서 적을 바꾼 횟수

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public PrepState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>상단이면 날을 넘기고, 예산만큼 짠 적 마차를 옆에 세운 뒤 내려다보는 시점으로 준비 창을 띄운다 (도시면 버튼이 영주 도전).</summary>
        public override void Enter()
        {
            bool atCity = context.Route.AtCity;
            if (!atCity) context.Day++;
            context.StopWorld();
            rerolls = 0;
            Raise(BuildEnemy());
            context.ScreenLayout.SetSidePanelShown(false);
            context.Camera.SetPrepView(true);
            context.PrepPanel.Show(atCity ? "영주에게 도전" : "출발");
            RefreshReroll();
            context.PrepPanel.OnDepartClicked += Depart;
            context.PrepPanel.OnRerollClicked += Reroll;
        }

        /// <summary>출발 구독을 풀고 준비 창을 닫은 뒤 옆 패널을 다시 넣고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            context.PrepPanel.OnDepartClicked -= Depart;
            context.PrepPanel.OnRerollClicked -= Reroll;
            context.PrepPanel.Hide();
            context.ScreenLayout.SetSidePanelShown(true);
            context.Camera.SetPrepView(false);
        }

        /// <summary>그 땅 종족의 적 마차를 그날 예산만큼 짠다.</summary>
        /// <returns>적 마차 조립 모델</returns>
        private WagonLayout BuildEnemy()
        {
            return context.EnemyBuilder.Build(context.Route.Current.Faction, context.Map.Budget(context.Day, context.Route.AtCity));
        }

        /// <summary>적 마차를 그날 세기로 옆에 세운다.</summary>
        /// <param name="enemy">적 마차 조립 모델</param>
        private void Raise(WagonLayout enemy)
        {
            context.Duel.Raise(enemy, context.Map.EnemyPower(context.Day));
        }

        /// <summary>골드를 내고 지금과 부품이 다른 적으로 바꾼다 (영주는 못 바꾼다).</summary>
        private void Reroll()
        {
            if (context.Route.AtCity || !context.Wallet.TrySpend(ECurrencyType.Gold, context.Map.RerollCost(rerolls))) return;
            rerolls++;
            HashSet<WagonPartData> before = PartsOf(context.Duel.EnemyLayout);
            WagonLayout enemy = BuildEnemy();
            for (int i = 0; i < REROLL_ATTEMPTS && before.SetEquals(PartsOf(enemy)); i++) enemy = BuildEnemy();
            Raise(enemy);
            RefreshReroll();
        }

        /// <summary>적 바꾸기 버튼에 값과 가진 골드를 쓰고, 영주면 숨긴다.</summary>
        private void RefreshReroll()
        {
            double cost = context.Map.RerollCost(rerolls);
            double gold = context.Wallet.Get(ECurrencyType.Gold);
            context.PrepPanel.SetReroll(!context.Route.AtCity, $"다른 적 찾기 · {cost:0}골드 (보유 {gold:0})", gold >= cost);
        }

        /// <summary>마차에 달린 부품 종류를 모은다.</summary>
        /// <param name="layout">조립 모델</param>
        /// <returns>부품 종류</returns>
        private static HashSet<WagonPartData> PartsOf(WagonLayout layout)
        {
            HashSet<WagonPartData> parts = new HashSet<WagonPartData>();
            foreach (PlacedPart part in layout.Placed) if (part.Data.Kind != EWagonPartKind.Plank) parts.Add(part.Data);
            return parts;
        }

        /// <summary>대결로 넘긴다.</summary>
        private void Depart()
        {
            context.Machine.ChangeState<DuelState>();
        }
    }
}

using System.Collections.Generic;
using Currencies;
using RunSystem;
using StateMachineSystem;
using WagonSystem;

namespace RunStates
{
    // 마차 손질: 세상을 멈추고 이번에 싸울 적 마차를 왼쪽 화면 밖에 세운 뒤 조립 창을 띄워 카드를 붙이게 하고, 화살표로 적 마차를 보러 가며(그때 골드를 내면 다른 적으로 바꾼다), 출발을 누르면 바로 대결한다 (영주 도시에서는 영주와)
    public class PrepState : State
    {
        private const int REROLL_ATTEMPTS = 8;   // 부품이 다른 적이 나올 때까지 다시 짜는 횟수

        private readonly RunContext context;
        private int rerolls;   // 이번 준비에서 적을 바꾼 횟수
        private bool enemyView;   // 적 마차를 보는 중인지

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public PrepState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>상단이면 날을 넘기고, 예산만큼 짠 적 마차를 옆에 세운 뒤 내려다보는 시점으로 준비 창과 지난 대결의 준 피해를 띄운다 (도시면 버튼이 영주 도전).</summary>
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
            context.ResultUI.Show(context.Duel.Tally);
            SetEnemyView(false);
            context.PrepPanel.OnDepartClicked += Depart;
            context.PrepPanel.OnRerollClicked += Reroll;
            context.PrepPanel.OnViewClicked += ToggleView;
        }

        /// <summary>출발 구독을 풀고 준비 창을 닫은 뒤 달리기 시점으로 돌린다 (옆 패널은 대결이 끝나면 돌아온다).</summary>
        public override void Exit()
        {
            context.PrepPanel.OnDepartClicked -= Depart;
            context.PrepPanel.OnRerollClicked -= Reroll;
            context.PrepPanel.OnViewClicked -= ToggleView;
            context.PrepPanel.Hide();
            context.Camera.SetPrepView(false);
        }

        /// <summary>싸울 종족을 고르고 그 종족의 적 마차를 그날 예산만큼 짠다.</summary>
        /// <returns>적 마차 조립 모델</returns>
        private WagonLayout BuildEnemy()
        {
            context.Route.PickEnemy();
            return context.EnemyBuilder.Build(context.Route.Enemy.Faction, context.Map.Budget(context.Day, context.Route.AtCity));
        }

        /// <summary>내 마차와 적 마차 중 보는 쪽을 바꾼다.</summary>
        private void ToggleView()
        {
            SetEnemyView(!enemyView);
        }

        /// <summary>카메라와 창을 내 마차나 적 마차 쪽으로 맞춘다.</summary>
        /// <param name="on">적 마차를 볼지</param>
        private void SetEnemyView(bool on)
        {
            enemyView = on;
            context.Camera.SetPrepShift(on ? -context.Duel.PrepDistance : 0f);
            context.PrepPanel.SetEnemyView(on);
            RefreshReroll();
        }

        /// <summary>적 마차를 그날 세기로 왼쪽에 세우고 살펴보기 창에 알린다.</summary>
        /// <param name="enemy">적 마차 조립 모델</param>
        private void Raise(WagonLayout enemy)
        {
            context.Duel.Raise(enemy, context.Map.EnemyPower(context.Day), context.FortressOf(context.Route.Enemy.Faction));
            context.PrepPanel.BindEnemy(enemy, context.Duel.EnemyWagon);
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

        /// <summary>적 바꾸기 버튼에 값과 가진 골드를 쓰고, 내 마차를 보는 중이거나 영주면 숨긴다.</summary>
        private void RefreshReroll()
        {
            double cost = context.Map.RerollCost(rerolls);
            double gold = context.Wallet.Get(ECurrencyType.Gold);
            context.PrepPanel.SetReroll(enemyView && !context.Route.AtCity, $"다른 적 찾기 · {cost:0}골드 (보유 {gold:0})", gold >= cost);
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

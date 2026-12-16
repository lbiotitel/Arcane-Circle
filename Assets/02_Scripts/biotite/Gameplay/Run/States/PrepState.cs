using Currencies;
using RunSystem;
using StateMachineSystem;
using UnityEngine;
using WagonSystem;

namespace RunStates
{
    // 준비: 몸통을 흔들지 않고 걸으며 상점과 조립 창을 띄워 기물을 사서 붙이게 하고, 매칭을 누르면 상대를 찾아 오른쪽 화면 밖에 세운 뒤 대결로 넘긴다
    public class PrepState : State
    {
        private readonly RunContext context;

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public PrepState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>다음 판으로 넘겨 골드를 주고 마차를 고친 뒤, 내려다보는 시점으로 상점·준비 창과 지난 대결의 준 피해를 띄운다.</summary>
        public override void Enter()
        {
            context.Record.NextRound();
            context.Wallet.Add(ECurrencyType.Gold, context.Map.Gold(context.Record.Round) + context.PartGold);
            context.Duel.Clear();
            context.WagonEntity.Refill();
            context.Wagon.SetSteady(true);
            context.Wagon.SetSeated(false);
            context.Treadmill.Speed = context.WalkSpeed();
            context.PlayerHUD.SetBattleVisible(false);
            context.InfoUI.Show(context.FactionOf(context.Faction), context.Wagon, context.WagonEntity, context.Layout, context.Wallet);
            context.RecordUI.Show(context.Record);
            context.Camera.SetPrepView(true);
            context.PrepPanel.Show("매칭");
            context.Shop.Roll(context.Record.Round);
            context.ShopUI.Show(context.Shop);
            context.ResultUI.Show(context.Duel.Tally);
            context.PrepPanel.OnDepartClicked += FindEnemy;
        }

        /// <summary>구독을 풀고 준비 창과 정보 판을 닫은 뒤 체력 막대를 켜고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            context.PrepPanel.OnDepartClicked -= FindEnemy;
            context.PrepPanel.Hide();
            context.InfoUI.Hide();
            context.RecordUI.Hide();
            context.PlayerHUD.SetBattleVisible(true);
            context.Wagon.SetSteady(false);
            context.Camera.SetPrepView(false);
        }

        /// <summary>이번 판에 맞는 상대를 찾는다.</summary>
        private void FindEnemy()
        {
            context.Matcher.Find(context.Record.Round, HandleFound);
        }

        /// <summary>찾은 배치를 적 마차로 세우고 (저장된 왼쪽 열이 우리 쪽이다), 배경을 그 종족의 땅으로 바꾸며 대결로 넘긴다.</summary>
        /// <param name="enemy">찾은 배치, 없으면 null</param>
        private void HandleFound(WagonSnapshot enemy)
        {
            if (enemy == null)
            {
                Debug.LogError("뽑을 적 배치가 없습니다. Enemy Wagon Editor에서 배치를 만들어 주세요.");
                return;
            }
            WagonLayout layout = context.WagonData.CreateLayout();
            int lost = enemy.Restore(layout, context.Pieces);
            if (lost > 0) Debug.LogWarning($"적 배치 '{enemy.Name}'에서 기물 {lost}개를 놓지 못했습니다.");
            context.Scenery.SetTheme(context.Map.ThemeOf(enemy.Faction), false);
            context.Duel.Raise(layout, context.FactionOf(enemy.Faction));
            context.Machine.ChangeState<DuelState>();
        }
    }
}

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
        private const float MIN_SEARCH = 2f;    // 바로 잡혀도 찾는 중을 보여 줄 최소 시간 (초)
        private const float START_DELAY = 4f;   // 매칭 완료를 보여 준 뒤 대결을 시작할 때까지 (초)

        private int request;          // 찾기 요청 번호, 취소하거나 상태를 나가면 늘려 늦게 온 결과를 버린다
        private bool searching;       // 상대를 찾는 중인지
        private float searchTimer;    // 찾기 시작한 뒤 지난 시간
        private WagonSnapshot pending;  // 찾았지만 최소 시간이 안 돼 아직 보여 주지 않은 상대
        private float startTimer;     // 매칭 완료 뒤 남은 시간, 0이면 기다리지 않음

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
            context.Wagon.Animation.SetSteady(true);
            context.Wagon.Animation.SetSeated(false);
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
            context.MatchUI.OnCancelClicked += CancelSearch;
        }

        /// <summary>찾은 상대를 최소 시간 뒤에 보여 주고, 매칭 완료 시간이 다 되면 대결로 넘긴다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            if (searching)
            {
                searchTimer += deltaTime;
                if (pending != null && searchTimer >= MIN_SEARCH) Present(pending);
                return;
            }
            if (startTimer <= 0f) return;
            startTimer -= deltaTime;
            if (startTimer > 0f) return;
            context.MatchUI.Hide();
            context.Machine.ChangeState<DuelState>();
        }

        /// <summary>구독을 풀고 준비 창과 정보 판을 닫은 뒤 체력 막대를 켜고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            request++;
            searching = false;
            pending = null;
            startTimer = 0f;
            context.MatchUI.Hide();
            context.PrepPanel.OnDepartClicked -= FindEnemy;
            context.MatchUI.OnCancelClicked -= CancelSearch;
            context.PrepPanel.Hide();
            context.InfoUI.Hide();
            context.RecordUI.Hide();
            context.PlayerHUD.SetBattleVisible(true);
            context.Wagon.Animation.SetSteady(false);
            context.Camera.SetPrepView(false);
        }

        /// <summary>찾는 중을 띄우고 내 배치를 올리며 이번 판에 맞는 상대를 찾는다.</summary>
        private void FindEnemy()
        {
            if (searching || startTimer > 0f) return;
            searching = true;
            searchTimer = 0f;
            pending = null;
            int current = ++request;
            context.PrepPanel.SetSearching(true);
            context.MatchUI.ShowSearching();
            WagonSnapshot mine = new WagonSnapshot { Name = context.PlayerName, Faction = context.Faction, Round = context.Record.Round };
            mine.Capture(context.Layout);
            context.Matcher.Find(mine, context.Record.Trophies, enemy => { if (current == request) HandleFound(enemy); });
        }

        /// <summary>찾는 중이면 찾기를 그만두고 준비 화면으로 돌아간다.</summary>
        private void CancelSearch()
        {
            if (!searching) return;
            request++;
            searching = false;
            pending = null;
            context.MatchUI.Hide();
            context.PrepPanel.SetSearching(false);
        }

        /// <summary>찾은 상대를 맡아 두거나, 없으면 찾기를 그만둔다.</summary>
        /// <param name="enemy">찾은 배치, 없으면 null</param>
        private void HandleFound(WagonSnapshot enemy)
        {
            if (!searching) return;
            if (enemy != null)
            {
                pending = enemy;
                return;
            }
            searching = false;
            context.PrepPanel.SetSearching(false);
            context.MatchUI.Hide();
            Debug.LogError("뽑을 적 배치가 없습니다. Enemy Wagon Editor에서 배치를 만들어 주세요.");
        }

        /// <summary>상대 요새를 화면 밖에 세우고 배경을 그 종족의 땅으로 바꾼 뒤, 두 요새를 매칭 완료로 보여 준다 (이때부터 취소할 수 없다).</summary>
        /// <param name="enemy">찾은 배치</param>
        private void Present(WagonSnapshot enemy)
        {
            searching = false;
            pending = null;
            WagonLayout layout = context.WagonData.CreateLayout();
            int lost = enemy.Restore(layout, context.Pieces);
            if (lost > 0) Debug.LogWarning($"적 배치 '{enemy.Name}'에서 기물 {lost}개를 놓지 못했습니다.");
            context.Scenery.SetTheme(context.Map.ThemeOf(enemy.Faction), false);
            FactionData enemyFaction = context.FactionOf(enemy.Faction);
            context.Duel.Raise(layout, enemyFaction);
            context.MatchUI.ShowFound(context.PlayerName, context.FactionOf(context.Faction), context.Wagon, enemy.Name, enemyFaction, context.Duel.EnemyWagon);
            startTimer = START_DELAY;
        }
    }
}

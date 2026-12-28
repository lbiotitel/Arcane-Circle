using System.Threading;
using Currencies;
using Cysharp.Threading.Tasks;
using RunSystem;
using StateMachineSystem;
using UISystem;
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

        private CancellationTokenSource matching;   // 매칭 진행, 찾는 중이 아니면 null
        private MatchmakingUI matchmakingUI;        // 떠 있는 매칭 팝업, 없으면 null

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
            context.WagonController.Refill();
            context.WagonController.Animation.SetSteady(true);
            context.WagonController.Animation.SetSeated(false);
            context.Treadmill.Speed = context.WalkSpeed();
            context.PlayerHUD.SetBattleVisible(false);
            context.InfoUI.Show(context.FactionOf(context.Faction), context.WagonController, context.Wagon, context.Layout, context.Wallet, context.Record);
            context.Camera.SetPrepView(true);
            context.PrepPanel.Show("매칭");
            context.Shop.Roll(context.Record.Round);
            context.ShopUI.Show(context.Shop);
            context.ResultUI.Show(context.Duel.Tally);
            context.PrepPanel.OnDepartClicked += StartMatch;
        }

        /// <summary>구독을 풀고 준비 창과 정보 판을 닫은 뒤 체력 막대를 켜고 달리기 시점으로 돌린다.</summary>
        public override void Exit()
        {
            StopMatch();
            CloseMatchUI();
            context.PrepPanel.OnDepartClicked -= StartMatch;
            context.PrepPanel.Hide();
            context.InfoUI.Hide();
            context.PlayerHUD.SetBattleVisible(true);
            context.WagonController.Animation.SetSteady(false);
            context.Camera.SetPrepView(false);
        }

        /// <summary>매칭을 시작한다 (이미 하는 중이면 무시한다).</summary>
        private void StartMatch()
        {
            if (matching != null) return;
            matching = CancellationTokenSource.CreateLinkedTokenSource(context.WagonController.destroyCancellationToken);
            MatchAsync(matching.Token).Forget();
        }

        /// <summary>매칭을 멈춘다, 늦게 온 결과는 버려진다.</summary>
        private void StopMatch()
        {
            matching?.Cancel();
            matching?.Dispose();
            matching = null;
        }

        /// <summary>찾기를 그만두고 준비 화면으로 돌아간다 (취소 버튼은 찾는 중에만 눌린다).</summary>
        private void CancelSearch()
        {
            StopMatch();
            CloseMatchUI();
            context.PrepPanel.SetSearching(false);
        }

        /// <summary>매칭 팝업을 열어 찾는 중을 보이고 취소를 구독한다.</summary>
        private void OpenMatchUI()
        {
            matchmakingUI = Managers.UI.Popup.Open<MatchmakingUI>();
            matchmakingUI.OnCancelClicked += CancelSearch;
            matchmakingUI.ShowSearching();
        }

        /// <summary>떠 있는 매칭 팝업을 닫는다.</summary>
        private void CloseMatchUI()
        {
            if (matchmakingUI == null) return;
            matchmakingUI.OnCancelClicked -= CancelSearch;
            Managers.UI.Popup.Close(matchmakingUI);
            matchmakingUI = null;
        }

        /// <summary>상대를 찾아 보여 주고 잠시 뒤 대결로 넘긴다.</summary>
        /// <param name="token">매칭을 멈출 토큰</param>
        private async UniTaskVoid MatchAsync(CancellationToken token)
        {
            context.PrepPanel.SetSearching(true);
            OpenMatchUI();
            UniTask shortest = WaitAsync(MIN_SEARCH, token);   // 찾기와 함께 흐른다
            WagonSnapshot enemy = await FindAsync(token);
            await shortest;
            if (enemy == null)
            {
                CancelSearch();
                Debug.LogError("뽑을 적 배치가 없습니다. Enemy Wagon Editor에서 배치를 만들어 주세요.");
                return;
            }
            Present(enemy);
            await WaitAsync(START_DELAY, token);
            context.Machine.ChangeState<DuelState>();
        }

        /// <summary>내 배치를 올리고 이번 판에 맞는 상대를 찾는다.</summary>
        /// <param name="token">찾기를 멈출 토큰</param>
        /// <returns>찾은 배치, 없으면 null</returns>
        private UniTask<WagonSnapshot> FindAsync(CancellationToken token)
        {
            WagonSnapshot mine = new WagonSnapshot { Name = context.PlayerName, Faction = context.Faction, Round = context.Record.Round };
            mine.Capture(context.Layout);
            UniTaskCompletionSource<WagonSnapshot> found = new UniTaskCompletionSource<WagonSnapshot>();
            context.Matcher.Find(mine, context.Record.Trophies, enemy => found.TrySetResult(enemy));
            return found.Task.AttachExternalCancellation(token);
        }

        /// <summary>게임 시간으로 기다린다.</summary>
        /// <param name="seconds">기다릴 시간 (초)</param>
        /// <param name="token">기다림을 멈출 토큰</param>
        /// <returns>그 시간이 지나면 끝나는 작업</returns>
        private static UniTask WaitAsync(float seconds, CancellationToken token)
        {
            return UniTask.Delay(System.TimeSpan.FromSeconds(seconds), cancellationToken: token);
        }

        /// <summary>상대 요새를 화면 밖에 세우고 배경을 그 종족의 땅으로 바꾼 뒤, 두 요새를 매칭 완료로 보여 준다 (이때부터 취소할 수 없다).</summary>
        /// <param name="enemy">찾은 배치</param>
        private void Present(WagonSnapshot enemy)
        {
            WagonLayout layout = context.WagonData.CreateLayout(context.Layout.EffectBank);
            int lost = enemy.Restore(layout, context.Pieces);
            if (lost > 0) Debug.LogWarning($"적 배치 '{enemy.Name}'에서 기물 {lost}개를 놓지 못했습니다.");
            context.Scenery.SetTheme(context.Map.ThemeOf(enemy.Faction), false);
            FactionData enemyFaction = context.FactionOf(enemy.Faction);
            context.Duel.Raise(layout, enemyFaction);
            matchmakingUI.ShowFound(context.PlayerName, context.FactionOf(context.Faction), context.WagonController, enemy.Name, enemyFaction, context.Duel.EnemyWagonController);
        }
    }
}

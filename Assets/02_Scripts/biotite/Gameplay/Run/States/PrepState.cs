using System.Threading;
using Currencies;
using Cysharp.Threading.Tasks;
using RunSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;
using CastleSystem;

namespace RunStates
{
    // 준비: 상점과 조립 창을 띄워 기물을 사서 성을 짓게 하고, 매칭을 누르면 상대를 찾아 맞은편에 세운 뒤 대결로 넘긴다
    public class PrepState : State
    {
        protected readonly RunContext context;
        private const int LAND_GAP = 3;         // 땅이 넓어지는 판 간격
        private const int LAST_LAND_ROUND = 9;  // 땅이 3×3에서 9×9까지 다 넓어지는 판
        private const float MIN_SEARCH = 2f;    // 바로 잡혀도 찾는 중을 보여 줄 최소 시간 (초)
        private const float START_DELAY = 4f;   // 매칭 완료를 보여 준 뒤 대결을 시작할 때까지 (초)

        private CancellationTokenSource matching;   // 매칭 진행, 찾는 중이 아니면 null
        private MatchmakingUI matchmakingUI;        // 떠 있는 매칭 팝업, 없으면 null
        protected virtual bool IsCancellable => true;   // 찾는 중에 취소하고 준비로 돌아올 수 있는지

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public PrepState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>준비 배경음을 틀고 다음 판으로 넘겨 골드를 주고 땅을 넓히고(저장한 준비를 이어하면 주지 않는다) 성을 고친 뒤, 내려다보는 시점으로 상점·준비 창과 지난 대결의 준 피해를 띄운다.</summary>
        public override void Enter()
        {
            Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_PREP);
            bool isResumed = context.Saver.TakeResumed();
            if (!isResumed) StartRound();
            context.Duel.Clear();
            context.CastleController.Refill();
            context.PlayerHUD.SetBattleVisible(false);
            context.InfoUI.Show(context.FactionOf(context.Faction), context.Layout, context.Wallet, context.Record);
            context.Camera.SetPrepView();
            context.PrepPanel.Show("매칭");
            if (!isResumed) context.Shop.Roll(context.Record.Round);
            context.ShopUI.Show(context.Shop);
            context.ResultUI.Show(context.Duel.Tally);
            context.PrepPanel.OnDepartClicked += StartMatch;
            context.Saver.BeginPrep();
        }

        /// <summary>다음 판으로 넘기고 골드를 주고, 땅이 넓어지는 판이면 넓힌다.</summary>
        private void StartRound()
        {
            context.Record.NextRound();
            context.Wallet.Add(ECurrencyType.Gold, context.Map.Gold(context.Record.Round) + context.PartGold);
            if (IsLandRound(context.Record.Round)) context.Layout.GrowLand();
        }

        /// <summary>준비를 시작할 때 땅이 상하좌우로 한 줄씩 넓어지는 판인지 본다.</summary>
        /// <param name="round">판 번호 (1부터)</param>
        /// <returns>넓어지는지</returns>
        public static bool IsLandRound(int round)
        {
            return round % LAND_GAP == 0 && round <= LAST_LAND_ROUND;
        }

        /// <summary>구독을 풀고 준비 창과 정보 판을 닫은 뒤 대결 화면 묶음을 켠다.</summary>
        public override void Exit()
        {
            StopMatch();
            CloseMatchUI();
            context.PrepPanel.OnDepartClicked -= StartMatch;
            context.PrepPanel.Hide();
            context.InfoUI.Hide();
            context.PlayerHUD.SetBattleVisible(true);
        }

        /// <summary>매칭을 시작한다 (이미 하는 중이면 무시한다).</summary>
        protected virtual void StartMatch()
        {
            if (matching != null) return;
            matching = CancellationTokenSource.CreateLinkedTokenSource(context.CastleController.destroyCancellationToken);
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

        /// <summary>매칭 팝업을 열고 취소를 구독한다.</summary>
        private void OpenMatchUI()
        {
            matchmakingUI = Managers.UI.Popup.Open<MatchmakingUI>();
            matchmakingUI.OnCancelClicked += CancelSearch;
        }

        /// <summary>떠 있는 매칭 팝업을 닫는다.</summary>
        private void CloseMatchUI()
        {
            if (matchmakingUI == null) return;
            matchmakingUI.OnCancelClicked -= CancelSearch;
            Managers.UI.Popup.Close(matchmakingUI);
            matchmakingUI = null;
        }

        /// <summary>상대를 찾아(대결 중에 나갔던 판이면 같은 상대를) 대결로 넘긴다.</summary>
        /// <param name="token">매칭을 멈출 토큰</param>
        private async UniTaskVoid MatchAsync(CancellationToken token)
        {
            context.PrepPanel.SetSearching(true);
            OpenMatchUI();
            matchmakingUI.ShowSearching(IsCancellable);
            UniTask shortest = WaitAsync(MIN_SEARCH, token);   // 찾기와 함께 흐른다
            CastleSnapshot enemy = context.Saver.Opponent ?? await FindAsync(token);
            await shortest;
            if (enemy == null)
            {
                CancelSearch();
                Debug.LogError("뽑을 적 배치가 없습니다. Enemy Castle Editor에서 배치를 만들어 주세요.");
                return;
            }
            await FightAsync(enemy, START_DELAY, token);
        }

        /// <summary>상대를 보여 주고 잠시 뒤 대결로 넘긴다.</summary>
        /// <param name="enemy">상대 배치</param>
        /// <param name="seconds">상대를 보여 줄 시간 (초)</param>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        protected async UniTask FightAsync(CastleSnapshot enemy, float seconds, CancellationToken token)
        {
            context.Saver.BeginDuel(enemy);
            if (matchmakingUI == null) OpenMatchUI();
            Present(enemy);
            await WaitAsync(seconds, token);
            context.Machine.ChangeState<DuelState>();
        }

        /// <summary>내 배치를 올리고 이번 판에 맞는 상대를 찾는다.</summary>
        /// <param name="token">찾기를 멈출 토큰</param>
        /// <returns>찾은 배치, 없으면 null</returns>
        protected virtual UniTask<CastleSnapshot> FindAsync(CancellationToken token)
        {
            CastleSnapshot mine = new CastleSnapshot { Name = context.PlayerName, Faction = context.Faction, Round = context.Record.Round };
            mine.Capture(context.Layout);
            UniTaskCompletionSource<CastleSnapshot> found = new UniTaskCompletionSource<CastleSnapshot>();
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

        /// <summary>상대 성을 화면 밖 맞은편에 세우고, 준비 배경음을 끄고 뿔나팔을 불며 두 성을 매칭 완료로 보여 준다 (이때부터 취소할 수 없다).</summary>
        /// <param name="enemy">찾은 배치</param>
        private void Present(CastleSnapshot enemy)
        {
            CastleLayout layout = context.CastleData.CreateLayout(context.Layout.EffectBank);
            int lost = enemy.Restore(layout, context.Pieces);
            if (lost > 0) Debug.LogWarning($"적 배치 '{enemy.Name}'에서 기물 {lost}개를 놓지 못했습니다.");
            FactionData enemyFaction = context.FactionOf(enemy.Faction);
            context.Duel.Raise(layout, enemyFaction, context.Record.Round);
            Managers.Audio.StopBgm();
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_WAR_HORN);
            matchmakingUI.ShowFound(context.PlayerName, context.FactionOf(context.Faction), context.CastleController, enemy.Name, enemyFaction, context.Duel.EnemyCastleController);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using CastleSystem;
using Currencies;
using Cysharp.Threading.Tasks;
using RunStates;
using RunSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;

namespace OnlineSystem
{
    // 온라인 상태들이 함께 쓰는 진행: 상태를 나가면 멈추는 흐름, 초 세기, 방장이 연 단계로 넘어가기
    public class OnlineFlow
    {
        private readonly RunContext context;
        private readonly OnlineLobby lobby;
        private CancellationTokenSource source;

        /// <summary>판 묶음과 방을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        public OnlineFlow(RunContext context, OnlineLobby lobby)
        {
            this.context = context;
            this.lobby = lobby;
        }

        /// <summary>흐름을 시작한다.</summary>
        /// <param name="run">돌릴 일</param>
        public void Start(Func<CancellationToken, UniTask> run)
        {
            source = CancellationTokenSource.CreateLinkedTokenSource(context.CastleController.destroyCancellationToken);
            run(source.Token).Forget();
        }

        /// <summary>흐름을 멈춘다.</summary>
        public void Stop()
        {
            source.Cancel();
            source.Dispose();
        }

        /// <summary>조건이 되거나 시간이 다 될 때까지 초를 보여 주며 기다린다 (멈춤 메뉴와 상관없이 흐른다).</summary>
        /// <param name="seconds">시간 (초)</param>
        /// <param name="isDone">끝낼 조건</param>
        /// <param name="show">남은 초를 보일 곳</param>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        public static async UniTask CountAsync(float seconds, Func<bool> isDone, Action<float> show, CancellationToken token)
        {
            for (float left = seconds; left > 0f && !isDone(); left -= Time.unscaledDeltaTime)
            {
                show(left);
                await UniTask.Yield(token);
            }
        }

        /// <summary>방장이 다른 단계를 열 때까지 기다렸다가 그 단계의 상태로 넘긴다.</summary>
        /// <param name="current">지금 단계</param>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        public async UniTask LeaveAsync(EOnlinePhase current, CancellationToken token)
        {
            await UniTask.WaitUntil(() => lobby.Phase != current, cancellationToken: token);
            if (lobby.Phase == EOnlinePhase.Edict) context.Machine.ChangeState<EdictState>();
            else if (lobby.Phase == EOnlinePhase.Market) context.Machine.ChangeState<MarketState>();
            else context.Machine.ChangeState<PrepState>();
        }

        /// <summary>지난 적 성을 치우고 준비 시점으로 되돌린다.</summary>
        public void ClearStage()
        {
            Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_PREP);
            context.Duel.Clear();
            context.Camera.SetPrepView();
            context.PrepPanel.Hide();
            context.PlayerHUD.SetBattleVisible(false);
        }
    }

    // 온라인 칙령: 고른 것을 내고 모두 고를 때까지 기다린다 (타임라인이 알아보게 기존 상태를 물려받는다)
    public class OnlineEdictState : EdictState
    {
        private const float PICK_SECONDS = 20f;   // 고르는 시간 (초), 넘기면 첫째를 고른다

        private readonly OnlineLobby lobby;
        private readonly EdictUI edictUI;
        private readonly OnlineLobbyUI lobbyUI;
        private readonly OnlineFlow flow;
        private int picked;   // 고른 후보 번호, 아직이면 -1

        /// <summary>판 묶음과 방, 화면을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="schedule">기존 상태가 요구하는 일정용 방</param>
        /// <param name="lobby">방</param>
        /// <param name="edictUI">칙령 화면</param>
        /// <param name="lobbyUI">방 화면</param>
        public OnlineEdictState(RunContext context, Lobby schedule, OnlineLobby lobby, EdictUI edictUI, OnlineLobbyUI lobbyUI) : base(context, schedule, edictUI)
        {
            this.lobby = lobby;
            this.edictUI = edictUI;
            this.lobbyUI = lobbyUI;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>후보를 띄운다.</summary>
        public override void Enter()
        {
            flow.ClearStage();
            picked = -1;
            edictUI.OnPicked += HandlePicked;
            flow.Start(RunAsync);
        }

        /// <summary>화면을 닫는다.</summary>
        public override void Exit()
        {
            flow.Stop();
            edictUI.OnPicked -= HandlePicked;
            edictUI.Hide();
            lobbyUI.ShowStatus(string.Empty);
        }

        /// <summary>고를 때까지 기다려 내고, 모두 고르면 넘어간다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            List<EdictData> choices = lobby.DrawEdicts(lobby.Player);
            edictUI.Show(choices);
            await OnlineFlow.CountAsync(PICK_SECONDS, () => picked >= 0, edictUI.ShowTime, token);
            int index = Mathf.Max(0, picked);
            lobby.PickEdict(choices[index]);
            await edictUI.SealAsync(index, token);
            edictUI.Hide();
            lobbyUI.ShowStatus("다른 사람이 칙령을 고르는 중");
            await flow.LeaveAsync(EOnlinePhase.Edict, token);
        }

        /// <summary>누른 후보를 적는다.</summary>
        /// <param name="index">후보 번호</param>
        private void HandlePicked(int index)
        {
            picked = index;
        }
    }

    // 온라인 공동 시장: 내 차례에 고른 칸을 내고, 방장이 확정한 것을 모두 같이 본다
    public class OnlineMarketState : MarketState
    {
        private const float PICK_SECONDS = 12f;   // 내가 고르는 시간 (초), 넘기면 가장 비싼 것을 고른다

        private readonly OnlineLobby lobby;
        private readonly MarketUI marketUI;
        private readonly OnlineFlow flow;

        /// <summary>판 묶음과 방, 화면을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="schedule">기존 상태가 요구하는 일정용 방</param>
        /// <param name="lobby">방</param>
        /// <param name="marketUI">시장 화면</param>
        public OnlineMarketState(RunContext context, Lobby schedule, OnlineLobby lobby, MarketUI marketUI) : base(context, schedule, marketUI)
        {
            this.lobby = lobby;
            this.marketUI = marketUI;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>시장을 띄운다.</summary>
        public override void Enter()
        {
            flow.ClearStage();
            marketUI.OnPicked += HandlePicked;
            marketUI.Show(lobby.Market, lobby.Player);
            flow.Start(RunAsync);
        }

        /// <summary>시장을 닫는다.</summary>
        public override void Exit()
        {
            flow.Stop();
            marketUI.OnPicked -= HandlePicked;
            marketUI.Hide();
        }

        /// <summary>내 차례가 오면 시간을 재고, 시장이 끝나면 넘어간다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            Market market = lobby.Market;
            await UniTask.WaitUntil(() => market.Current == lobby.Player || market.Current == null, cancellationToken: token);
            await OnlineFlow.CountAsync(PICK_SECONDS, () => market.Current != lobby.Player, marketUI.ShowTime, token);
            if (market.Current == lobby.Player) lobby.PickMarket(lobby.FindBestOffer());
            await flow.LeaveAsync(EOnlinePhase.Market, token);
        }

        /// <summary>내 차례면 누른 칸을 낸다.</summary>
        /// <param name="index">칸 번호</param>
        private void HandlePicked(int index)
        {
            if (lobby.Market.Current != lobby.Player || lobby.Market.TakerOf(index) != null) return;
            lobby.PickMarket(index);
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
        }
    }

    // 온라인 준비: 준비를 누르거나 시간이 다 되면 배치를 내고, 모두 내면 바로 상대를 받아 싸운다
    public class OnlinePrepState : PrepState
    {
        private const float VS_SECONDS = 1.5f;   // 상대를 보여 주는 시간 (초)
        private bool isReady;      // 배치를 내고 기다리는 중인지

        private const float SHARE_SECONDS = 1f;   // 짓는 모습을 보내는 가장 짧은 간격 (초)
        private bool isShared;     // 지금 모습을 이미 보냈는지
        private float shareLeft;   // 다시 보낼 수 있을 때까지 (초)

        private readonly OnlineLobby lobby;
        private readonly OnlineLobbyUI lobbyUI;
        private readonly OnlineFlow flow;
        private readonly Spectator spectator;
        private readonly float prepSeconds;

        /// <summary>판 묶음과 방, 준비 시간을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="lobbyUI">방 화면</param>
        /// <param name="spectator">구경</param>
        /// <param name="prepSeconds">준비 시간 (초)</param>
        public OnlinePrepState(RunContext context, OnlineLobby lobby, OnlineLobbyUI lobbyUI, Spectator spectator, float prepSeconds) : base(context)
        {
            this.lobby = lobby;
            this.lobbyUI = lobbyUI;
            this.spectator = spectator;
            this.prepSeconds = prepSeconds;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>준비 화면을 띄우고 남은 시간을 세기 시작한다.</summary>
        public override void Enter()
        {
            base.Enter();
            isReady = false;
            isShared = false;
            shareLeft = 0f;
            DrawButton();
            context.Layout.OnChanged += MarkChanged;
            context.Wallet.OnCurrencyChanged += HandleCurrencyChanged;
            spectator.OpenCastles();
            flow.Start(RunAsync);
        }

        /// <summary>시간 세기를 멈추고 준비 화면을 닫는다.</summary>
        public override void Exit()
        {
            flow.Stop();
            spectator.Close();
            context.Layout.OnChanged -= MarkChanged;
            context.Wallet.OnCurrencyChanged -= HandleCurrencyChanged;
            lobbyUI.ShowStatus(string.Empty);
            base.Exit();
        }

        /// <summary>모두 준비하거나 시간이 다 되면 상대를 받아 싸운다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            await OnlineFlow.CountAsync(prepSeconds, () => lobby.OpponentCastle != null, TickPrep, token);
            spectator.Close();   // 상대는 내 화면에서 본다
            lobbyUI.ShowStatus(string.Empty);
            while (lobby.OpponentCastle == null)
            {
                SetReady(true);   // 시간이 다 된 뒤 바뀌어도 다시 낸다
                await UniTask.Yield(token);
            }
            await FightAsync(lobby.OpponentCastle, VS_SECONDS, token);
        }

        /// <summary>준비 버튼을 누르면 준비를 켜고 끈다.</summary>
        protected override void StartMatch()
        {
            SetReady(!isReady);
        }

        /// <summary>준비를 켜면 배치를 내고 끄면 거둔다 (그대로거나 상대가 정해졌으면 무시한다).</summary>
        /// <param name="ready">준비를 켤지</param>
        private void SetReady(bool ready)
        {
            if (isReady == ready || lobby.OpponentCastle != null) return;
            isReady = ready;
            if (ready) lobby.SubmitCastle(Capture(), (int)context.Wallet.Get(ECurrencyType.Gold));
            else lobby.WithdrawCastle();
        }

        /// <summary>버튼에 지금 누르면 할 일을 쓴다.</summary>
        private void DrawButton()
        {
            context.PrepPanel.Show(isReady ? "준비 취소" : "준비");
        }

        /// <summary>남은 시간을 보이고, 성이 바뀌었으면 간격을 두고 짓는 모습을 보낸다.</summary>
        /// <param name="left">남은 시간 (초)</param>
        private void TickPrep(float left)
        {
            lobbyUI.ShowStatus($"준비 {Mathf.CeilToInt(left)}초");
            if (context.PrepPanel.isActiveAndEnabled) DrawButton();   // 남의 성을 구경하는 동안은 접혀 있다
            shareLeft -= Time.unscaledDeltaTime;
            if (isShared || shareLeft > 0f) return;
            isShared = true;
            shareLeft = SHARE_SECONDS;
            lobby.ShareCastle(Capture());
        }

        /// <summary>성이 바뀌면 준비를 풀고 다시 보내야 한다고 적는다.</summary>
        private void MarkChanged()
        {
            isShared = false;
            SetReady(false);
        }

        /// <summary>낸 골드와 달라지면 준비를 푼다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type == ECurrencyType.Gold) SetReady(false);
        }

        /// <summary>지금 내 성을 배치로 담는다.</summary>
        /// <returns>배치</returns>
        private CastleSnapshot Capture()
        {
            CastleSnapshot mine = new CastleSnapshot { Name = context.PlayerName, Faction = context.Faction, Round = context.Record.Round };
            mine.Capture(context.Layout);
            return mine;
        }
    }

    // 온라인 대결: 대진마다 한 사람만 싸움을 계산해 장면을 보내고, 상대는 받은 대로 그려 같은 싸움을 본다
    public class OnlineDuelState : DuelState
    {
        private readonly OnlineLobby lobby;
        private readonly OnlineLobbyUI lobbyUI;
        private readonly OnlineFlow flow;
        private readonly Spectator spectator;
        private readonly DuelSender sender;     // 내가 계산할 때 켠다
        private readonly DuelReplica replica;   // 상대가 계산할 때 켠다
        private OnlineMatch match;      // 이번 판 내 대진
        private EDuelOutcome? seen;     // 내가 계산한 결과, 아직이면 null
        private bool IsRunner => match.Runner == lobby.Player;   // 내가 싸움을 계산하는지

        /// <summary>판 묶음과 방을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="lobbyUI">방 화면</param>
        /// <param name="spectator">구경</param>
        /// <param name="sender">내가 계산하는 대결을 보내는 것</param>
        /// <param name="replica">받은 대결을 그리는 것</param>
        public OnlineDuelState(RunContext context, OnlineLobby lobby, OnlineLobbyUI lobbyUI, Spectator spectator, DuelSender sender, DuelReplica replica) : base(context)
        {
            this.lobby = lobby;
            this.lobbyUI = lobbyUI;
            this.spectator = spectator;
            this.sender = sender;
            this.replica = replica;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>두 사람의 칙령을 걸고 대결을 시작한다, 배속은 숨긴다.</summary>
        public override void Enter()
        {
            seen = null;
            match = lobby.FindMatch(lobby.Player);
            lobby.OnFrame += HandleFrame;
            spectator.MarkDuelStart();
            context.Duel.PlayerTraits = lobby.Player.Traits;
            context.Duel.EnemyTraits = lobby.Opponent.Traits;
            Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_DUEL);
            context.CastleController.Refill();
            context.Duel.OnDecided += HandleSeen;
            context.Camera.SetDuelView(context.Duel);
            context.SpeedUI.Hide();
            context.ClockUI.Show(context.Duel);
            context.LogUI.Show(context.Duel);
            context.Duel.PlayEnemyRise();
            flow.Start(RunAsync);
        }

        /// <summary>싸움을 끄고 대결 화면을 닫는다.</summary>
        public override void Exit()
        {
            Managers.Audio.StopBgm();
            flow.Stop();
            spectator.Close();
            context.Duel.OnDecided -= HandleSeen;
            lobby.OnFrame -= HandleFrame;
            sender.End();
            replica.End();
            context.Duel.StopFighting();
            context.ClockUI.Hide();
            context.LogUI.Hide();
            lobbyUI.ShowStatus(string.Empty);
        }

        /// <summary>싸움을 계산하거나 받아 보다가 결과대로 마무리하고, 다른 대결도 모두 끝나면 결과로 넘긴다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            if (IsRunner) await FightAsync(token);
            else await WatchAsync(token);
            Record(lobby.Decided.Value);
            context.Duel.StopFighting();
            if (context.Won)
            {
                context.CastleController.Refill();
                await context.Duel.PlayCollapseAsync(token);
            }
            context.ClockUI.Hide();
            spectator.OpenDuels();
            lobbyUI.ShowStatus("이름을 눌러 대결 구경");
            await UniTask.WaitUntil(() => lobby.Phase != EOnlinePhase.Duel, cancellationToken: token);
            context.Machine.ChangeState<ResultState>();
        }

        /// <summary>싸움을 계산하며 장면을 보내고, 끝나면 결과와 상대에게 돌려줄 것을 낸다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask FightAsync(CancellationToken token)
        {
            CurrencyContainer enemyWallet = new CurrencyContainer();
            int enemyGold = lobby.OpponentGold;
            if (enemyGold > 0) enemyWallet.Add(ECurrencyType.Gold, enemyGold);
            context.Duel.EnemyWallet = enemyWallet;
            sender.Begin(lobby);
            context.Duel.MusterAsync(token).Forget();
            await UniTask.WaitUntil(() => seen.HasValue, cancellationToken: token);
            sender.End();
            context.Duel.StopFighting();   // 대결이 끝날 때 얻는 골드까지 받은 뒤에 적는다
            double goldChange = enemyWallet.Get(ECurrencyType.Gold) - enemyGold;
            lobby.SendResult(seen.Value, DuelReport.Create(goldChange, context.Duel.EnemyTally));
            await UniTask.WaitUntil(() => match.Outcome.HasValue, cancellationToken: token);
        }

        /// <summary>상대가 계산하는 싸움을 받아 보고, 끝나면 내 골드와 기물이 준 피해를 돌려받는다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask WatchAsync(CancellationToken token)
        {
            replica.Begin(true);
            await UniTask.WaitUntil(() => match.Outcome.HasValue, cancellationToken: token);
            DuelReport.ApplyGold(match.Report, context.Wallet);
            DuelReport.ApplyTally(match.Report, context.Layout, context.Duel.Tally);
            await UniTask.Delay(TimeSpan.FromSeconds(DuelReplica.DELAY), DelayType.UnscaledDeltaTime, cancellationToken: token);   // 늦춰 보이던 마지막 장면까지 본다
            replica.End();
        }

        /// <summary>내 대결의 장면이 오면 그린다.</summary>
        /// <param name="frame">장면</param>
        private void HandleFrame(DuelFrame frame)
        {
            if (frame.Match == lobby.IndexOf(match)) replica.Receive(frame);
        }

        /// <summary>내가 계산한 결과를 처음 한 번만 적는다.</summary>
        /// <param name="outcome">결과</param>
        private void HandleSeen(EDuelOutcome outcome)
        {
            seen ??= outcome;
        }
    }

    // 온라인 결과: 남은 사람 수를 보이고, 모두 다 보면 다음 판으로 넘긴다 (하트는 방이 이미 뺐다)
    public class OnlineResultState : ResultState
    {
        private const float SHOW_SECONDS = 10f;   // 누르지 않아도 넘어가는 시간 (초)

        private readonly OnlineLobby lobby;
        private readonly OnlineLobbyUI lobbyUI;
        private readonly OnlineFlow flow;
        private bool isReady;
        protected override bool IsRunOver => lobby.IsRunOver;
        private string AliveText
        {
            get
            {
                int count = 0;
                foreach (OnlineMember member in lobby.Members) if (member.IsAlive) count++;
                return $"남은 성 {count}곳";
            }
        }

        /// <summary>판 묶음과 방을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="lobbyUI">방 화면</param>
        public OnlineResultState(RunContext context, OnlineLobby lobby, OnlineLobbyUI lobbyUI) : base(context)
        {
            this.lobby = lobby;
            this.lobbyUI = lobbyUI;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>결과를 띄우고, 아직 겨루는 중이면 넘어갈 때를 기다린다.</summary>
        public override void Enter()
        {
            isReady = false;
            base.Enter();
            flow.Start(RunAsync);
        }

        /// <summary>기다림을 멈추고 결과를 닫는다.</summary>
        public override void Exit()
        {
            flow.Stop();
            lobbyUI.ShowStatus(string.Empty);
            base.Exit();
        }

        /// <summary>누르거나 시간이 지나면 다 봤다고 알리고, 방장이 다음 단계를 열면 넘어간다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            await UniTask.Yield(token);   // 결과 창이 다 열린 뒤 센다
            if (IsRunOver) return;
            await OnlineFlow.CountAsync(SHOW_SECONDS, () => isReady, _ => { }, token);
            context.OutcomeUI.Hide();
            lobbyUI.ShowStatus("다른 사람을 기다리는 중");
            lobby.SetReady();
            await flow.LeaveAsync(EOnlinePhase.Result, token);
        }

        /// <summary>다 봤다고 적는다.</summary>
        protected override void GoNext()
        {
            isReady = true;
        }

        /// <summary>승리와 남은 사람 수를 띄운다.</summary>
        protected override void ApplyWin()
        {
            context.OutcomeUI.ShowStanding("승리", AliveText, "다음", true);
        }

        /// <summary>위로금을 주고 깨지는 하트를 띄운다.</summary>
        protected override void ApplyLose()
        {
            context.Wallet.Add(ECurrencyType.Gold, context.Map.LoseGold);
            context.OutcomeUI.ShowLose(context.Record, context.Map.LoseGold);
        }

        /// <summary>무승부와 남은 사람 수를 띄운다.</summary>
        protected override void ApplyDraw()
        {
            context.OutcomeUI.ShowStanding("무승부", AliveText, "다음", true);
        }
    }

    // 온라인 정산: 최종 순위를 띄우고, 순위 전에 방이 끝났으면 그 까닭을 띄운다
    public class OnlineRunEndState : RunEndState
    {
        private readonly OnlineLobby lobby;

        /// <summary>판 묶음과 방, 판을 끝낼 콜백을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="finish">정산을 닫으면 부를 콜백</param>
        public OnlineRunEndState(RunContext context, OnlineLobby lobby, Action finish) : base(context, finish)
        {
            this.lobby = lobby;
        }

        /// <summary>최종 순위를 띄운다.</summary>
        protected override void ShowEnd()
        {
            int rank = lobby.Player.Rank;
            if (rank == 0)
            {
                context.OutcomeUI.ShowStanding("연결 끊김", "방에 다시 연결하지 못했습니다", "타이틀로", false);
                return;
            }
            context.OutcomeUI.ShowStanding($"{rank}위", $"{context.Record.Round}판까지 겨룸", "타이틀로", rank == 1);
        }
    }
}

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RunSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;

namespace RunStates
{
    // 공동 시장: 차례대로 기물을 하나씩 고르고, 모두 고르면 준비로 넘긴다
    public class MarketState : State
    {
        private const float PICK_SECONDS = 12f;   // 내가 고르는 시간 (초)
        private const float BOT_DELAY = 0.9f;     // 봇이 고를 때까지 (초)
        private const float CLOSE_DELAY = 1.5f;   // 다 고른 뒤 결과를 보여 주는 시간 (초)

        private readonly RunContext context;
        private readonly Lobby lobby;
        private readonly MarketUI marketUI;

        private Market market;
        private CancellationTokenSource flow;   // 차례 진행, 상태를 나가면 멈춘다

        /// <summary>판 묶음과 방, 시장 화면을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="marketUI">시장 화면</param>
        public MarketState(RunContext context, Lobby lobby, MarketUI marketUI)
        {
            this.context = context;
            this.lobby = lobby;
            this.marketUI = marketUI;
        }

        /// <summary>지난 적 성을 치우고 시장을 열어 차례를 진행한다.</summary>
        public override void Enter()
        {
            Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_PREP);
            context.Duel.Clear();
            context.Camera.SetPrepView();
            context.PlayerHUD.SetBattleVisible(false);
            market = lobby.OpenMarket();
            marketUI.OnPicked += HandlePicked;
            marketUI.Show(market, lobby.Player);
            flow = CancellationTokenSource.CreateLinkedTokenSource(context.CastleController.destroyCancellationToken);
            RunAsync(flow.Token).Forget();
        }

        /// <summary>진행을 멈추고 시장을 닫는다.</summary>
        public override void Exit()
        {
            flow.Cancel();
            flow.Dispose();
            marketUI.OnPicked -= HandlePicked;
            marketUI.Hide();
        }

        /// <summary>모두 고를 때까지 차례를 돌리고 준비로 넘긴다.</summary>
        /// <param name="token">진행을 멈출 토큰</param>
        private async UniTaskVoid RunAsync(CancellationToken token)
        {
            while (market.Current != null)
            {
                if (market.Current == lobby.Player) await WaitPlayerAsync(token);
                else
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(BOT_DELAY), cancellationToken: token);
                    market.PickBest();
                }
            }
            await UniTask.Delay(TimeSpan.FromSeconds(CLOSE_DELAY), cancellationToken: token);
            context.Machine.ChangeState<PrepState>();
        }

        /// <summary>내가 고르기를 기다리고, 시간이 다 되면 가장 비싼 것을 대신 고른다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        private async UniTask WaitPlayerAsync(CancellationToken token)
        {
            for (float left = PICK_SECONDS; left > 0f && market.Current == lobby.Player; left -= Time.deltaTime)
            {
                marketUI.ShowTime(left);
                await UniTask.Yield(token);
            }
            if (market.Current == lobby.Player) market.PickBest();
        }

        /// <summary>내 차례면 누른 기물을 가져간다.</summary>
        /// <param name="index">칸 번호</param>
        private void HandlePicked(int index)
        {
            if (market.Current == lobby.Player && market.TryPick(index)) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
        }
    }
}

using System.Threading;
using CastleSystem;
using Cysharp.Threading.Tasks;
using RunSystem;
using UISystem;
using UnityEngine;

namespace RunStates
{
    // 실시간 준비: 정해진 시간이 지나면 저절로 매칭하고, 상대는 방 안에서 정한다
    public class RealtimePrepState : PrepState
    {
        private readonly Lobby lobby;
        private readonly LobbyUI lobbyUI;
        private readonly float prepSeconds;   // 준비 시간 (초)
        protected override bool IsCancellable => false;   // 시간이 다 되면 어차피 다시 매칭한다

        private CancellationTokenSource countdown;   // 남은 시간 세기, 상태를 나가면 멈춘다

        /// <summary>판 묶음과 방, 준비 시간을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="lobbyUI">방 화면</param>
        /// <param name="prepSeconds">준비 시간 (초)</param>
        public RealtimePrepState(RunContext context, Lobby lobby, LobbyUI lobbyUI, float prepSeconds) : base(context)
        {
            this.lobby = lobby;
            this.lobbyUI = lobbyUI;
            this.prepSeconds = prepSeconds;
        }

        /// <summary>준비 화면을 띄우고 남은 시간을 세기 시작한다.</summary>
        public override void Enter()
        {
            base.Enter();
            countdown = CancellationTokenSource.CreateLinkedTokenSource(context.CastleController.destroyCancellationToken);
            CountAsync(countdown.Token).Forget();
        }

        /// <summary>시간 세기를 멈추고 준비 화면을 닫는다.</summary>
        public override void Exit()
        {
            countdown.Cancel();
            countdown.Dispose();
            lobbyUI.HideTime();
            base.Exit();
        }

        /// <summary>남은 시간을 보여 주다가 다 되면 매칭한다.</summary>
        /// <param name="token">세기를 멈출 토큰</param>
        private async UniTaskVoid CountAsync(CancellationToken token)
        {
            for (float left = prepSeconds; left > 0f; left -= Time.deltaTime)
            {
                lobbyUI.ShowTime(left);
                await UniTask.Yield(token);
            }
            lobbyUI.ShowTime(0f);
            while (true)
            {
                StartMatch();
                await UniTask.Yield(token);
            }
        }

        /// <summary>방 안에서 이번 판 상대를 받는다.</summary>
        /// <param name="token">찾기를 멈출 토큰</param>
        /// <returns>상대 배치</returns>
        protected override UniTask<CastleSnapshot> FindAsync(CancellationToken token)
        {
            return UniTask.FromResult(lobby.FindOpponent());
        }
    }
}

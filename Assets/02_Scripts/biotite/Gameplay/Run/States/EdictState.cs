using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RunSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;

namespace RunStates
{
    // 칙령: 셋 중 하나를 고르면 준비로 넘긴다, 봇은 열릴 때 바로 고른다
    public class EdictState : State
    {
        private const float PICK_SECONDS = 20f;   // 고르는 시간 (초), 넘기면 첫째를 고른다

        private readonly RunContext context;
        private readonly Lobby lobby;
        private readonly EdictUI edictUI;

        private IReadOnlyList<EdictData> choices;
        private bool isPicked;
        private CancellationTokenSource flow;   // 시간 세기, 상태를 나가면 멈춘다

        /// <summary>판 묶음과 방, 칙령 화면을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="lobby">방</param>
        /// <param name="edictUI">칙령 화면</param>
        public EdictState(RunContext context, Lobby lobby, EdictUI edictUI)
        {
            this.context = context;
            this.lobby = lobby;
            this.edictUI = edictUI;
        }

        /// <summary>지난 적 성을 치우고 봇이 고르게 한 뒤 내 후보를 띄운다.</summary>
        public override void Enter()
        {
            Managers.Audio.PlayBgm(Defines.Resource.Audio.BGM_PREP);
            context.Duel.Clear();
            context.Camera.SetPrepView();
            context.PrepPanel.Hide();
            context.PlayerHUD.SetBattleVisible(false);
            isPicked = false;
            choices = lobby.OpenEdicts();
            edictUI.OnPicked += HandlePicked;
            edictUI.Show(choices);
            flow = CancellationTokenSource.CreateLinkedTokenSource(context.CastleController.destroyCancellationToken);
            WaitAsync(flow.Token).Forget();
        }

        /// <summary>시간 세기를 멈추고 화면을 닫는다.</summary>
        public override void Exit()
        {
            flow.Cancel();
            flow.Dispose();
            edictUI.OnPicked -= HandlePicked;
            edictUI.Hide();
        }

        /// <summary>고를 때까지 기다리고 준비로 넘긴다, 시간이 다 되면 첫째를 고른다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        private async UniTaskVoid WaitAsync(CancellationToken token)
        {
            for (float left = PICK_SECONDS; left > 0f && !isPicked; left -= Time.deltaTime)
            {
                edictUI.ShowTime(left);
                await UniTask.Yield(token);
            }
            if (!isPicked) HandlePicked(0);
            context.Machine.ChangeState<PrepState>();
        }

        /// <summary>고른 칙령을 내 것으로 한다 (한 번만).</summary>
        /// <param name="index">후보 번호</param>
        private void HandlePicked(int index)
        {
            if (isPicked) return;
            isPicked = true;
            lobby.TakeEdict(lobby.Player, choices[index]);
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_RESOURCE_GET);
        }
    }
}

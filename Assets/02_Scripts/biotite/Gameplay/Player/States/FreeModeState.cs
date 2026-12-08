using StateMachineSystem;
using UnityEngine;

namespace PlayerStates
{
    // 자유롭게 움직이고 좌우로 도는 모드, 하위 상태 머신으로 대기와 이동을 오간다
    public class FreeModeState : State
    {
        private readonly Player player;
        private readonly StateMachine subMachine;

        /// <summary>대기·이동 하위 상태 머신을 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public FreeModeState(Player player)
        {
            this.player = player;
            subMachine = new StateMachine(new IdleState());
            subMachine.AddState(new MoveState(player));
        }

        /// <summary>나갈 때 하위 상태를 대기로 돌려 다음에 대기부터 시작하게 한다.</summary>
        public override void Exit()
        {
            subMachine.ChangeState<IdleState>();
        }

        /// <summary>좌우 회전을 적용하고, 이동 입력에 따라 대기·이동을 바꾼 뒤 그 상태를 돌린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.PlayerCamera.ApplyLook();
            if (player.MoveDirection == Vector2.zero)
            {
                subMachine.ChangeState<IdleState>();
            }
            else
            {
                subMachine.ChangeState<MoveState>();
            }
            subMachine.UpdateState(deltaTime);
        }
    }
}

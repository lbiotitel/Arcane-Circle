using StateMachineSystem;

namespace PlayerStates
{
    // 전투 모드, 고정 여부가 정해질 때까지 프리 모드처럼 이동·회전한다
    public class BattleModeState : State
    {
        private readonly Player player;

        /// <summary>움직일 플레이어를 받아 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public BattleModeState(Player player)
        {
            this.player = player;
        }

        /// <summary>시점을 돌리고 입력 방향으로 이동한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.PlayerCamera.ApplyLook();
            player.Move(player.MoveDirection);
        }
    }
}

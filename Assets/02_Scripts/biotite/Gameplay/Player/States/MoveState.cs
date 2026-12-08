using StateMachineSystem;

namespace PlayerStates
{
    // 프리모드에서 이동 입력 방향으로 플레이어를 움직이는 상태
    public class MoveState : State
    {
        private readonly Player player;

        /// <summary>움직일 플레이어를 받아 만든다.</summary>
        /// <param name="player">움직일 플레이어</param>
        public MoveState(Player player)
        {
            this.player = player;
        }

        /// <summary>현재 이동 입력 방향으로 플레이어를 움직인다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.Move(player.MoveDirection);
        }
    }
}

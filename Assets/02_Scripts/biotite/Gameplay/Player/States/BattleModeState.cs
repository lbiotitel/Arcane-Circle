using StateMachineSystem;
using Stats;

namespace PlayerStates
{
    // 전투 모드, 이동·회전하면서 레이더로 대상을 찾고 슬롯 스킬을 시전하며 마나를 자동 회복하고 클릭으로도 채운다
    public class BattleModeState : State
    {
        private readonly Player player;

        /// <summary>움직일 플레이어를 받아 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public BattleModeState(Player player)
        {
            this.player = player;
        }

        /// <summary>슬롯이 바뀌었으면 스킬을 다시 만들고 클릭 입력을 구독한다.</summary>
        public override void Enter()
        {
            player.Caster.BuildIfDirty();
            player.Input.OnUse += HandleClick;
        }

        /// <summary>클릭 구독을 풀고 날아가던 투사체와 잡아 둔 대상을 정리한다.</summary>
        public override void Exit()
        {
            player.Input.OnUse -= HandleClick;
            player.Caster.Stop();
            player.Radar.Clear();
        }

        /// <summary>시점·이동을 처리하고 마나를 자동 회복한 뒤 레이더로 찾은 대상에게 스킬을 시전한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.Stats.Increase(EStatType.Mana, player.Stats.GetValue(EStatType.ManaRegen) * deltaTime);   // 전투 중에만 자동 회복
            player.PlayerCamera.ApplyLook();
            player.Move(player.MoveDirection);
            player.Radar.Tick(deltaTime, player.transform.position);
            player.Caster.Tick(deltaTime, player.Radar.Current);
        }

        /// <summary>클릭 1회당 마나를 채운다.</summary>
        private void HandleClick()
        {
            player.Stats.Increase(EStatType.Mana, player.Stats.GetValue(EStatType.ManaPerClick));
        }
    }
}

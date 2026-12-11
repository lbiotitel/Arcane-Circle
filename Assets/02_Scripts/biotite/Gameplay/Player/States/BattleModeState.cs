using StateMachineSystem;
using Stats;

namespace PlayerStates
{
    // 전투 모드, 제자리에서 마나를 자동 회복하며 쿨타임·마나가 되는 스킬을 가장 가까운 적에게 자동으로 쓰고 Space로 나간다
    public class BattleModeState : State
    {
        private readonly Player player;

        /// <summary>다룰 플레이어를 받아 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public BattleModeState(Player player)
        {
            this.player = player;
        }

        /// <summary>슬롯이 바뀌었으면 스킬을 다시 만들고 나가기 입력을 구독한다.</summary>
        public override void Enter()
        {
            player.Caster.BuildIfDirty();
            player.Input.OnBattleExit += player.ExitBattle;
        }

        /// <summary>입력 구독을 풀고 잡은 대상과 날아가던 투사체를 정리한다.</summary>
        public override void Exit()
        {
            player.Input.OnBattleExit -= player.ExitBattle;
            player.Radar.Clear();
            player.Caster.Stop();
        }

        /// <summary>마나를 자동 회복하고 스킬 쿨타임·투사체를 돌리며, 가장 가까운 적에게 쓸 수 있는 스킬을 모두 쓴다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.Stats.Increase(EStatType.Mana, player.Stats.GetValue(EStatType.ManaRegen) * deltaTime);   // 전투 중에만 자동 회복
            player.Radar.Tick(player.transform.position);
            player.Caster.Tick(deltaTime);
            if (player.Radar.Current != null) player.Caster.TryCastAll(player.Radar.Current.transform.position);   // 쿨타임·마나가 모자란 스킬은 건너뛴다
        }
    }
}

using Combat;
using StateMachineSystem;
using Stats;

namespace PlayerStates
{
    // 전투 모드, 제자리에서 1~8로 고른 스킬을 클릭한 대상에게 쏘고 마나를 자동 회복하며 Space로 나간다
    public class BattleModeState : State
    {
        private readonly Player player;

        /// <summary>다룰 플레이어를 받아 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public BattleModeState(Player player)
        {
            this.player = player;
        }

        /// <summary>슬롯이 바뀌었으면 스킬을 다시 만들고 클릭·스킬 선택·나가기 입력을 구독한다.</summary>
        public override void Enter()
        {
            player.Caster.BuildIfDirty();
            player.Input.OnUse += HandleClick;
            player.Input.OnSkillSelect += player.Caster.Select;
            player.Input.OnBattleExit += player.ExitBattle;
        }

        /// <summary>입력 구독을 풀고 날아가던 투사체를 정리한다.</summary>
        public override void Exit()
        {
            player.Input.OnUse -= HandleClick;
            player.Input.OnSkillSelect -= player.Caster.Select;
            player.Input.OnBattleExit -= player.ExitBattle;
            player.Caster.Stop();
        }

        /// <summary>마나를 자동 회복하고 스킬 쿨타임·투사체를 돌린다 (이동·시점 회전 없음).</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.Stats.Increase(EStatType.Mana, player.Stats.GetValue(EStatType.ManaRegen) * deltaTime);   // 전투 중에만 자동 회복
            player.Caster.Tick(deltaTime);
        }

        /// <summary>마우스 아래 대상을 찾아 고른 스킬을 쏜다.</summary>
        private void HandleClick()
        {
            ITargetable target = player.PickTarget(player.Input.PointerPosition);
            if (target != null) player.Caster.TryCast(target);
        }
    }
}

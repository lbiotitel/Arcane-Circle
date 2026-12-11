using Combat;
using StateMachineSystem;
using Stats;
using UnityEngine;

namespace PlayerStates
{
    // 전투 모드, 제자리에서 1~8 또는 휠로 스킬을 고르고 적을 좌클릭하면 그 적에게 고른 스킬을 쓰며 마나를 자동 회복하고 Space로 나간다
    public class BattleModeState : State
    {
        private readonly Player player;

        /// <summary>다룰 플레이어를 받아 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public BattleModeState(Player player)
        {
            this.player = player;
        }

        /// <summary>슬롯이 바뀌었으면 스킬을 다시 만들고 스킬 선택·휠·클릭·나가기 입력을 구독한다.</summary>
        public override void Enter()
        {
            player.Caster.BuildIfDirty();
            player.Input.OnSkillSelect += player.Caster.Select;
            player.Input.OnScroll += HandleScroll;
            player.Input.OnUse += HandleUse;
            player.Input.OnBattleExit += player.ExitBattle;
        }

        /// <summary>입력 구독을 풀고 날아가던 투사체를 정리한다.</summary>
        public override void Exit()
        {
            player.Input.OnSkillSelect -= player.Caster.Select;
            player.Input.OnScroll -= HandleScroll;
            player.Input.OnUse -= HandleUse;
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

        /// <summary>휠을 내리면 다음 칸, 올리면 이전 칸 스킬을 고른다. 첫 칸·마지막 칸에서는 더 넘어가지 않는다.</summary>
        /// <param name="direction">휠 방향 (+1 위, -1 아래)</param>
        /// <param name="pointer">포인터 화면 좌표 (쓰지 않음)</param>
        private void HandleScroll(float direction, Vector2 pointer)
        {
            player.Caster.Select(player.Caster.SelectedIndex + (direction > 0f ? -1 : 1));   // 범위 밖 칸은 Select가 무시한다
        }

        /// <summary>포인터 아래 적을 클릭했으면 고른 스킬을 그 적의 위치로 시전한다 (빈 곳 클릭은 무시).</summary>
        private void HandleUse()
        {
            if (!player.TryGetClickedTarget(player.Input.PointerPosition, out Entity target)) return;
            player.Caster.TryCast(target.transform.position);   // 쿨타임·마나가 모자라면 TryCast가 거절한다
        }
    }
}

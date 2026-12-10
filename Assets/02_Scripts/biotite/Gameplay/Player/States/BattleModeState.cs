using Skills;
using StateMachineSystem;
using Stats;
using UnityEngine;

namespace PlayerStates
{
    // 전투 모드, 제자리에서 1~8 또는 휠로 고른 스킬의 범위를 마우스 위치에 표시하고 좌클릭을 누르고 있는 동안 그곳으로 쏘며 마나를 자동 회복하고 Space로 나간다
    public class BattleModeState : State
    {
        private readonly Player player;

        private Vector3 aimPoint;   // 사거리로 제한한 조준점 (직선이면 사거리 끝)
        private bool hasAim;        // 조준점이 있어 쏠 수 있는지

        /// <summary>다룰 플레이어를 받아 만든다.</summary>
        /// <param name="player">상태가 다룰 플레이어</param>
        public BattleModeState(Player player)
        {
            this.player = player;
        }

        /// <summary>슬롯이 바뀌었으면 스킬을 다시 만들고 스킬 선택·휠·나가기 입력을 구독한다.</summary>
        public override void Enter()
        {
            player.Caster.BuildIfDirty();
            player.Input.OnSkillSelect += player.Caster.Select;
            player.Input.OnScroll += HandleScroll;
            player.Input.OnBattleExit += player.ExitBattle;
        }

        /// <summary>입력 구독을 풀고 범위 표시를 끄며 날아가던 투사체를 정리한다.</summary>
        public override void Exit()
        {
            player.Input.OnSkillSelect -= player.Caster.Select;
            player.Input.OnScroll -= HandleScroll;
            player.Input.OnBattleExit -= player.ExitBattle;
            hasAim = false;
            if (player.SkillIndicator != null) player.SkillIndicator.Hide();
            player.Caster.Stop();
        }

        /// <summary>마나를 자동 회복하고 스킬 쿨타임·투사체를 돌린 뒤 조준점과 범위 표시를 갱신하고, 좌클릭을 누르고 있으면 시전한다 (이동·시점 회전 없음).</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.Stats.Increase(EStatType.Mana, player.Stats.GetValue(EStatType.ManaRegen) * deltaTime);   // 전투 중에만 자동 회복
            player.Caster.Tick(deltaTime);
            UpdateAim();
            if (hasAim && player.Input.IsUseHeld) player.Caster.TryCast(aimPoint);   // 쿨타임·마나가 모자라면 TryCast가 거절한다
        }

        /// <summary>휠을 내리면 다음 칸, 올리면 이전 칸 스킬을 고른다. 첫 칸·마지막 칸에서는 더 넘어가지 않는다.</summary>
        /// <param name="direction">휠 방향 (+1 위, -1 아래)</param>
        /// <param name="pointer">포인터 화면 좌표 (쓰지 않음)</param>
        private void HandleScroll(float direction, Vector2 pointer)
        {
            player.Caster.Select(player.Caster.SelectedIndex + (direction > 0f ? -1 : 1));   // 범위 밖 칸은 Select가 무시한다
        }

        /// <summary>마우스 아래 바닥을 고른 스킬의 사거리로 제한해 조준점을 정하고 범위를 표시한다.</summary>
        private void UpdateAim()
        {
            SkillVfxData vfx = player.Caster.SelectedVfx;
            SkillIndicator indicator = player.SkillIndicator;
            hasAim = vfx != null && player.TryGetAimPoint(player.Input.PointerPosition, out aimPoint);
            if (!hasAim)
            {
                if (indicator != null) indicator.Hide();
                return;
            }
            Vector3 origin = player.transform.position;
            Vector3 offset = aimPoint - origin;
            offset.y = 0f;
            Vector3 direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : player.transform.forward;
            if (vfx.IsLine)
            {
                aimPoint = origin + direction * vfx.Range;
                if (indicator != null) indicator.ShowLine(origin, direction, vfx.Range, vfx.LineHalfWidth);
                return;
            }
            aimPoint = origin + Vector3.ClampMagnitude(offset, vfx.Range);
            if (indicator != null) indicator.ShowCircle(aimPoint, vfx.Radius, origin, vfx.Range);
        }
    }
}

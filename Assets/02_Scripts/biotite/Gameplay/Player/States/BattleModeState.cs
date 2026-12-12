using Combat;
using StateMachineSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PlayerStates
{
    // 전투 모드, 제자리에서 좌클릭을 누르고 있으면 크로스헤어 쪽으로 평타를 치고 충전된 스킬을 조준한 적(없으면 가장 가까운 적)에게 쓰며 Space로 나간다
    public class BattleModeState : State
    {
        private const float AIM_DISTANCE = 40f;   // 크로스헤어 레이캐스트 거리 (m)

        private readonly Player player;
        private Entity highlighted;   // 아웃라인을 켜 둔 조준 대상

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
            Highlight(null);
        }

        /// <summary>평타 간격·투사체를 돌리고 조준한 적에 아웃라인을 켜며, 적이 나와 있을 때 좌클릭을 누르고 있으면 크로스헤어 쪽으로 평타를 친다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public override void Update(float deltaTime)
        {
            player.Radar.Tick(player.transform.position);
            player.Caster.Tick(deltaTime);
            Entity aimed = Aim(out Vector3 aimPoint);
            Highlight(aimed);
            if (!player.Input.IsUseHeld || !player.IsFighting || IsPointerOverUI()) return;   // 적이 나와 있을 때만, 가방 창 등 UI 위가 아닐 때만 평타를 친다
            player.Caster.TryBasicAttack(aimPoint, aimed, aimed != null ? aimed : player.Radar.Current);
        }

        /// <summary>포인터가 UI 위에 있는지 검사한다.</summary>
        /// <returns>UI 위인지</returns>
        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>아웃라인 대상을 바꾼다. 같은 대상이면 그대로 둔다.</summary>
        /// <param name="target">새로 표시할 대상, 없으면 null</param>
        private void Highlight(Entity target)
        {
            if (target == highlighted) return;
            if (highlighted != null) highlighted.SetHighlighted(false);
            highlighted = target;
            if (highlighted != null) highlighted.SetHighlighted(true);
        }

        /// <summary>커서(크로스헤어) 위치로 레이를 쏴 조준한 적과 조준점을 구한다.</summary>
        /// <param name="aimPoint">적이면 적 발밑, 아니면 레이가 닿은 곳 또는 사거리 끝</param>
        /// <returns>조준한 살아 있는 적, 없으면 null</returns>
        private Entity Aim(out Vector3 aimPoint)
        {
            Ray ray = player.PlayerCamera.Camera.ScreenPointToRay(player.Input.PointerPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, AIM_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                aimPoint = ray.GetPoint(AIM_DISTANCE);
                return null;
            }
            Entity target = hit.collider.GetComponentInParent<Entity>();
            if (target != null && target != player && !target.IsDead)
            {
                aimPoint = target.transform.position;
                return target;
            }
            aimPoint = hit.point;
            return null;
        }
    }
}

using System;
using Stats;
using UnityEngine;

namespace Maps
{
    // 휴식 방에 세우는 모닥불, 마우스를 올리면 테두리를 켜고 좌클릭하면 플레이어 체력을 최대치의 일정 비율만큼 한 번 회복시킨다
    public class RestCampfire : MonoBehaviour
    {
        private const float CLICK_DISTANCE = 30f;   // 모닥불을 찾는 최대 거리 (m)

        [SerializeField, Range(0f, 1f)] private float healRatio = 0.3f;   // 최대 체력 중 회복할 비율

        [SerializeField] private Collider clickCollider;   // 클릭 판정, 쓰고 나면 끈다
        [SerializeField] private GameObject outline;       // 마우스를 올리면 켜는 테두리
        [SerializeField] private ParticleSystem idleEffect;   // 쓰기 전까지 도는 회복 표시
        [SerializeField] private ParticleSystem healEffect;   // 쓸 때 터뜨리는 회복 연출

        private Player player;   // 포인터·카메라·입력을 읽고 회복시킬 플레이어, Init으로 받는다
        private bool hovered;
        private bool used;       // 이번 휴식에서 이미 썼는지

        public event Action OnUsed;   // 회복을 마침

        /// <summary>플레이어를 받고 숨겨 둔다.</summary>
        /// <param name="target">회복시킬 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            gameObject.SetActive(false);
        }

        /// <summary>입력 구독을 정리한다.</summary>
        private void OnDestroy()
        {
            if (player != null) player.Input.OnUse -= HandleUse;
        }

        /// <summary>쓰기 전이면 마우스가 가리키는지 보고 테두리를 켜고 끈다.</summary>
        private void Update()
        {
            if (used) return;
            SetHovered(!player.IsLocked && IsPointed());
        }

        /// <summary>자리에 세우고 다시 쓸 수 있게 한다.</summary>
        /// <param name="position">세울 위치</param>
        /// <param name="facing">세울 방향</param>
        public void Show(Vector3 position, Quaternion facing)
        {
            Hide();
            transform.SetPositionAndRotation(position, facing);
            used = false;
            clickCollider.enabled = true;
            SetHovered(false);
            gameObject.SetActive(true);
            if (idleEffect != null) idleEffect.Play(true);
            player.Input.OnUse += HandleUse;
        }

        /// <summary>숨기고 입력 구독을 푼다.</summary>
        public void Hide()
        {
            if (player != null) player.Input.OnUse -= HandleUse;
            gameObject.SetActive(false);
        }

        /// <summary>가리킨 채로 좌클릭하면 체력을 회복시키고 알린다.</summary>
        private void HandleUse()
        {
            if (!hovered || used || player.IsLocked) return;
            used = true;
            player.Input.OnUse -= HandleUse;
            player.Stats.Increase(EStatType.Hp, player.MaxHp * healRatio);
            SetHovered(false);
            clickCollider.enabled = false;
            if (idleEffect != null) idleEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (healEffect != null) healEffect.Play(true);
            OnUsed?.Invoke();
        }

        /// <summary>테두리 표시를 바꾼다.</summary>
        /// <param name="value">켤지</param>
        private void SetHovered(bool value)
        {
            hovered = value;
            if (outline != null) outline.SetActive(value);
        }

        /// <summary>크로스헤어 레이가 이 모닥불에 닿는지 확인한다.</summary>
        /// <returns>닿으면 true</returns>
        private bool IsPointed()
        {
            Ray ray = player.PlayerCamera.Camera.ScreenPointToRay(player.Input.PointerPosition);
            return Physics.Raycast(ray, out RaycastHit hit, CLICK_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == clickCollider;
        }
    }
}

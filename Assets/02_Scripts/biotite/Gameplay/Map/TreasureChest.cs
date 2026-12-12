using System;
using UnityEngine;

namespace Maps
{
    // 보물 방에 세우는 상자, 마우스를 올리면 커지고 밝아지며 좌클릭하면 한 번 열린다 (보상·미믹은 연 쪽이 정한다)
    public class TreasureChest : MonoBehaviour
    {
        private const float CLICK_DISTANCE = 30f;      // 상자를 찾는 최대 거리 (m)
        private const float HIGHLIGHT_SCALE = 1.1f;    // 강조할 때 커지는 배율
        private static readonly Color NORMAL_COLOR = new Color(0.85f, 0.85f, 0.85f);

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Collider clickCollider;   // 클릭 판정, 열고 나면 끈다

        private Player player;   // 포인터·카메라·입력을 읽을 플레이어, Init으로 받는다
        private Vector3 spriteScale;   // 강조하지 않을 때 그림 크기
        private bool hovered;
        private bool opened;     // 이번 보물 방에서 이미 열었는지

        public event Action OnOpened;   // 상자를 엶

        /// <summary>플레이어를 받고 그림 크기를 기억한 뒤 숨겨 둔다.</summary>
        /// <param name="target">상자를 열 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            spriteScale = spriteRenderer.transform.localScale;
            gameObject.SetActive(false);
        }

        /// <summary>입력 구독을 정리한다.</summary>
        private void OnDestroy()
        {
            if (player != null) player.Input.OnUse -= HandleUse;
        }

        /// <summary>열기 전이면 마우스가 가리키는지 보고 강조를 켜고 끈다.</summary>
        private void Update()
        {
            if (opened || player == null) return;
            SetHovered(!player.IsLocked && IsPointed());
        }

        /// <summary>닫힌 상자로 자리에 세우고 다시 열 수 있게 한다.</summary>
        /// <param name="position">세울 위치</param>
        /// <param name="facing">세울 방향</param>
        public void Show(Vector3 position, Quaternion facing)
        {
            Hide();
            transform.SetPositionAndRotation(position, facing);
            opened = false;
            spriteRenderer.sprite = closedSprite;
            clickCollider.enabled = true;
            SetHovered(false);
            gameObject.SetActive(true);
            player.Input.OnUse += HandleUse;
        }

        /// <summary>숨기고 입력 구독을 푼다.</summary>
        public void Hide()
        {
            if (player != null) player.Input.OnUse -= HandleUse;
            gameObject.SetActive(false);
        }

        /// <summary>가리킨 채로 좌클릭하면 열린 그림으로 바꾸고 알린다.</summary>
        private void HandleUse()
        {
            if (!hovered || opened || player.IsLocked) return;
            opened = true;
            player.Input.OnUse -= HandleUse;
            SetHovered(false);
            clickCollider.enabled = false;
            spriteRenderer.sprite = openSprite;
            OnOpened?.Invoke();
        }

        /// <summary>그림 크기와 밝기로 강조를 바꾼다.</summary>
        /// <param name="value">강조할지</param>
        private void SetHovered(bool value)
        {
            hovered = value;
            spriteRenderer.transform.localScale = value ? spriteScale * HIGHLIGHT_SCALE : spriteScale;
            spriteRenderer.color = value ? Color.white : NORMAL_COLOR;
        }

        /// <summary>크로스헤어 레이가 이 상자에 닿는지 확인한다.</summary>
        /// <returns>닿으면 true</returns>
        private bool IsPointed()
        {
            Ray ray = player.PlayerCamera.Camera.ScreenPointToRay(player.Input.PointerPosition);
            return Physics.Raycast(ray, out RaycastHit hit, CLICK_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == clickCollider;
        }
    }
}

using UISystem;
using UnityEngine;

namespace Prototype.Runner
{
    // 길 위에 떠 있는 장비, 아이콘과 등급 색 빛만 그린다 (줍기 판정은 EquipmentDropper)
    public class EquipmentPickup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private SpriteRenderer glowRenderer;   // 바닥 등급 빛, 비우면 없음

        [SerializeField, Min(0f)] private float bobHeight = 0.15f;   // 위아래로 떠오르는 폭 (m)
        [SerializeField, Min(0f)] private float bobSpeed = 2f;

        public EquipmentData Data { get; private set; }

        /// <summary>장비 아이콘과 등급 색을 입힌다.</summary>
        /// <param name="data">놓을 장비</param>
        public void Init(EquipmentData data)
        {
            Data = data;
            iconRenderer.sprite = data.Icon;
            if (glowRenderer != null) glowRenderer.color = GradeStyle.GetColor(data.Grade);
        }

        /// <summary>아이콘을 위아래로 띄운다.</summary>
        private void Update()
        {
            iconRenderer.transform.localPosition = Vector3.up * (1f + Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }
    }
}

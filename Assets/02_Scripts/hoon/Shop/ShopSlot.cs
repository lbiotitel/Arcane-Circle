using System;
using Items;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    // 상점 테이블의 한 칸, 진열 모델과 이름·가격 3D 텍스트, 등급 연출을 보여 주고 F로 구매를 요청한다
    public class ShopSlot : MonoBehaviour, IInteractable
    {
        private const string SOLD_TEXT = "품절";

        [SerializeField] private Transform itemPoint;    // 진열 모델과 산 물건이 놓일 위치
        [SerializeField] private Text nameLabel;         // 모델 위 이름
        [SerializeField] private Text priceLabel;        // 모델 아래 가격
        [SerializeField] private Collider slotCollider;  // 바라보기 판정, 품절이면 끈다
        [SerializeField] private ShopLootEffect lootEffect;   // 등급 연출 (바닥 오라·빛기둥·부유)

        private GameObject display;   // 들 수 없게 만든 진열용 모델

        public Transform ItemPoint => itemPoint;
        public string PromptText => "구매";

        public event Action<ShopSlot> OnInteracted;

        /// <summary>이 칸의 구매 요청을 알린다.</summary>
        public void Interact()
        {
            OnInteracted?.Invoke(this);
        }

        /// <summary>아이템 모델을 진열하고 이름과 가격을 표시한다.</summary>
        /// <param name="item">진열할 아이템</param>
        /// <param name="price">판매 가격</param>
        public void Show(ItemData item, double price)
        {
            ClearDisplay();
            display = CreateDisplay(item);
            nameLabel.text = item.DisplayName;
            nameLabel.color = ShopFormat.GradeColor(item.Grade);
            priceLabel.text = ShopFormat.Price(price);
            slotCollider.enabled = true;
            lootEffect.Play(item.Grade, display.transform);
        }

        /// <summary>진열 모델을 치우고 품절로 표시한다.</summary>
        public void ShowSold()
        {
            ClearDisplay();
            nameLabel.text = string.Empty;
            priceLabel.text = SOLD_TEXT;
            slotCollider.enabled = false;
            lootEffect.Stop();
        }


        /// <summary>진열 모델이 있으면 없앤다.</summary>
        private void ClearDisplay()
        {
            if (display != null)
            {
                Destroy(display);
                display = null;
            }
        }

        /// <summary>아이템 프리팹을 놓을 위치에 만들고 물리와 충돌을 꺼서 들 수 없게 한다.</summary>
        /// <param name="item">진열할 아이템</param>
        /// <returns>만든 진열 모델</returns>
        private GameObject CreateDisplay(ItemData item)
        {
            GameObject model = Instantiate(item.Prefab, itemPoint.position, itemPoint.rotation, itemPoint);
            if (model.TryGetComponent(out PickableItem pickable))
            {
                pickable.Init(item);
            }
            if (model.TryGetComponent(out Rigidbody body))
            {
                body.isKinematic = true;
            }
            foreach (Collider modelCollider in model.GetComponentsInChildren<Collider>())
            {
                modelCollider.enabled = false;
            }
            return model;
        }
    }
}

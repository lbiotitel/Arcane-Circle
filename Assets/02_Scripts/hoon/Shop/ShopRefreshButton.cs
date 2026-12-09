using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    // 상점 테이블의 새로고침 버튼, 가격을 3D 텍스트로 보여 주고 F로 새로고침을 요청한다
    public class ShopRefreshButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private Text priceLabel;   // 버튼 아래 가격

        public string PromptText => "새로고침";

        public event Action OnInteracted;

        /// <summary>새로고침 요청을 알린다.</summary>
        public void Interact()
        {
            OnInteracted?.Invoke();
        }

        /// <summary>새로고침 가격을 표시한다.</summary>
        /// <param name="price">새로고침 가격</param>
        public void SetPrice(double price)
        {
            priceLabel.text = ShopFormat.Price(price);
        }
    }
}

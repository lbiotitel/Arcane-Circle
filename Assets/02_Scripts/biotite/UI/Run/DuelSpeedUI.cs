using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 대결 중에만 보이는 배속 버튼, 누를 때마다 1배와 1.5배를 바꾸고 고른 속도는 다음 대결에도 이어진다
    public class DuelSpeedUI : MonoBehaviour
    {
        private const float NORMAL_SPEED = 1f;
        private const float FAST_SPEED = 1.5f;

        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;   // "×1", "×1.5"
        private bool isFast;

        /// <summary>버튼 클릭을 구독한다.</summary>
        private void Awake()
        {
            button.onClick.AddListener(HandleClicked);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            button.onClick.RemoveListener(HandleClicked);
        }

        /// <summary>버튼을 켜고 고른 속도를 적용한다.</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            Apply();
        }

        /// <summary>버튼을 끄고 1배로 되돌린다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
            Time.timeScale = NORMAL_SPEED;
        }

        /// <summary>1배와 1.5배를 바꾼다.</summary>
        private void HandleClicked()
        {
            isFast = !isFast;
            Apply();
        }

        /// <summary>고른 속도를 게임에 걸고 글로 쓴다.</summary>
        private void Apply()
        {
            float speed = isFast ? FAST_SPEED : NORMAL_SPEED;
            Time.timeScale = speed;
            label.text = $"×{speed:0.#}";
        }
    }
}

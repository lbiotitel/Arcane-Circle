using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 출발 준비·부품 붙이기 창, 내 마차 조립과 적 마차 살펴보기를 바꿔 켜고 버튼을 이벤트로 내보낸다 (PrepState가 직접 부른다)
    public class RunnerPrepPanel : MonoBehaviour
    {
        [SerializeField] private Button departButton;
        [SerializeField] private TMP_Text buttonText;

        [SerializeField] private Button rerollButton;   // 다른 적으로 바꾸기
        [SerializeField] private TMP_Text rerollText;

        [SerializeField] private Button viewButton;   // 적 마차 보기·돌아오기 화살표
        [SerializeField] private TMP_Text viewText;
        [SerializeField] private WagonWorkshopUI workshop;   // 내 마차 조립, 내 마차를 볼 때만 켠다
        [SerializeField] private PartHandView hand;
        [SerializeField] private EnemyInspectUI inspector;   // 적 부품 툴팁, 적 마차를 볼 때만 켠다

        public event Action OnDepartClicked;
        public event Action OnRerollClicked;
        public event Action OnViewClicked;

        /// <summary>버튼들을 구독한다.</summary>
        private void Awake()
        {
            departButton.onClick.AddListener(HandleDepartClicked);
            rerollButton.onClick.AddListener(HandleRerollClicked);
            viewButton.onClick.AddListener(HandleViewClicked);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            departButton.onClick.RemoveListener(HandleDepartClicked);
            rerollButton.onClick.RemoveListener(HandleRerollClicked);
            viewButton.onClick.RemoveListener(HandleViewClicked);
        }

        /// <summary>출발 버튼 글자를 바꿔 창을 띄운다.</summary>
        /// <param name="button">버튼 글자</param>
        public void Show(string button)
        {
            buttonText.text = button;
            gameObject.SetActive(true);
        }

        /// <summary>적 바꾸기 버튼을 그린다.</summary>
        /// <param name="shown">보일지</param>
        /// <param name="text">버튼 글자</param>
        /// <param name="affordable">골드가 되는지 (안 되면 못 누른다)</param>
        public void SetReroll(bool shown, string text, bool affordable)
        {
            rerollButton.gameObject.SetActive(shown);
            rerollText.text = text;
            rerollButton.interactable = affordable;
        }

        /// <summary>살펴볼 적 마차를 정한다.</summary>
        /// <param name="layout">적 마차 조립 모델</param>
        /// <param name="wagon">적 마차 모형</param>
        public void BindEnemy(WagonLayout layout, RunnerWagon wagon)
        {
            inspector.Bind(layout, wagon);
        }

        /// <summary>내 마차 조립과 적 마차 살펴보기를 바꾸고 화살표를 돌린다.</summary>
        /// <param name="on">적 마차를 보는지</param>
        public void SetEnemyView(bool on)
        {
            workshop.enabled = !on;
            hand.gameObject.SetActive(!on);
            inspector.enabled = on;
            viewText.text = on ? "▶" : "◀";
        }

        /// <summary>창을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>출발을 알린다.</summary>
        private void HandleDepartClicked()
        {
            OnDepartClicked?.Invoke();
        }

        /// <summary>적 바꾸기를 알린다.</summary>
        private void HandleRerollClicked()
        {
            OnRerollClicked?.Invoke();
        }

        /// <summary>보는 마차 바꾸기를 알린다.</summary>
        private void HandleViewClicked()
        {
            OnViewClicked?.Invoke();
        }
    }
}

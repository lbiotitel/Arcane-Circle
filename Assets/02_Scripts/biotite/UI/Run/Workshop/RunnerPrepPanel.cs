using System;
using GameInput;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 출발 준비·기물 붙이기 창, 매칭 버튼(패드는 RT 길게)을 이벤트로 내보낸다 (PrepState가 직접 부른다)
    public class RunnerPrepPanel : MonoBehaviour
    {
        [SerializeField] private Button departButton;
        [SerializeField] private TMP_Text buttonText;
        private string idleText;   // 찾는 중이 아닐 때 버튼 글자

        private const string SEARCHING_TEXT = "찾는 중...";

        public event Action OnDepartClicked;

        /// <summary>버튼을 구독한다.</summary>
        private void Awake()
        {
            departButton.onClick.AddListener(Depart);
        }

        /// <summary>버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            departButton.onClick.RemoveListener(Depart);
        }

        /// <summary>패드로 매칭을 길게 누르면 버튼을 누른 것으로 친다 (버튼이 꺼져 있거나 찾는 중이거나 팝업이 열려 있으면 무시).</summary>
        private void Update()
        {
            if (departButton.IsActive() && departButton.interactable && !Managers.UI.IsOpen && Managers.Input.WasPressed(EPadButton.Depart)) Depart();
        }

        /// <summary>버튼 글자를 바꿔 창을 띄운다.</summary>
        /// <param name="button">버튼 글자</param>
        public void Show(string button)
        {
            idleText = button;
            SetSearching(false);
            gameObject.SetActive(true);
        }

        /// <summary>상대를 찾는 동안 버튼을 막고 찾는 중이라고 보여 준다.</summary>
        /// <param name="searching">찾는 중인지</param>
        public void SetSearching(bool searching)
        {
            departButton.interactable = !searching;
            buttonText.text = searching ? SEARCHING_TEXT : idleText;
        }

        /// <summary>창을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>클릭 소리를 내고 출발을 알린다.</summary>
        public void Depart()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            OnDepartClicked?.Invoke();
        }
    }
}

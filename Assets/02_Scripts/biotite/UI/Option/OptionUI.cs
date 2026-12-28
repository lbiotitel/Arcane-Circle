using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UISystem
{
    // 옵션 창, 위쪽 탭(그래픽·소리·게임플레이·계정·언어)을 클릭이나 Q/E로 바꾸고 뒤로(ESC)·X로 닫으며 닫을 때 설정을 저장한다
    public class OptionUI : UIBase
    {
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private GameObject[] tabPanels;   // tabButtons와 같은 순서
        [SerializeField] private TMP_Text tabTitle;        // 고른 탭 이름
        [SerializeField] private Color selectedTabColor = new Color(0.95f, 0.85f, 0.3f);
        [SerializeField] private Color normalTabColor = new Color(1f, 1f, 1f, 0.06f);
        [SerializeField] private Button closeButton;

        private int current;

        /// <summary>탭·닫기 버튼 이벤트를 연결한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() => HandleTabClicked(index));
            }
            closeButton.onClick.AddListener(HandleCloseClicked);
        }

        /// <summary>버튼 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in tabButtons) button.onClick.RemoveAllListeners();
            closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        /// <summary>맨 위 팝업이고 글자를 입력하는 중이 아니면 Q/E로 탭을 넘긴다 (ESC는 UIContainer.Back이 전한다).</summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !IsTopPopup() || UIContainer.IsTyping()) return;
            if (keyboard.qKey.wasPressedThisFrame) ShowTab((current + tabButtons.Length - 1) % tabButtons.Length);
            else if (keyboard.eKey.wasPressedThisFrame) ShowTab((current + 1) % tabButtons.Length);
        }

        /// <summary>마지막으로 보던 탭을 보인다 (탭은 켜질 때 지금 설정을 그린다).</summary>
        protected override void OnOpen()
        {
            ShowTab(current);
        }

        /// <summary>닫을 때 설정을 저장한다.</summary>
        protected override void OnClose()
        {
            Managers.Settings.Save();
        }

        /// <summary>탭 버튼을 누르면 클릭 소리를 내고 그 탭을 보인다.</summary>
        /// <param name="index">탭 번호</param>
        private void HandleTabClicked(int index)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            ShowTab(index);
        }

        /// <summary>닫기 버튼을 누르면 클릭 소리를 내고 창을 닫는다.</summary>
        private void HandleCloseClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            CloseSelf();
        }

        /// <summary>탭 하나만 켜고 버튼 색과 제목을 바꾼다.</summary>
        /// <param name="index">탭 번호</param>
        private void ShowTab(int index)
        {
            current = index;
            for (int i = 0; i < tabPanels.Length; i++)
            {
                tabPanels[i].SetActive(i == index);
                tabButtons[i].image.color = i == index ? selectedTabColor : normalTabColor;
            }
            tabTitle.text = tabButtons[index].GetComponentInChildren<TMP_Text>().text;
        }

        /// <summary>이 창 뒤에 켜진 팝업(확인 창 등)이 없는지 본다.</summary>
        /// <returns>맨 위 팝업인지</returns>
        private bool IsTopPopup()
        {
            Transform parent = transform.parent;
            for (int i = transform.GetSiblingIndex() + 1; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).gameObject.activeSelf) return false;
            }
            return true;
        }
    }
}

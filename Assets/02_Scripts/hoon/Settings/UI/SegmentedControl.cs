using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 버튼 여러 개 중 하나를 고르는 줄 부품, 고른 버튼만 강조색으로 칠한다
    public class SegmentedControl : MonoBehaviour
    {
        [SerializeField] private Button[] buttons;
        [SerializeField] private Color selectedColor = new Color(0.95f, 0.85f, 0.3f);   // 고른 버튼 바탕
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.08f);       // 안 고른 버튼 바탕
        [SerializeField] private Color selectedTextColor = new Color(0.08f, 0.09f, 0.12f);
        [SerializeField] private Color normalTextColor = new Color(0.8f, 0.82f, 0.86f);

        public event Action<int> OnSelected;

        /// <summary>버튼마다 클릭 이벤트를 연결한다.</summary>
        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => HandleClicked(index));
            }
        }

        /// <summary>버튼 클릭 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in buttons)
            {
                button.onClick.RemoveAllListeners();
            }
        }

        /// <summary>알림 없이 고른 버튼을 칠한다.</summary>
        /// <param name="index">고른 버튼 번호</param>
        public void Select(int index)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                bool selected = i == index;
                buttons[i].image.color = selected ? selectedColor : normalColor;
                TMP_Text label = buttons[i].GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.color = selected ? selectedTextColor : normalTextColor;
                }
            }
        }

        /// <summary>버튼 글자를 바꾸고 남는 버튼은 숨긴다.</summary>
        /// <param name="labels">앞 버튼부터 쓸 글자들, 버튼 수 이하</param>
        public void SetLabels(IReadOnlyList<string> labels)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].gameObject.SetActive(i < labels.Count);
                if (i < labels.Count)
                {
                    buttons[i].GetComponentInChildren<TMP_Text>(true).text = labels[i];
                }
            }
        }

        /// <summary>누른 버튼을 칠하고 골랐다고 알린다.</summary>
        /// <param name="index">누른 버튼 번호</param>
        private void HandleClicked(int index)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Select(index);
            OnSelected?.Invoke(index);
        }
    }
}

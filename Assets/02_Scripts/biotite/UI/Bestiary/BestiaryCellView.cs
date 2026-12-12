using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Enemies.UI
{
    // 몬스터 도감 목록 칸 하나, 본 몬스터는 그림·이름을, 못 본 몬스터는 검은 실루엣과 "???"를 그리고 누름을 알린다
    public class BestiaryCellView : MonoBehaviour
    {
        private const string UNKNOWN_NAME = "???";

        [SerializeField] private Button button;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private GameObject selectedFrame;   // 고른 칸 테두리

        public EnemyData Data { get; private set; }

        public event Action<BestiaryCellView> OnClicked;

        /// <summary>버튼 누름을 연결한다.</summary>
        private void Awake()
        {
            button.onClick.AddListener(HandleClicked);
        }

        /// <summary>버튼 연결을 해제한다.</summary>
        private void OnDestroy()
        {
            button.onClick.RemoveListener(HandleClicked);
        }

        /// <summary>몬스터를 본 상태에 맞춰 그린다.</summary>
        /// <param name="data">칸의 몬스터</param>
        /// <param name="seen">본 적이 있는지</param>
        public void Show(EnemyData data, bool seen)
        {
            Data = data;
            portrait.sprite = data.Portrait;
            portrait.enabled = data.Portrait != null;
            portrait.color = seen ? Color.white : Color.black;   // 못 본 몬스터는 실루엣
            nameText.text = seen ? data.DisplayName : UNKNOWN_NAME;
            button.interactable = seen;
        }

        /// <summary>고른 칸 테두리를 켜거나 끈다.</summary>
        /// <param name="selected">고른 칸인지</param>
        public void SetSelected(bool selected)
        {
            selectedFrame.SetActive(selected);
        }

        /// <summary>눌렸음을 알린다.</summary>
        private void HandleClicked()
        {
            OnClicked?.Invoke(this);
        }
    }
}

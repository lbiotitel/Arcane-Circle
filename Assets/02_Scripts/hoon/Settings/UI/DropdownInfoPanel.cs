using TMPro;
using UnityEngine;

namespace SettingsSystem.UI
{
    // 드롭다운 목록이 열려 있는 동안 마우스를 올리거나 고른 칸의 설명을 그 칸 왼쪽에 띄운다
    public class DropdownInfoPanel : MonoBehaviour
    {
        private const float GAP = 8f;   // 칸과 설명 창 사이 간격 (UI 픽셀)

        [SerializeField] private TMP_Dropdown dropdown;
        [SerializeField, TextArea] private string[] descriptions;   // 칸 순서대로 설명
        [SerializeField] private RectTransform panel;               // 오른쪽 가운데가 기준점인 설명 창
        [SerializeField] private TMP_Text text;

        /// <summary>목록이 닫히면 설명 창을 끈다.</summary>
        private void Update()
        {
            if (!dropdown.IsExpanded && panel.gameObject.activeSelf)
            {
                panel.gameObject.SetActive(false);
            }
        }

        /// <summary>칸의 설명을 그 칸 왼쪽에 띄운다.</summary>
        /// <param name="index">칸 번호</param>
        /// <param name="item">칸</param>
        public void Show(int index, RectTransform item)
        {
            text.text = descriptions[index];
            panel.gameObject.SetActive(true);
            Vector3[] corners = new Vector3[4];
            item.GetWorldCorners(corners);
            Vector3 leftMiddle = (corners[0] + corners[1]) * 0.5f;
            panel.position = leftMiddle + Vector3.left * GAP * panel.lossyScale.x;
        }
    }
}

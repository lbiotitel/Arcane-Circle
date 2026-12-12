using TMPro;
using UnityEngine;

namespace Stats.UI
{
    // 스탯 패널의 한 줄, 받은 이름과 값 글자만 그린다
    public class StatRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text valueText;

        /// <summary>스탯 이름을 쓴다.</summary>
        /// <param name="label">표시 이름</param>
        public void SetLabel(string label)
        {
            labelText.text = label;
        }

        /// <summary>스탯 값을 쓴다.</summary>
        /// <param name="value">형식을 맞춘 값 글자</param>
        public void SetValue(string value)
        {
            valueText.text = value;
        }
    }
}

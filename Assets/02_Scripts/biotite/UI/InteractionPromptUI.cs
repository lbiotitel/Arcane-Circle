using TMPro;
using UnityEngine;

// 화면 중앙 아래에 키캡과 상호작용 안내 문구를 보여 준다
public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    /// <summary>안내 문구를 정한다. null이면 숨긴다.</summary>
    /// <param name="value">안내 문구 (예: 줍기)</param>
    public void SetText(string value)
    {
        bool visible = !string.IsNullOrEmpty(value);
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        if (visible) label.text = value;
    }
}

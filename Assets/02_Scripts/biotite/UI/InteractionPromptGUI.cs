using UnityEngine;

// OnGUI로 화면 중앙 아래에 상호작용 키 안내를 표시한다
public class InteractionPromptGUI : MonoBehaviour
{
    private const string KEY_LABEL = "[F]";

    [SerializeField] private Vector2 size = new Vector2(160f, 30f);

    private string text;   // 안내 문구, null이면 숨김

    /// <summary>안내 문구를 정한다. null이면 숨긴다.</summary>
    /// <param name="value">안내 문구 (예: 줍기)</param>
    public void SetText(string value)
    {
        text = value;
    }

    /// <summary>문구가 있으면 화면 중앙 조금 아래에 안내 박스를 그린다.</summary>
    private void OnGUI()
    {
        if (string.IsNullOrEmpty(text)) return;
        Rect rect = new Rect((Screen.width - size.x) * 0.5f, Screen.height * 0.5f + 40f, size.x, size.y);
        GUI.Box(rect, $"{KEY_LABEL} {text}");
    }
}

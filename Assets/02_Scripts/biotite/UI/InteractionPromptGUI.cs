using UnityEngine;

// OnGUI로 화면 중앙 아래에 상호작용 키 안내를 표시한다
public class InteractionPromptGUI : MonoBehaviour
{
    [SerializeField] private string message = "[F] 줍기";
    [SerializeField] private Vector2 size = new Vector2(160f, 30f);

    private bool visible;

    /// <summary>안내를 보일지 정한다.</summary>
    /// <param name="value">보일지</param>
    public void SetVisible(bool value)
    {
        visible = value;
    }

    /// <summary>보일 때 화면 중앙 조금 아래에 안내 박스를 그린다.</summary>
    private void OnGUI()
    {
        if (!visible)
        {
            return;
        }
        Rect rect = new Rect((Screen.width - size.x) * 0.5f, Screen.height * 0.5f + 40f, size.x, size.y);
        GUI.Box(rect, message);
    }
}

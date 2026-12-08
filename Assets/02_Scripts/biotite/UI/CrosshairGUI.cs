using UnityEngine;

// OnGUI로 화면 중앙(카메라 레이캐스트 지점)에 점을 그린다
public class CrosshairGUI : MonoBehaviour
{
    [SerializeField] private float size = 4f;   // 점 한 변 길이 (픽셀)
    [SerializeField] private Color color = Color.white;

    private bool visible = true;

    /// <summary>점을 보일지 정한다.</summary>
    /// <param name="value">보일지</param>
    public void SetVisible(bool value)
    {
        visible = value;
    }

    /// <summary>보이는 상태면 화면 중앙에 점을 그린다.</summary>
    private void OnGUI()
    {
        if (!visible)
        {
            return;
        }
        Rect rect = new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f, size, size);
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}

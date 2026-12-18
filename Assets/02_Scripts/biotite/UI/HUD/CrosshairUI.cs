using UnityEngine;

// 화면 중앙의 조준점 이미지를 켜고 끄고, 마우스 커서를 크로스헤어로 바꾸거나 기본 화살표로 돌린다
public class CrosshairUI : MonoBehaviour
{
    [SerializeField] private Texture2D cursorTexture;   // 전투 중 마우스 커서로 쓸 크로스헤어 (텍스처 타입 Cursor)

    /// <summary>떠날 때 커서를 기본 화살표로 돌린다.</summary>
    private void OnDestroy()
    {
        SetCursorCrosshair(false);
    }

    /// <summary>조준점을 보일지 정한다.</summary>
    /// <param name="value">보일지</param>
    public void SetVisible(bool value)
    {
        if (gameObject.activeSelf != value) gameObject.SetActive(value);
    }

    /// <summary>마우스 커서를 가운데 기준 크로스헤어로 바꾸거나 기본 화살표로 돌린다.</summary>
    /// <param name="crosshair">크로스헤어로 바꿀지</param>
    public void SetCursorCrosshair(bool crosshair)
    {
        if (crosshair && cursorTexture != null) Cursor.SetCursor(cursorTexture, new Vector2(cursorTexture.width, cursorTexture.height) * 0.5f, CursorMode.Auto);
        else Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}

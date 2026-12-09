using UnityEngine;

// 화면 중앙의 조준점 이미지를 켜고 끈다
public class CrosshairUI : MonoBehaviour
{
    /// <summary>조준점을 보일지 정한다.</summary>
    /// <param name="value">보일지</param>
    public void SetVisible(bool value)
    {
        if (gameObject.activeSelf != value) gameObject.SetActive(value);
    }
}

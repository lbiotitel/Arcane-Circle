using UnityEngine;
using UnityEngine.UI;

// 화면 아래 중앙에 손에 든 물건 이름을 보여 준다
public class HeldItemLabel : MonoBehaviour
{
    [SerializeField] private Text label;

    /// <summary>이름을 쓰고 보이게 한다.</summary>
    /// <param name="displayName">든 물건 이름</param>
    public void Show(string displayName)
    {
        label.text = displayName;
        gameObject.SetActive(true);
    }

    /// <summary>표시를 숨긴다.</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }
}

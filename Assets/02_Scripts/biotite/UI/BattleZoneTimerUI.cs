using UnityEngine;
using UnityEngine.UI;

// 배틀존에서 순간이동까지 남은 시간을 막대와 숫자로 보여 준다
public class BattleZoneTimerUI : MonoBehaviour
{
    [SerializeField] private RectTransform fill;   // 남은 비율만큼 가로로 줄어드는 막대
    [SerializeField] private Text label;

    /// <summary>남은 시간을 막대와 숫자로 그리고 보이게 한다.</summary>
    /// <param name="remaining">순간이동까지 남은 시간 (초)</param>
    /// <param name="total">머물러야 하는 전체 시간 (초)</param>
    public void Show(float remaining, float total)
    {
        gameObject.SetActive(true);
        float ratio = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
        fill.anchorMax = new Vector2(ratio, 1f);
        label.text = $"텔레포트까지 {remaining:0.0}초";
    }

    /// <summary>표시를 숨긴다.</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }
}

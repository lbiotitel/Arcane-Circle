using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 하루 띠 위로 해·달 핸들을 움직이고 아래에 지난 날을 보여 준다
public class DayNightUI : MonoBehaviour
{
    [SerializeField] private RectTransform handle;   // 띠를 따라 움직이는 핸들 (앵커 x를 시각으로)
    [SerializeField] private Image icon;
    [SerializeField] private Sprite sunIcon;
    [SerializeField] private Sprite moonIcon;

    [SerializeField] private TMP_Text dayLabel;
    private int shownDays = -1;   // 날이 바뀔 때만 글자를 새로 만들려고 기억

    /// <summary>핸들 위치와 해·달 아이콘, 지난 날을 그린다.</summary>
    /// <param name="timeOfDay">하루 진행도 (0 = 자정, 1 = 다음 자정)</param>
    /// <param name="isDay">낮인지</param>
    /// <param name="daysPassed">지난 날 수</param>
    public void Show(float timeOfDay, bool isDay, int daysPassed)
    {
        handle.anchorMin = new Vector2(timeOfDay, handle.anchorMin.y);
        handle.anchorMax = new Vector2(timeOfDay, handle.anchorMax.y);
        Sprite sprite = isDay ? sunIcon : moonIcon;
        if (icon.sprite != sprite) icon.sprite = sprite;
        if (daysPassed == shownDays) return;
        shownDays = daysPassed;
        dayLabel.text = $"{daysPassed + 1}일";   // 처음은 1일
    }
}

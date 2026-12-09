using DG.Tweening;
using TMPro;
using UnityEngine;

// 황금·보스 대상이 사라지기까지 남은 시간을 제목 글자와 막대·숫자로 보여 준다
public class FeverTimerUI : MonoBehaviour
{
    private const float PULSE_SCALE = 1.15f;     // "Fever!" 글자가 커지는 배율
    private const float PULSE_DURATION = 0.35f;  // 한 번 커졌다 돌아오는 절반 시간 (초)

    [SerializeField] private Transform title;      // 제목 글자 ("Fever!", "BOSS"), 보이는 동안 두근거린다
    private TMP_Text titleLabel;

    [SerializeField] private RectTransform fill;   // 남은 비율만큼 가로로 줄어드는 막대
    [SerializeField] private TMP_Text label;

    /// <summary>보이기 시작하면 "Fever!" 글자를 반복해서 두근거리게 한다.</summary>
    private void OnEnable()
    {
        title.localScale = Vector3.one;
        title.DOScale(PULSE_SCALE, PULSE_DURATION).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
    }

    /// <summary>숨겨지면 두근거림을 멈춘다.</summary>
    private void OnDisable()
    {
        title.DOKill();
    }

    /// <summary>제목 글자를 찾아 둔다.</summary>
    private void Awake()
    {
        titleLabel = title.GetComponent<TMP_Text>();
    }

    /// <summary>제목과 남은 시간을 막대와 숫자로 그리고 보이게 한다.</summary>
    /// <param name="titleText">제목 글자</param>
    /// <param name="remaining">사라지기까지 남은 시간 (초)</param>
    /// <param name="total">전체 제한 시간 (초)</param>
    public void Show(string titleText, float remaining, float total)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (titleLabel != null && titleLabel.text != titleText) titleLabel.text = titleText;
        float ratio = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
        fill.anchorMax = new Vector2(ratio, 1f);
        label.text = $"{Mathf.Max(0f, remaining):0.0}초";
    }

    /// <summary>표시를 숨긴다.</summary>
    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}

using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 현재 대상의 이름과 체력을 앞·뒤 슬라이더 두 개와 "현재 / 최대" 숫자로 보여 주고, 막대 밑에 남은 시간을 쓴다
public class TargetHpUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameLabel;   // 막대 위 대상 이름

    [SerializeField] private Slider frontSlider;                 // 맞으면 바로 줄어드는 막대
    [SerializeField] private Slider trailSlider;                 // 잠시 멈췄다 따라 내려오는 막대
    [SerializeField, Min(0f)] private float trailDelay = 0.5f;     // 마지막 피격 후 따라가기 시작할 때까지 (초)
    [SerializeField, Min(0f)] private float trailDuration = 0.4f;  // 따라 내려오는 시간 (초)

    [SerializeField] private TMP_Text label;

    [SerializeField] private TMP_Text timeLabel;   // 막대 밑 남은 시간

    [SerializeField] private TMP_Text bossPromptLabel;   // 막대 밑 "보스 도전 [R]" 안내

    /// <summary>숨겨지면 따라가던 트윈을 멈춘다.</summary>
    private void OnDisable()
    {
        trailSlider.DOKill();
    }

    /// <summary>새 대상의 이름을 쓰고 체력으로 두 막대를 바로 맞춘 뒤 보이게 한다.</summary>
    /// <param name="displayName">대상 이름</param>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void Show(string displayName, double hp, double maxHp)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        nameLabel.text = displayName;
        float ratio = GetRatio(hp, maxHp);
        trailSlider.DOKill();
        frontSlider.value = ratio;
        trailSlider.value = ratio;
        SetLabel(hp, maxHp);
    }

    /// <summary>앞 막대는 바로 줄이고, 뒤 막대는 피격이 멈춘 뒤 따라 내려오게 한다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void SetHp(double hp, double maxHp)
    {
        float ratio = GetRatio(hp, maxHp);
        frontSlider.value = ratio;
        trailSlider.DOKill();   // 맞을 때마다 대기 시간을 다시 잰다
        DOTween.To(() => trailSlider.value, v => trailSlider.value = v, ratio, trailDuration)
            .SetTarget(trailSlider).SetDelay(trailDelay).SetEase(Ease.OutQuad);
        SetLabel(hp, maxHp);
    }

    /// <summary>막대 밑에 남은 시간을 쓴다. 0 이하면 숨긴다.</summary>
    /// <param name="remaining">남은 시간 (초), 제한이 없으면 0</param>
    public void SetTime(float remaining)
    {
        bool visible = remaining > 0f;
        if (timeLabel.gameObject.activeSelf != visible) timeLabel.gameObject.SetActive(visible);
        if (visible) timeLabel.text = $"남은 시간 {remaining:0.0}초";
    }

    /// <summary>막대 밑 보스 안내 글자를 쓴다. 비우면 숨긴다.</summary>
    /// <param name="text">안내 글자, null이나 빈 문자열이면 숨김</param>
    public void SetBossPrompt(string text)
    {
        bool visible = !string.IsNullOrEmpty(text);
        if (bossPromptLabel.gameObject.activeSelf != visible) bossPromptLabel.gameObject.SetActive(visible);
        if (visible && bossPromptLabel.text != text) bossPromptLabel.text = text;
    }

    /// <summary>표시를 숨긴다.</summary>
    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    /// <summary>체력 비율을 0~1로 구한다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    /// <returns>남은 체력 비율</returns>
    private float GetRatio(double hp, double maxHp)
    {
        return maxHp > 0d ? Mathf.Clamp01((float)(hp / maxHp)) : 0f;
    }

    /// <summary>체력을 한글 단위로 줄여 쓴다 (예: 1억 2345만 / 3억).</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    private void SetLabel(double hp, double maxHp)
    {
        label.text = $"{NumberFormatter.ToKorean(hp)} / {NumberFormatter.ToKorean(maxHp)}";
    }
}

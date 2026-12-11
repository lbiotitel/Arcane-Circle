using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 픽셀 체력 막대 하나, 맞으면 앞 막대가 바로 줄고 흰 잔상 막대가 잠시 뒤 따라 내려오며 "현재 / 최대"를 보인다
public class HpBarView : MonoBehaviour
{
    [SerializeField] private Image front;   // Filled·Horizontal, 바로 줄어드는 막대
    [SerializeField] private Image trail;   // Filled·Horizontal, 따라 내려오는 잔상 막대
    [SerializeField, Min(0f)] private float trailDelay = 0.5f;     // 마지막 피격 후 따라가기 시작할 때까지 (초)
    [SerializeField, Min(0f)] private float trailDuration = 0.4f;  // 따라 내려오는 시간 (초)

    [SerializeField] private TMP_Text label;   // "현재 / 최대", 비우면 표시 안 함

    /// <summary>꺼질 때 잔상 연출을 멈춘다.</summary>
    private void OnDisable()
    {
        trail.DOKill();
    }

    /// <summary>연출 없이 바로 그린다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void Snap(double hp, double maxHp)
    {
        float ratio = GetRatio(hp, maxHp);
        trail.DOKill();
        front.fillAmount = ratio;
        trail.fillAmount = ratio;
        SetLabel(hp, maxHp);
    }

    /// <summary>앞 막대는 바로, 잔상은 잠시 뒤 따라가게 그린다. 늘어나면 잔상도 바로 맞춘다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void SetHp(double hp, double maxHp)
    {
        float ratio = GetRatio(hp, maxHp);
        front.fillAmount = ratio;
        trail.DOKill();   // 맞을 때마다 대기 시간을 다시 잰다
        if (ratio >= trail.fillAmount) trail.fillAmount = ratio;
        else DOTween.To(() => trail.fillAmount, v => trail.fillAmount = v, ratio, trailDuration).SetTarget(trail).SetDelay(trailDelay).SetEase(Ease.OutQuad);
        SetLabel(hp, maxHp);
    }

    /// <summary>최대 체력에 대한 비율을 0~1로 구한다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    /// <returns>비율</returns>
    private static float GetRatio(double hp, double maxHp)
    {
        return maxHp > 0d ? Mathf.Clamp01((float)(hp / maxHp)) : 0f;
    }

    /// <summary>숫자 표시를 갱신한다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    private void SetLabel(double hp, double maxHp)
    {
        if (label != null) label.text = $"{NumberFormatter.ToKorean(hp)} / {NumberFormatter.ToKorean(maxHp)}";
    }
}

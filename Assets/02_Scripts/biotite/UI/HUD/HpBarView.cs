using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 픽셀 체력 막대 하나 (플레이어·보스·적 공통), 맞으면 앞 막대가 바로 줄고 흰 잔상이 잠시 뒤 따라 줄어들며 "현재 / 최대"를 보인다
public class HpBarView : MonoBehaviour
{
    [SerializeField] private Image front;   // Filled·Horizontal, 바로 줄어드는 막대
    [SerializeField] private Image trail;   // Filled·Horizontal, 따라 줄어드는 잔상 막대
    [SerializeField, Min(0f)] private float trailDelay = 0.5f;   // 마지막 피격 후 잔상이 줄기 시작할 때까지 (초)
    [SerializeField, Min(0.01f)] private float trailSpeed = 1f;  // 잔상이 줄어드는 속도 (초당 막대 비율)
    [SerializeField] private Image shield;  // Filled·Horizontal, 체력 위에 겹치는 보호막 막대, 비우면 표시 안 함
    private double shownHp;
    private double shownMaxHp;
    private double shownShield;
    private float trailWaitUntil;   // 이 시각이 지나야 잔상이 줄어든다

    [SerializeField] private TMP_Text label;   // "현재 / 최대", 현재는 올려서 0이면 죽은 것만 보인다, 비우면 표시 안 함

    /// <summary>대기가 끝났으면 잔상을 앞 막대까지 일정한 속도로 줄인다.</summary>
    private void Update()
    {
        if (trail.fillAmount <= front.fillAmount || Time.time < trailWaitUntil) return;
        trail.fillAmount = Mathf.MoveTowards(trail.fillAmount, front.fillAmount, trailSpeed * Time.deltaTime);
    }

    /// <summary>연출 없이 바로 그린다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void Snap(double hp, double maxHp)
    {
        float ratio = GetRatio(hp, maxHp);
        front.fillAmount = ratio;
        trail.fillAmount = ratio;
        SetLabel(hp, maxHp);
    }

    /// <summary>보호막을 체력 위에 겹쳐 그리고 숫자 뒤에 더한다.</summary>
    /// <param name="amount">보호막 양</param>
    public void SetShield(double amount)
    {
        shownShield = amount;
        if (shield != null) shield.fillAmount = GetRatio(amount, shownMaxHp);
        SetLabel(shownHp, shownMaxHp);
    }

    /// <summary>앞 막대는 바로 그린다. 잔상이 따라잡은 상태에서 줄었을 때만 대기를 세고, 앞 막대가 잔상을 넘으면 잔상도 맞춘다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void SetHp(double hp, double maxHp)
    {
        float ratio = GetRatio(hp, maxHp);
        if (ratio < front.fillAmount && trail.fillAmount <= front.fillAmount) trailWaitUntil = Time.time + trailDelay;   // 이미 기다리거나 줄어드는 중이면 대기를 다시 세지 않는다 (연타에도 잔상이 내려간다)
        front.fillAmount = ratio;
        if (trail.fillAmount < ratio) trail.fillAmount = ratio;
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
        shownHp = hp;
        shownMaxHp = maxHp;
        string extra = shownShield > 0d ? $" <color=#9AD8FF>+{NumberFormatter.ToKorean(System.Math.Ceiling(shownShield))}</color>" : string.Empty;
        if (label != null) label.text = $"{NumberFormatter.ToKorean(System.Math.Ceiling(hp))} / {NumberFormatter.ToKorean(maxHp)}{extra}";
    }
}

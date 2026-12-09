using System;
using Combat;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 풀링되는 화면 데미지 숫자, 맞은 곳의 화면 좌표에서 떠오르다 사라진 뒤 반납을 알린다
public class DamageText : MonoBehaviour
{
    [SerializeField] private Text label;
    [SerializeField] private float riseHeight = 80f;    // 떠오르는 높이 (기준 해상도 px)
    [SerializeField] private float jitterX = 30f;       // 겹치지 않게 좌우로 흔드는 폭 (기준 해상도 px)
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color critColor = new Color(1f, 0.85f, 0.2f);

    private static readonly string[] units ={ "", "만", "억", "조", "경", "해", "자", "양", "구" };   // 4자리마다 붙는 한글 단위

    private Vector3 baseScale;

    /// <summary>프리팹 크기를 기억한다.</summary>
    private void Awake()
    {
        baseScale = transform.localScale;
    }

    /// <summary>화면 좌표에 피해량을 띄우고, 연출이 끝나면 onFinished로 자신을 돌려준다.</summary>
    /// <param name="screenPosition">띄울 화면 좌표 (px)</param>
    /// <param name="result">표시할 피해 결과</param>
    /// <param name="onFinished">연출이 끝났을 때 호출 (풀 반납)</param>
    public void Play(Vector2 screenPosition, DamageResult result, Action<DamageText> onFinished)
    {
        transform.DOKill();
        label.DOKill();
        float canvasScale = transform.lossyScale.y / Mathf.Max(baseScale.y, 0.0001f);   // 기준 해상도 px → 실제 화면 px
        transform.position = screenPosition + Vector2.right * UnityEngine.Random.Range(-jitterX, jitterX) * canvasScale;
        transform.localScale = baseScale * (result.IsCritical ? 1.5f : 1f);
        label.text = FormatAmount(result.Amount);
        label.color = result.IsCritical ? critColor : normalColor;

        Sequence sequence = DOTween.Sequence().SetTarget(transform);
        sequence.Append(transform.DOMoveY(transform.position.y + riseHeight * canvasScale, duration).SetEase(Ease.OutQuad));   // 끝까지 천천히 올라간다
        sequence.Insert(duration * 0.2f, DOTween.ToAlpha(() => label.color, color => label.color = color, 0f, duration * 0.8f).SetTarget(label));   // 올라가는 동안 흐려진다
        if (result.IsCritical)
        {
            sequence.Insert(0f, transform.DOPunchScale(baseScale * 0.5f, 0.25f, 6, 0.6f));
        }
        sequence.OnComplete(() => onFinished(this));
    }

    /// <summary>1만 미만은 그대로, 이상은 가장 큰 한글 단위에 정수만 붙여 만든다 (예: 100만).</summary>
    /// <param name="amount">표시할 피해량</param>
    /// <returns>표시 문자열</returns>
    private static string FormatAmount(double amount)
    {
        if (amount < 10000d) return amount.ToString("N0");
        int unit = 0;
        double scaled = amount;
        while (scaled >= 10000d && unit < units.Length - 1)
        {
            scaled /= 10000d;
            unit++;
        }
        if (scaled >= 10000d) return amount.ToString("0.0e0");
        return $"{Math.Floor(scaled)}{units[unit]}";
    }
}

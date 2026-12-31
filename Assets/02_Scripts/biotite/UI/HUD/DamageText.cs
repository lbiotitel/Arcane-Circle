using System;
using Combat;
using DG.Tweening;
using TMPro;
using UnityEngine;

// 풀링되는 화면 데미지 숫자, 맞은 곳의 화면 좌표에서 떠오르다 사라진 뒤 반납을 알린다
public class DamageText : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private float riseHeight = 80f;    // 떠오르는 높이 (기준 해상도 px)
    [SerializeField] private float jitterX = 30f;       // 겹치지 않게 좌우로 흔드는 폭 (기준 해상도 px)
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color critColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color playerHitColor = new Color(1f, 0.25f, 0.2f);   // 플레이어가 맞은 피해
    [SerializeField] private Color burnColor = new Color(1f, 0.5f, 0.15f);
    [SerializeField] private Color poisonColor = new Color(0.75f, 0.4f, 1f);

    [SerializeField] private float hitJumpPower = 25f;    // 맞은 피해가 위로 튀는 높이 (기준 해상도 px)
    [SerializeField] private float hitFallHeight = 90f;   // 튄 뒤 떨어지는 거리 (기준 해상도 px)
    [SerializeField] private float hitSpreadX = 70f;      // 떨어지며 좌우로 흩어지는 최대 폭 (기준 해상도 px)

    private Vector3 baseScale;

    /// <summary>프리팹 크기를 기억한다.</summary>
    private void Awake()
    {
        baseScale = transform.localScale;
    }

    /// <summary>화면 좌표에 피해량을 띄우고, 연출이 끝나면 onFinished로 자신을 돌려준다.</summary>
    /// <param name="screenPosition">띄울 화면 좌표 (px)</param>
    /// <param name="result">표시할 피해 결과</param>
    /// <param name="playerHit">플레이어가 맞은 피해인지 (빨강, 앞에 -)</param>
    /// <param name="scale">숫자 크기와 움직이는 거리 비율</param>
    /// <param name="onFinished">연출이 끝났을 때 호출 (풀 반납)</param>
    public void Play(Vector2 screenPosition, DamageResult result, bool playerHit, float scale, Action<DamageText> onFinished)
    {
        transform.DOKill();
        label.DOKill();
        transform.localScale = baseScale;   // 지난번 크기가 남아 있으면 아래 비율이 틀어진다
        float canvasScale = transform.lossyScale.y / Mathf.Max(baseScale.y, 0.0001f) * scale;   // 기준 해상도 px → 실제 화면 px
        float jitter = playerHit ? 0f : UnityEngine.Random.Range(-jitterX, jitterX);   // 맞은 피해는 떨어지며 흩어지므로 시작은 가운데
        transform.position = screenPosition + Vector2.right * jitter * canvasScale;
        transform.localScale = baseScale * (result.IsCritical ? 1.5f * scale : scale);
        string amount = Format(result.Amount);
        label.text = playerHit ? "-" + amount : amount;
        label.color = GetColor(result, playerHit);

        Sequence sequence = DOTween.Sequence().SetTarget(transform);
        if (playerHit)
        {
            Vector3 end = transform.position + new Vector3(UnityEngine.Random.Range(-hitSpreadX, hitSpreadX), -hitFallHeight, 0f) * canvasScale;
            sequence.Append(transform.DOJump(end, hitJumpPower * canvasScale, 1, duration));   // 살짝 튀었다가 옆으로 떨어진다
        }
        else
        {
            sequence.Append(transform.DOMoveY(transform.position.y + riseHeight * canvasScale, duration).SetEase(Ease.OutQuad));   // 끝까지 천천히 올라간다
        }
        sequence.Insert(duration * 0.2f, DOTween.ToAlpha(() => label.color, color => label.color = color, 0f, duration * 0.8f).SetTarget(label));   // 움직이는 동안 흐려진다
        if (result.IsCritical)
        {
            sequence.Insert(0f, transform.DOPunchScale(baseScale * (0.5f * scale), 0.25f, 6, 0.6f));
        }
        sequence.OnComplete(() => onFinished(this));
    }

    /// <summary>피해량을 소수 없이 적는다, 1보다 작은 피해도 1로 보인다.</summary>
    /// <param name="amount">피해량</param>
    /// <returns>화면에 띄울 숫자</returns>
    public static string Format(double amount)
    {
        return NumberFormatter.ToKorean(Math.Max(1d, Math.Round(amount, MidpointRounding.AwayFromZero)));
    }

    /// <summary>화상·독이면 그 색, 아니면 맞은 편과 크리티컬로 색을 고른다.</summary>
    /// <param name="result">표시할 피해 결과</param>
    /// <param name="playerHit">플레이어가 맞은 피해인지</param>
    /// <returns>글자색</returns>
    private Color GetColor(DamageResult result, bool playerHit)
    {
        if (result.Kind == EDamageKind.Burn) return burnColor;
        if (result.Kind == EDamageKind.Poison) return poisonColor;
        if (playerHit) return playerHitColor;
        return result.IsCritical ? critColor : normalColor;
    }
}

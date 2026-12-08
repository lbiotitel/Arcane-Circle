using System;
using Combat;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 풀링되는 월드 데미지 숫자, 카메라를 보며 떠오르다 사라진 뒤 반납을 알린다
public class DamageText : MonoBehaviour
{
    [SerializeField] private Text label;
    [SerializeField] private float riseHeight = 1f;
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private float towardCamera = 0.8f;   // 대상에서 카메라 쪽으로 띄울 거리 (m)
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color critColor = new Color(1f, 0.85f, 0.2f);

    private Vector3 baseScale;

    /// <summary>프리팹 크기를 기억한다.</summary>
    private void Awake()
    {
        baseScale = transform.localScale;
    }

    /// <summary>위치에 피해량을 띄우고, 연출이 끝나면 onFinished로 자신을 돌려준다.</summary>
    /// <param name="position">띄울 월드 위치</param>
    /// <param name="result">표시할 피해 결과</param>
    /// <param name="onFinished">연출이 끝났을 때 호출 (풀 반납)</param>
    public void Play(Vector3 position, DamageResult result, Action<DamageText> onFinished)
    {
        transform.DOKill();
        label.DOKill();
        Transform cam = Camera.main.transform;
        transform.position = position - cam.forward * towardCamera + cam.right * UnityEngine.Random.Range(-0.3f, 0.3f);   // 대상 속에 묻히지 않게 카메라 쪽으로 당긴다
        transform.rotation = cam.rotation;
        transform.localScale = baseScale * (result.IsCritical ? 1.5f : 1f);
        label.text = result.Amount.ToString("N0");
        label.color = result.IsCritical ? critColor : normalColor;

        Sequence sequence = DOTween.Sequence().SetTarget(transform);
        sequence.Append(transform.DOMoveY(transform.position.y + riseHeight, duration).SetEase(Ease.OutCubic));
        sequence.Insert(duration * 0.5f, DOTween.ToAlpha(() => label.color, color => label.color = color, 0f, duration * 0.5f).SetTarget(label));
        if (result.IsCritical)
        {
            sequence.Insert(0f, transform.DOPunchScale(baseScale * 0.5f, 0.25f, 6, 0.6f));
        }
        sequence.OnComplete(() => onFinished(this));
    }
}

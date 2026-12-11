using DG.Tweening;
using TMPro;
using UnityEngine;

// 화면 위쪽 가운데에 "방 n / 10 · 종류" 표지판을 잠깐 내려 보였다가 사라지게 한다
public class RoomBannerUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform panel;   // 내려오는 표지판
    [SerializeField] private TMP_Text label;

    [SerializeField, Min(0f)] private float dropDistance = 40f;   // 위에서 내려오는 거리 (UI 단위)
    [SerializeField, Min(0f)] private float fadeIn = 0.3f;
    [SerializeField, Min(0f)] private float hold = 2.5f;
    [SerializeField, Min(0f)] private float fadeOut = 0.5f;

    private Vector2 restPosition;   // 다 내려왔을 때 위치
    private Sequence sequence;

    /// <summary>제자리 위치를 기억하고 숨긴다.</summary>
    private void Awake()
    {
        restPosition = panel.anchoredPosition;
        group.alpha = 0f;
    }

    /// <summary>연출을 멈춘다.</summary>
    private void OnDestroy()
    {
        sequence?.Kill();
    }

    /// <summary>글자를 쓰고 위에서 내려오며 나타났다가 잠시 뒤 사라진다. 보이는 중이면 처음부터 다시 한다.</summary>
    /// <param name="text">표지판 글자</param>
    public void Show(string text)
    {
        label.text = text;
        sequence?.Kill();
        group.alpha = 0f;
        panel.anchoredPosition = restPosition + Vector2.up * dropDistance;
        sequence = DOTween.Sequence()
            .Append(DOTween.To(() => group.alpha, a => group.alpha = a, 1f, fadeIn))
            .Join(DOTween.To(() => panel.anchoredPosition, p => panel.anchoredPosition = p, restPosition, fadeIn).SetEase(Ease.OutBack))
            .AppendInterval(hold)
            .Append(DOTween.To(() => group.alpha, a => group.alpha = a, 0f, fadeOut));
    }
}

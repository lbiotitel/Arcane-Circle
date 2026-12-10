using UnityEngine;

// 적 머리 위 작은 체력 막대, 처음 맞기 전에는 숨기고 남은 비율만큼 채움 스프라이트를 가로로 줄인다, 카메라를 향해 기운 스프라이트의 머리 위에 맞춰 선다
public class EnemyHpBar : MonoBehaviour
{
    [SerializeField] private SpriteRenderer fill;   // 왼쪽 끝을 고정한 채 줄어드는 채움 (Sliced)
    private float fullWidth;                        // 가득 찼을 때 채움 너비

    private Transform anchor;   // 발 위치 (적 루트)
    private float height;       // 발에서 막대까지 높이 (루트 크기 1 기준, m)

    /// <summary>가득 찼을 때 너비를 기억한다.</summary>
    private void Awake()
    {
        fullWidth = fill.size.x;
    }

    /// <summary>발 위치와 막대 높이를 정한다.</summary>
    /// <param name="feet">발 위치 (적 루트)</param>
    /// <param name="barHeight">발에서 막대까지 높이 (루트 크기 1 기준, m)</param>
    public void SetAnchor(Transform feet, float barHeight)
    {
        anchor = feet;
        height = barHeight;
    }

    /// <summary>스프라이트처럼 카메라 위쪽 방향으로 기운 머리 위에 막대를 둔다.</summary>
    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (anchor == null || cam == null) return;
        transform.position = anchor.position + cam.transform.up * (height * anchor.lossyScale.y);
    }

    /// <summary>막대를 숨긴다 (새로 세우거나 자기 막대를 쓰지 않을 때).</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>막대를 보이고 남은 비율만큼 채운다 (가운데 피벗이라 줄어든 만큼 왼쪽으로 옮겨 왼쪽 끝을 맞춘다).</summary>
    /// <param name="ratio">남은 체력 비율 (0~1)</param>
    public void SetRatio(float ratio)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        float width = fullWidth * Mathf.Clamp01(ratio);
        fill.size = new Vector2(width, fill.size.y);
        fill.transform.localPosition = new Vector3((width - fullWidth) * 0.5f, 0f, 0f);
    }
}

using UnityEngine;

// 적 머리 위 작은 체력 막대, 처음 맞기 전에는 숨기고 맞으면 채움이 바로 줄고 흰 잔상이 잠시 뒤 따라 줄어든다, 카메라를 향해 기운 스프라이트의 머리 위에 맞춰 선다
public class EnemyHpBar : MonoBehaviour
{
    [SerializeField] private SpriteRenderer fill;   // 왼쪽 끝을 고정한 채 줄어드는 채움 (Sliced)
    private float fullWidth;                        // 가득 찼을 때 채움 너비

    [SerializeField] private SpriteRenderer trail;   // 채움 뒤에서 따라 줄어드는 잔상 (Sliced), 비우면 잔상 없음
    [SerializeField, Min(0f)] private float trailDelay = 0.5f;   // 마지막 피격 후 잔상이 줄기 시작할 때까지 (초)
    [SerializeField, Min(0.01f)] private float trailSpeed = 1f;  // 잔상이 줄어드는 속도 (초당 막대 비율)
    private float ratio = 1f;        // 지금 채움 비율
    private float trailRatio = 1f;   // 지금 잔상 비율
    private float trailWaitUntil;    // 이 시각이 지나야 잔상이 줄어든다

    private Transform anchor;   // 발 위치 (적 루트)
    private float height;       // 발에서 막대까지 높이 (루트 크기 1 기준, m)

    /// <summary>가득 찼을 때 너비를 기억한다.</summary>
    private void Awake()
    {
        fullWidth = fill.size.x;
    }

    /// <summary>대기가 끝났으면 잔상을 채움까지 일정한 속도로 줄인다.</summary>
    private void Update()
    {
        if (trail == null || trailRatio <= ratio || Time.time < trailWaitUntil) return;
        trailRatio = Mathf.MoveTowards(trailRatio, ratio, trailSpeed * Time.deltaTime);
        Draw(trail, trailRatio);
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

    /// <summary>막대를 숨기고 채움·잔상을 가득 찬 상태로 되돌린다 (새로 세우거나 자기 막대를 쓰지 않을 때).</summary>
    public void Hide()
    {
        ratio = 1f;
        trailRatio = 1f;
        if (fullWidth > 0f)   // Awake 전(한 번도 켜지지 않음)이면 이미 가득 찬 모양 그대로다
        {
            Draw(fill, 1f);
            if (trail != null) Draw(trail, 1f);
        }
        gameObject.SetActive(false);
    }

    /// <summary>막대를 보이고 채움을 바로 줄인다. 줄었으면 잔상 대기를 다시 세고, 늘었으면 잔상도 맞춘다.</summary>
    /// <param name="value">남은 체력 비율 (0~1)</param>
    public void SetRatio(float value)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        value = Mathf.Clamp01(value);
        if (value < ratio) trailWaitUntil = Time.time + trailDelay;
        ratio = value;
        Draw(fill, ratio);
        if (trail != null && trailRatio < ratio)
        {
            trailRatio = ratio;
            Draw(trail, trailRatio);
        }
    }

    /// <summary>막대 하나를 비율만큼 그린다 (가운데 피벗이라 줄어든 만큼 왼쪽으로 옮겨 왼쪽 끝을 맞춘다).</summary>
    /// <param name="bar">그릴 막대</param>
    /// <param name="value">채울 비율 (0~1)</param>
    private void Draw(SpriteRenderer bar, float value)
    {
        float width = fullWidth * value;
        bar.size = new Vector2(width, bar.size.y);
        bar.transform.localPosition = new Vector3((width - fullWidth) * 0.5f, 0f, bar.transform.localPosition.z);
    }
}

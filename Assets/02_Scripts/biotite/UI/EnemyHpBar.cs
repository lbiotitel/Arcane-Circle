using UnityEngine;

// 적 머리 위 작은 체력 막대, 처음 맞기 전에는 숨기고 그리기는 플레이어와 같은 HpBarView에 맡긴다, 카메라를 향해 머리 위에 선다
public class EnemyHpBar : MonoBehaviour
{
    [SerializeField] private HpBarView view;   // World Space 캔버스 안의 체력 막대

    private Transform anchor;   // 발 위치 (적 루트)
    private float height;       // 발에서 막대까지 높이 (루트 크기 1 기준, m)

    /// <summary>발 위치와 막대 높이를 정한다.</summary>
    /// <param name="feet">발 위치 (적 루트)</param>
    /// <param name="barHeight">발에서 막대까지 높이 (루트 크기 1 기준, m)</param>
    public void SetAnchor(Transform feet, float barHeight)
    {
        anchor = feet;
        height = barHeight;
    }

    /// <summary>카메라 위쪽 방향으로 기운 머리 위에 두고 카메라와 같은 방향을 보게 한다.</summary>
    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (anchor == null || cam == null) return;
        transform.SetPositionAndRotation(anchor.position + cam.transform.up * (height * anchor.lossyScale.y), cam.transform.rotation);
    }

    /// <summary>막대를 숨긴다 (새로 세우거나 자기 막대를 쓰지 않을 때).</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>숨겨져 있었으면 보이며 바로 맞추고, 보이는 중이면 잔상 연출로 그린다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void SetHp(double hp, double maxHp)
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            view.Snap(maxHp, maxHp);   // 처음 맞은 순간은 가득 찬 막대에서 줄어들게
        }
        view.SetHp(hp, maxHp);
    }
}

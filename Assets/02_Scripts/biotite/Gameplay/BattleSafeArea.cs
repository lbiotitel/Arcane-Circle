using UnityEngine;

// 파괴의 방 문 앞 안전 구역, 들어오면 전투 모드를 풀고 파괴의 방 안으로 나가면 전투 모드로 바꾼다
[RequireComponent(typeof(Collider))]
public class BattleSafeArea : MonoBehaviour
{
    [SerializeField] private Collider battleField;   // 파괴의 방 전체를 덮는 영역, 이 안으로 나갔을 때만 전투 모드

    /// <summary>플레이어가 들어오면 전투 모드를 푼다.</summary>
    /// <param name="other">구역에 들어온 콜라이더</param>
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Player player)) player.SetBattle(false);
    }

    /// <summary>플레이어가 파괴의 방 안으로 나가면 전투 모드로 바꾼다 (문으로 순간이동해 나간 경우는 무시).</summary>
    /// <param name="other">구역에서 나간 콜라이더</param>
    private void OnTriggerExit(Collider other)
    {
        if (!other.TryGetComponent(out Player player)) return;
        if (battleField.bounds.Contains(player.transform.position)) player.SetBattle(true);
    }
}

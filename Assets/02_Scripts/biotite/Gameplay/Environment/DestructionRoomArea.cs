using GameEvents;
using UnityEngine;

// 파괴의 방 전체를 덮는 트리거, 플레이어가 들어오거나 나가면 알린다
[RequireComponent(typeof(Collider))]
public class DestructionRoomArea : MonoBehaviour
{
    private Collider area;
    private Transform playerInside;   // 방 안에 있는 플레이어, 없으면 null

    /// <summary>영역 콜라이더를 가져온다.</summary>
    private void Awake()
    {
        area = GetComponent<Collider>();
    }

    /// <summary>플레이어가 방에 들어왔음을 알린다.</summary>
    /// <param name="other">구역에 들어온 콜라이더</param>
    private void OnTriggerEnter(Collider other)
    {
        if (playerInside != null || !other.TryGetComponent(out Player player)) return;
        playerInside = player.transform;
        Managers.Event.Publish(new DestructionRoomChangedEvent { IsInside = true });
    }

    /// <summary>방 안에 있던 플레이어가 영역 밖에 있으면 나갔다고 알린다 (순간이동은 콜라이더를 꺼서 OnTriggerExit가 오지 않는다).</summary>
    private void Update()
    {
        if (playerInside == null) return;
        Vector3 position = playerInside.position;
        position.y = area.bounds.center.y;   // 발밑 높이가 바닥 경계에 걸려도 방 안으로 본다
        if (area.bounds.Contains(position)) return;
        playerInside = null;
        Managers.Event.Publish(new DestructionRoomChangedEvent { IsInside = false });
    }
}

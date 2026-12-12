using UnityEngine;

// 플레이어가 들어오면 연결된 문 앞 도착 지점으로 바로 순간이동시키는 문, 전투 포탈이면 배틀씬을 올려 달라고 요청한다
[RequireComponent(typeof(Collider))]
public class TeleportDoor : MonoBehaviour
{
    [SerializeField] private TeleportDoor linkedDoor;   // 순간이동할 상대 문
    [SerializeField] private Transform exitPoint;       // 이 문으로 도착한 플레이어가 서는 곳 (문 트리거 밖)
    [SerializeField] private bool battlePortal;          // 켜면 이동 대신 배틀씬을 올려 달라고 요청한다

    /// <summary>잠기지 않았고 전투 중이 아닌 플레이어가 들어오면, 전투 포탈이면 전투 진입을 요청하고 아니면 상대 문으로 이동시킨다.</summary>
    /// <param name="other">문에 들어온 콜라이더</param>
    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out Player player) || player.IsLocked || player.IsBattle) return;
        if (battlePortal) Managers.Event.Publish(new GameEvents.BattleEnterRequestedEvent());
        else if (linkedDoor != null) player.Teleport(linkedDoor.exitPoint.position);
    }
}

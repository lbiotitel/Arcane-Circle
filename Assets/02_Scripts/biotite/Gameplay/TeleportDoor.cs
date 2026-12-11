using UnityEngine;

// 플레이어가 들어오면 연결된 문 앞 도착 지점으로 바로 순간이동시키는 문
[RequireComponent(typeof(Collider))]
public class TeleportDoor : MonoBehaviour
{
    [SerializeField] private TeleportDoor linkedDoor;   // 순간이동할 상대 문
    [SerializeField] private Transform exitPoint;       // 이 문으로 도착한 플레이어가 서는 곳 (문 트리거 밖)
    [SerializeField] private BattleSafeArea battleArea;   // 이 문으로 도착하면 바로 시작할 배틀존, 비우면 일반 문

    /// <summary>잠기지 않았고 전투 중이 아닌 플레이어가 들어오면, 상대 문에 배틀존이 있으면 지도를 열어 달라고 요청하고 아니면 바로 이동시킨다.</summary>
    /// <param name="other">문에 들어온 콜라이더</param>
    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out Player player) || player.IsLocked || player.IsBattle || linkedDoor == null) return;
        if (linkedDoor.battleArea != null) Managers.Event.Publish(new GameEvents.MapOpenRequestedEvent { Door = this });
        else Travel(player);
    }

    /// <summary>상대 문의 도착 지점으로 옮기고, 상대 문에 배틀존이 있으면 전투를 시작한다.</summary>
    /// <param name="player">옮길 플레이어</param>
    public void Travel(Player player)
    {
        player.Teleport(linkedDoor.exitPoint.position);
        if (linkedDoor.battleArea != null) player.EnterBattle(linkedDoor.battleArea);
    }
}

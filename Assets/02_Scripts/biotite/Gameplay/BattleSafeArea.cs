using UnityEngine;

// 파괴의 방 배틀존 설정, 포털로 들어오면 전투가 시작되고 Space로 나갈 때 돌아갈 위치를 알려 준다
public class BattleSafeArea : MonoBehaviour
{
    [SerializeField] private Transform returnPoint;   // Space로 나갈 때 돌아갈 위치 (오두막 문 앞)

    public Transform ReturnPoint => returnPoint;
}

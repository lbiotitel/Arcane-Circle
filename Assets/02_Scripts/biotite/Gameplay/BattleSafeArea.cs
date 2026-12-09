using UnityEngine;

// 파괴의 방 배틀존 설정, 포털로 들어오면 전투가 시작되고 카메라 위치·Space로 나갈 때 돌아갈 위치를 알려 준다
public class BattleSafeArea : MonoBehaviour
{
    [SerializeField] private Transform cameraPoint;   // 전투 중 배틀존을 45도로 내려다보는 카메라 위치
    [SerializeField] private Transform returnPoint;   // Space로 나갈 때 돌아갈 위치 (오두막 문 앞)

    public Transform CameraPoint => cameraPoint;
    public Transform ReturnPoint => returnPoint;
}

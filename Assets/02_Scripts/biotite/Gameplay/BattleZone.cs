using UnityEngine;

// 플레이어가 stayTime만큼 머물면 연결된 다른 배틀존으로 순간이동시키고, 도착한 존에 맞게 전투 모드를 정하는 트리거 구역
[RequireComponent(typeof(Collider))]
public class BattleZone : MonoBehaviour
{
    [SerializeField] private float stayTime = 3f;        // 순간이동까지 머물러야 하는 시간(초)
    [SerializeField] private BattleZone linkedZone;     // 순간이동할 상대 배틀존
    [SerializeField] private bool isBattleField;        // 파괴의 방 쪽 존인지 (도착하면 전투 모드)
    [SerializeField] private BattleZoneTimerUI timerUI;  // 남은 시간 표시, 두 존이 함께 쓴다
    [SerializeField] private ParticleSystem chargeEffect;   // 순간이동을 기다리는 동안 재생하는 마법진

    private Player player;   // 지금 구역 안에 있는 플레이어
    private float elapsed;   // 플레이어가 머문 시간
    private bool arrived;    // 순간이동으로 도착했으면 나갔다 들어오기 전까지 순간이동하지 않는다
    private bool charging;   // 카운트다운 중이라 타이머·마법진을 켜 둔 상태인지

    /// <summary>마법진 파티클을 꺼 둔 채로 시작한다.</summary>
    private void Awake()
    {
        if (chargeEffect != null)
        {
            chargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    /// <summary>들어온 것이 플레이어면 기억하고 머문 시간을 처음부터 센다.</summary>
    /// <param name="other">구역에 들어온 콜라이더</param>
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Player entered))
        {
            player = entered;
            elapsed = 0f;
        }
    }

    /// <summary>기억한 플레이어가 나가면 잊고 머문 시간을 초기화한다.</summary>
    /// <param name="other">구역에서 나간 콜라이더</param>
    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out Player exited) && exited == player)
        {
            player = null;
            elapsed = 0f;
            arrived = false;
            SetCharging(false);
        }
    }

    /// <summary>잠기지 않은 플레이어가 stayTime만큼 머물면 연결된 존 위치로 순간이동시키고 전투 모드를 정한다. 기다리는 동안 남은 시간을 보여 준다.</summary>
    private void Update()
    {
        if (player == null || linkedZone == null || arrived || player.IsLocked)
        {
            SetCharging(false);
            return;
        }
        elapsed += Time.deltaTime;
        if (elapsed < stayTime)
        {
            SetCharging(true);
            if (timerUI != null)
            {
                timerUI.Show(stayTime - elapsed, stayTime);
            }
            return;
        }
        SetCharging(false);
        Player target = player;
        player = null;
        elapsed = 0f;
        linkedZone.MarkArrived();
        target.Teleport(linkedZone.transform.position);
        target.SetBattle(linkedZone.isBattleField);
    }

    /// <summary>순간이동으로 도착할 것을 표시해 바로 되돌아가지 않게 한다.</summary>
    public void MarkArrived()
    {
        arrived = true;
    }

    /// <summary>카운트다운 상태가 바뀔 때만 마법진 파티클을 켜고 끄며, 끌 때 타이머도 숨긴다.</summary>
    /// <param name="value">카운트다운 중인지</param>
    private void SetCharging(bool value)
    {
        if (charging == value)
        {
            return;
        }
        charging = value;
        if (chargeEffect != null)
        {
            if (value)
            {
                chargeEffect.Play(true);
            }
            else
            {
                chargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
        if (!value && timerUI != null)
        {
            timerUI.Hide();
        }
    }
}

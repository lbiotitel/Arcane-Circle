using DG.Tweening;
using UnityEngine;

// 오른손 지팡이, 클릭할 때마다 DOTween으로 한 번 휘둘렀다가 제자리로 돌아온다
public class StaffSwing : MonoBehaviour
{
    [SerializeField] private InputController input;
    [SerializeField] private Player player;
    [SerializeField] private Vector3 swingAngle = new Vector3(-50f, 0f, 25f);   // 휘두를 때 기울이는 각도 (로컬 오일러)
    [SerializeField] private float swingDuration = 0.25f;

    /// <summary>클릭 입력을 구독한다.</summary>
    private void OnEnable()
    {
        input.OnUse += HandleUse;
    }

    /// <summary>클릭 구독을 풀고 남은 트윈을 멈춘다.</summary>
    private void OnDisable()
    {
        input.OnUse -= HandleUse;
        transform.DOKill(true);
    }

    /// <summary>잠기지 않았으면 앞 동작을 끝내고 다시 휘두른다.</summary>
    private void HandleUse()
    {
        if (player.IsLocked)
        {
            return;
        }
        transform.DOComplete();
        transform.DOPunchRotation(swingAngle, swingDuration, 1, 0f);
    }
}

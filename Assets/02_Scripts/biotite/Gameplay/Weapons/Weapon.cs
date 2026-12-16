using DG.Tweening;
using UnityEngine;

// 1인칭 화면에 드는 무기 프리팹, 스킬이 나가는 끝과 평타 때 휘두르는 연출을 정한다
public class Weapon : MonoBehaviour
{
    [SerializeField] private Transform tip;   // 평타·스킬이 나가는 끝

    [SerializeField] private float windUpAngle = 20f;       // 뒤로 젖히는 각도 (화면 바깥쪽)
    [SerializeField] private float swingAngle = 35f;        // 앞으로 휘두르는 각도 (화면 가운데쪽)
    [SerializeField] private float thrustDistance = 0.1f;   // 휘두르며 앞으로 미는 거리 (m)
    [SerializeField] private float windUpDuration = 0.05f;
    [SerializeField] private float swingDuration = 0.07f;
    [SerializeField] private float recoverDuration = 0.15f;
    private Sequence attackSequence;

    public Transform Tip => tip;

    /// <summary>연출을 멈춘다.</summary>
    private void OnDestroy()
    {
        attackSequence?.Kill();
    }

    /// <summary>뒤로 젖혔다가 앞으로 휘두르며 밀고 제자리로 돌아온다. 도중에 다시 치면 처음부터 한다.</summary>
    public void PlayAttack()
    {
        ResetPose();
        attackSequence = DOTween.Sequence().SetTarget(transform)
            .Append(transform.DOLocalRotateQuaternion(Quaternion.Euler(0f, 0f, -windUpAngle), windUpDuration).SetEase(Ease.OutQuad))
            .Append(transform.DOLocalRotateQuaternion(Quaternion.Euler(0f, 0f, swingAngle), swingDuration).SetEase(Ease.InQuad))
            .Join(transform.DOLocalMove(Vector3.forward * thrustDistance, swingDuration).SetEase(Ease.InQuad))
            .Append(transform.DOLocalRotateQuaternion(Quaternion.identity, recoverDuration).SetEase(Ease.OutQuad))
            .Join(transform.DOLocalMove(Vector3.zero, recoverDuration).SetEase(Ease.OutQuad));
    }

    /// <summary>진행 중인 연출을 멈추고 붙은 자리(원점)로 돌린다.</summary>
    public void ResetPose()
    {
        attackSequence?.Kill();
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }
}

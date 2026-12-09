using System;
using DG.Tweening;
using UnityEngine;

namespace Pot
{
    // 항아리 입구 위 넓은 트리거, 떨어진 물건을 알리고 빨아들이거나 바깥으로 튕겨 낸다
    [RequireComponent(typeof(Collider))]
    public class PotCatcher : MonoBehaviour
    {
        [SerializeField] private Transform mouth;                  // 빨아들일 입구 위치
        [SerializeField] private float absorbDuration = 0.4f;
        [SerializeField] private float absorbJumpHeight = 0.4f;    // 입구로 날아갈 때 포물선 높이
        [SerializeField] private float absorbEndScale = 0.2f;      // 입구에 닿을 때 원래 크기 대비 비율
        [SerializeField] private float rejectSpeed = 2.5f;
        [SerializeField] private float ignoreDuration = 1f;        // 튕겨 내거나 새로 나온 물건을 잡지 않는 시간 (초)

        private PickableItem ignored;
        private float ignoredTime;

        public event Action<PickableItem> OnItemEntered;

        /// <summary>물리가 켜진(들고 있지 않은) 물건이 들어오면 알린다.</summary>
        /// <param name="other">들어온 콜라이더</param>
        private void OnTriggerEnter(Collider other)
        {
            PickableItem item = other.GetComponentInParent<PickableItem>();
            if (item == null || !item.TryGetComponent(out Rigidbody body) || body.isKinematic)
            {
                return;
            }
            if (item == ignored && Time.time - ignoredTime < ignoreDuration)
            {
                return;
            }
            OnItemEntered?.Invoke(item);
        }

        /// <summary>물리를 끄고 입구로 포물선을 그리며 돌고 작아지게 한 뒤 없앤다.</summary>
        /// <param name="item">빨아들일 물건</param>
        /// <param name="onAbsorbed">입구에 닿았을 때 호출</param>
        public void Absorb(PickableItem item, Action onAbsorbed)
        {
            item.GetComponent<Rigidbody>().isKinematic = true;
            item.GetComponent<Collider>().enabled = false;
            Transform target = item.transform;
            DOTween.Sequence()
                .Join(target.DOJump(mouth.position, absorbJumpHeight, 1, absorbDuration))
                .Join(target.DOScale(target.localScale * absorbEndScale, absorbDuration).SetEase(Ease.InQuad))
                .Join(target.DORotate(new Vector3(0f, 540f, 0f), absorbDuration, RotateMode.LocalAxisAdd))
                .SetLink(item.gameObject)
                .OnComplete(() =>
                {
                    Destroy(item.gameObject);
                    onAbsorbed?.Invoke();
                });
        }

        /// <summary>잠시 이 물건이 들어와도 알리지 않는다.</summary>
        /// <param name="item">무시할 물건</param>
        public void Ignore(PickableItem item)
        {
            ignored = item;
            ignoredTime = Time.time;
        }

        /// <summary>입구에서 바깥쪽 위로 튕겨 내고 잠시 다시 잡지 않는다.</summary>
        /// <param name="item">튕겨 낼 물건</param>
        public void Reject(PickableItem item)
        {
            Ignore(item);
            Vector3 outward = item.transform.position - mouth.position;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f)
            {
                outward = transform.forward;
            }
            item.GetComponent<Rigidbody>().linearVelocity = (outward.normalized + Vector3.up * 0.8f) * rejectSpeed;
        }
    }
}

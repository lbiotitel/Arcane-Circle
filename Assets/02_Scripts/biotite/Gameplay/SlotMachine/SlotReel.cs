using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace Slots
{
    // 슬롯머신 릴 하나, 로컬 X축으로 여러 바퀴 돌다가 목표 칸을 정면에 두고 살짝 지나쳤다 돌아와 멈춘다
    public class SlotReel : MonoBehaviour
    {
        [SerializeField, Min(1)] private int symbolCount = 7;      // 릴 띠의 칸 수
        [SerializeField] private float frontOffset = 0.5f;         // 0번 칸이 정면에 오는 각도 (칸 단위)
        [SerializeField, Min(0)] private int extraTurns = 3;       // 멈추기 전에 더 도는 바퀴 수
        [SerializeField, Min(0f)] private float overshoot = 1.2f;  // 멈출 때 지나쳤다 돌아오는 정도 (Ease.OutBack 값)

        private float angle;   // 지금 X축 각도 (도)

        /// <summary>시작 각도를 기억한다.</summary>
        private void Awake()
        {
            angle = transform.localEulerAngles.x;
        }

        /// <summary>풀릴 때 남은 회전을 멈춘다.</summary>
        private void OnDisable()
        {
            DOTween.Kill(this);
        }

        /// <summary>여러 바퀴 돈 뒤 index 칸을 정면에 두고 멈춘다.</summary>
        /// <param name="index">멈출 칸 (릴 띠 위에서부터)</param>
        /// <param name="duration">멈출 때까지 걸리는 시간 (초)</param>
        /// <returns>멈추면 끝나는 작업</returns>
        public UniTask Spin(int index, float duration)
        {
            float step = 360f / symbolCount;
            float target = (index + frontOffset) * step;
            float from = Mathf.Repeat(angle, 360f);
            float to = from + Mathf.Repeat(target - from, 360f) + 360f * extraTurns;
            DOTween.Kill(this);
            UniTaskCompletionSource done = new UniTaskCompletionSource();
            DOVirtual.Float(from, to, duration, SetAngle).SetEase(Ease.OutBack, overshoot).SetTarget(this).OnKill(() => done.TrySetResult());   // 끝나거나 끊겨도 기다림을 푼다
            return done.Task;
        }

        /// <summary>릴을 X축 각도로 돌린다.</summary>
        /// <param name="value">각도 (도)</param>
        private void SetAngle(float value)
        {
            angle = value;
            transform.localRotation = Quaternion.Euler(value, 0f, 0f);
        }
    }
}

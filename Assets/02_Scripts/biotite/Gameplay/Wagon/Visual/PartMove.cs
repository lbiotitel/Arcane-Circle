using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 포탑 부위 하나의 발사 동작, 쏘면 빠르게 움직였다가 천천히 제자리로 돌아온다
    [Serializable]
    public class PartMove
    {
        private const float INTERVAL_RATIO = 0.9f;   // 공격 간격에서 동작이 차지할 수 있는 최대 비율
        private const float HIDDEN_RATIO = 0.8f;     // 탄이 보이지 않는 동안의 비율, 나머지 동안 자라난다

        [SerializeField] private Transform part;
        [SerializeField, FormerlySerializedAs("turns")] private bool isTurning;         // 적을 따라 도는 머리 자신인지 (미는 방향이 머리를 따라간다)

        [SerializeField] private EPartMotion motion;
        [SerializeField] private Vector3 axis;
        [SerializeField] private float amount;       // 휘두름·회전은 각도, 밀림은 거리 (m), 크기는 배율

        private Vector3 restPosition;

        private float elapsed;
        private float length;
        private float snap;          // 끝까지 움직이는 데 걸리는 시간 (초)

        private float value;         // 지금 움직인 정도 (0 제자리 ~ 1 끝)
        private float startValue;    // 이번 동작을 시작할 때의 정도

        private float angle;         // 지금까지 돈 각도
        private float startAngle;
        private float endAngle;

        /// <summary>움직일 부위와 동작을 정한다.</summary>
        /// <param name="part">움직일 부위</param>
        /// <param name="isTurning">적을 따라 도는 머리 자신인지</param>
        /// <param name="motion">동작</param>
        /// <param name="axis">동작 축</param>
        /// <param name="amount">동작 세기</param>
        public PartMove(Transform part, bool isTurning, EPartMotion motion, Vector3 axis, float amount)
        {
            this.part = part;
            this.isTurning = isTurning;
            this.motion = motion;
            this.axis = axis;
            this.amount = amount;
        }

        /// <summary>돌아올 제자리를 기억한다.</summary>
        public void Init()
        {
            restPosition = part.localPosition;
        }

        /// <summary>지금 자세에서 이어서 동작을 시작한다, 공격 간격보다 길면 줄인다.</summary>
        /// <param name="interval">공격 간격 (초)</param>
        public void Kick(float interval)
        {
            (float baseSnap, float baseLength) = GetTiming(motion);
            float rate = Mathf.Min(1f, interval * INTERVAL_RATIO / baseLength);
            snap = baseSnap * rate;
            length = baseLength * rate;
            elapsed = 0f;
            startValue = value;
            float left = endAngle - angle;
            angle = Mathf.Repeat(angle, 360f);
            startAngle = angle;
            endAngle = angle + left + amount;
        }

        /// <summary>동작 중이면 시간을 흘려 자세를 바꾼다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (elapsed >= length) return;
            elapsed = Mathf.Min(elapsed + deltaTime, length);
            float progress = elapsed / length;
            value = elapsed < snap ? Mathf.Lerp(startValue, 1f, EaseOut(elapsed / snap)) : 1f - Mathf.SmoothStep(0f, 1f, (elapsed - snap) / (length - snap));
            switch (motion)
            {
                case EPartMotion.Swing:
                    part.localRotation = Quaternion.AngleAxis(amount * value, axis);
                    break;
                case EPartMotion.Slide:
                    part.localPosition = restPosition + (isTurning ? part.localRotation * axis : axis) * (amount * value);
                    break;
                case EPartMotion.Spin:
                    angle = Mathf.Lerp(startAngle, endAngle, EaseOut(progress));
                    part.localRotation = Quaternion.AngleAxis(angle, axis);
                    break;
                case EPartMotion.Pulse:
                    part.localScale = Vector3.one + axis * ((amount - 1f) * value);
                    break;
                case EPartMotion.Hide:
                    part.localScale = Vector3.one * Mathf.InverseLerp(HIDDEN_RATIO, 1f, progress);
                    break;
            }
        }

        /// <summary>동작마다 움직이는 시간과 돌아올 때까지의 시간을 정한다.</summary>
        /// <param name="motion">동작</param>
        /// <returns>끝까지 움직이는 시간과 전체 시간 (초)</returns>
        private static (float snap, float length) GetTiming(EPartMotion motion)
        {
            switch (motion)
            {
                case EPartMotion.Swing: return (0.12f, 0.8f);
                case EPartMotion.Slide: return (0.05f, 0.4f);
                case EPartMotion.Spin: return (0.1f, 0.35f);
                case EPartMotion.Pulse: return (0.06f, 0.45f);
                default: return (0.01f, 0.9f);
            }
        }

        /// <summary>빠르게 시작해 느리게 끝나게 바꾼다.</summary>
        /// <param name="t">진행 정도 (0~1)</param>
        /// <returns>바꾼 진행 정도</returns>
        private static float EaseOut(float t)
        {
            return 1f - (1f - t) * (1f - t);
        }
    }
}

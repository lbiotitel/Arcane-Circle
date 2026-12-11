using UnityEngine;

namespace Skills
{
    // SkillVfxData의 궤적 계산, 런타임과 에디터 미리보기가 함께 쓴다
    public static class SkillMotion
    {
        /// <summary>진행도 t에서 VFX가 있어야 할 위치를 계산한다.</summary>
        /// <param name="vfx">움직임 데이터</param>
        /// <param name="selfPosition">시전자 위치</param>
        /// <param name="targetPosition">적 위치</param>
        /// <param name="t">진행도 (0~1)</param>
        /// <param name="jitter">시작 위치에 더할 흔들림</param>
        /// <param name="useSelfOffset">시전자에서 시작할 때 데이터의 시작 오프셋을 더할지 (손에서 쏘면 false)</param>
        /// <returns>VFX 위치</returns>
        public static Vector3 Evaluate(SkillVfxData vfx, Vector3 selfPosition, Vector3 targetPosition, float t, Vector3 jitter = default, bool useSelfOffset = true)
        {
            Vector3 forward = targetPosition - selfPosition;
            forward.y = 0f;
            Quaternion facing = forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward) : Quaternion.identity;
            Vector3 origin = vfx.SpawnOrigin == ESpawnOrigin.Self ? selfPosition : targetPosition;
            bool skipOffset = vfx.SpawnOrigin == ESpawnOrigin.Self && !useSelfOffset;
            Vector3 start = origin + (skipOffset ? Vector3.zero : facing * vfx.SpawnOffset) + jitter;
            t = Mathf.Clamp01(t);
            switch (vfx.MotionType)
            {
                case ESkillMotionType.Straight:
                    return Vector3.Lerp(start, targetPosition, t);
                case ESkillMotionType.Bezier:
                    Vector3 control = (start + targetPosition) * 0.5f + Vector3.up * vfx.CurveHeight;
                    return Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, targetPosition, t), t);
                default:
                    return start;
            }
        }
    }
}

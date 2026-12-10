using UnityEngine;

namespace Skills
{
    // 전투 중 고른 스킬의 범위를 바닥에 선으로 그린다, 직선 범위는 화살표, 원 범위면 시전자 둘레 사거리 원도 함께 그린다
    public class SkillIndicator : MonoBehaviour
    {
        private const int CIRCLE_SEGMENTS = 48;
        private const float GROUND_OFFSET = 0.05f;   // 바닥에 묻히지 않게 띄우는 높이 (m)
        private const float HEAD_LENGTH_RATE = 0.2f;   // 화살표 머리 길이 = 사거리 × 이 값
        private const float MIN_HEAD_LENGTH = 1f;      // 화살표 머리 최소 길이 (m)
        private const float MIN_HEAD_HALF_WIDTH = 0.3f;   // 화살표 머리 최소 반폭 (m)

        [SerializeField] private LineRenderer area;    // 스킬 범위 (원 또는 화살표)
        [SerializeField] private LineRenderer range;   // 시전자 둘레 사거리 원

        /// <summary>조준점 원 범위와 시전자 둘레 사거리 원을 그린다.</summary>
        /// <param name="center">원 범위 중심 (바닥)</param>
        /// <param name="radius">원 범위 반경 (m)</param>
        /// <param name="origin">시전자 위치 (바닥)</param>
        /// <param name="maxRange">사거리 (m)</param>
        public void ShowCircle(Vector3 center, float radius, Vector3 origin, float maxRange)
        {
            DrawCircle(area, center, radius);
            DrawCircle(range, origin, maxRange);
        }

        /// <summary>시전자에서 조준 방향으로 뻗는 직선 범위를 화살표로 그린다 (몸통은 판정 폭, 끝은 사거리).</summary>
        /// <param name="origin">시전자 위치 (바닥)</param>
        /// <param name="direction">조준 방향 (수평, 정규화)</param>
        /// <param name="length">사거리 (m)</param>
        /// <param name="halfWidth">반폭 (m)</param>
        public void ShowLine(Vector3 origin, Vector3 direction, float length, float halfWidth)
        {
            float headLength = Mathf.Min(length, Mathf.Max(MIN_HEAD_LENGTH, length * HEAD_LENGTH_RATE));
            float headHalfWidth = Mathf.Max(MIN_HEAD_HALF_WIDTH, halfWidth * 2f);
            Vector3 up = Vector3.up * GROUND_OFFSET;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            Vector3 neck = origin + direction * (length - headLength);
            area.positionCount = 7;
            area.SetPosition(0, origin - side * halfWidth + up);
            area.SetPosition(1, neck - side * halfWidth + up);
            area.SetPosition(2, neck - side * headHalfWidth + up);
            area.SetPosition(3, origin + direction * length + up);
            area.SetPosition(4, neck + side * headHalfWidth + up);
            area.SetPosition(5, neck + side * halfWidth + up);
            area.SetPosition(6, origin + side * halfWidth + up);
            area.enabled = true;
            range.enabled = false;
        }

        /// <summary>범위 표시를 모두 끈다.</summary>
        public void Hide()
        {
            area.enabled = false;
            range.enabled = false;
        }

        /// <summary>선 렌더러로 바닥 원을 그리고 켠다.</summary>
        /// <param name="line">그릴 선 렌더러</param>
        /// <param name="center">원 중심 (바닥)</param>
        /// <param name="radius">반경 (m)</param>
        private static void DrawCircle(LineRenderer line, Vector3 center, float radius)
        {
            line.positionCount = CIRCLE_SEGMENTS;
            for (int i = 0; i < CIRCLE_SEGMENTS; i++)
            {
                float angle = i * Mathf.PI * 2f / CIRCLE_SEGMENTS;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, GROUND_OFFSET, Mathf.Sin(angle) * radius));
            }
            line.enabled = true;
        }
    }
}

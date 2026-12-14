using UnityEngine;

namespace RunSystem
{
    // 마차를 보는 고정 카메라, 달릴 때는 뒤 위에서, 준비 중에는 위에서 가까이 내려다보며 두 시점 사이를 부드럽게 옮긴다
    public class RunCamera : MonoBehaviour
    {
        [SerializeField] private float runPitch = 32f;   // 달릴 때 내려다보는 각도 (도)

        [SerializeField] private float prepPitch = 55f;               // 준비 중 내려다보는 각도 (도)
        [SerializeField, Min(1f)] private float prepDistance = 8.5f;   // 준비 중 마부 자리에서 떨어진 거리 (m)
        [SerializeField] private Vector3 prepFocus = new Vector3(0f, 0.6f, 0f);   // 준비 중 바라볼 곳 (마부 자리 기준)

        [SerializeField, Min(0.1f)] private float followSpeed = 4f;   // 시점을 따라가는 빠르기
        private float reach;
        private bool prepView;

        /// <summary>마차 크기를 받아 달릴 때 시점이 물러날 거리를 정한다.</summary>
        /// <param name="wagonReach">마부 자리에서 바닥 끝까지 가장 먼 거리 (m)</param>
        public void Frame(float wagonReach)
        {
            reach = wagonReach;
        }

        /// <summary>준비 시점과 달리기 시점을 바꾼다.</summary>
        /// <param name="on">준비 시점인지</param>
        public void SetPrepView(bool on)
        {
            prepView = on;
        }

        /// <summary>고른 시점으로 위치·각도를 부드럽게 옮긴다 (시간 배율과 무관).</summary>
        private void LateUpdate()
        {
            Vector3 position;
            Quaternion rotation;
            if (prepView)
            {
                rotation = Quaternion.Euler(prepPitch, 0f, 0f);
                position = prepFocus - rotation * Vector3.forward * prepDistance;
            }
            else
            {
                rotation = Quaternion.Euler(runPitch, 0f, 0f);
                position = new Vector3(0f, 2.8f + reach, -(3.2f + reach * 1.3f));
            }
            float step = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, position, step), Quaternion.Slerp(transform.rotation, rotation, step));
        }
    }
}

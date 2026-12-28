using UnityEngine;

namespace WagonSystem
{
    // 이동 요새 옆면 밑의 문: 문짝을 위로 걷고 발판을 바깥(앞 방향)으로 밀어 내며, 지상군이 나올 자리를 준다
    public class FortressGate : MonoBehaviour
    {
        private const float OPEN_TIME = 0.35f;    // 다 열리거나 닫히는 시간 (초)
        private const float MIN_SCALE = 0.02f;    // 접힌 문짝·발판의 크기 비율
        private Transform door;
        private Transform ramp;
        private float length;   // 발판 길이 (m)
        private bool isOpening;
        private float open;     // 열린 정도 (0~1)

        public bool IsOpen => open >= 1f;
        public bool IsClosed => open <= 0f;
        public Vector3 Inside => transform.position;
        public Vector3 Exit => transform.position + transform.forward * length;

        /// <summary>움직일 문짝과 발판을 받아 닫아 둔다.</summary>
        /// <param name="doorPivot">위 끝이 축인 문짝</param>
        /// <param name="rampPivot">안쪽 끝이 축인 발판</param>
        /// <param name="rampLength">발판 길이 (m)</param>
        public void Init(Transform doorPivot, Transform rampPivot, float rampLength)
        {
            door = doorPivot;
            ramp = rampPivot;
            length = rampLength;
            Pose();
        }

        /// <summary>문을 열거나 닫기 시작한다.</summary>
        /// <param name="isOn">열지</param>
        public void SetOpen(bool isOn)
        {
            isOpening = isOn;
        }

        /// <summary>문을 정한 쪽으로 조금씩 움직인다.</summary>
        private void Update()
        {
            open = Mathf.MoveTowards(open, isOpening ? 1f : 0f, Time.deltaTime / OPEN_TIME);
            Pose();
        }

        /// <summary>열린 정도에 맞춰 문짝을 접고 발판을 늘린다.</summary>
        private void Pose()
        {
            float amount = Mathf.SmoothStep(0f, 1f, open);
            door.localScale = new Vector3(1f, Mathf.Lerp(1f, MIN_SCALE, amount), 1f);
            ramp.localScale = new Vector3(1f, 1f, Mathf.Lerp(MIN_SCALE, 1f, amount));
            ramp.gameObject.SetActive(!IsClosed);
        }
    }
}

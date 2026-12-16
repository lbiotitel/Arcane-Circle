using UnityEngine;

namespace WagonSystem
{
    // 이동 요새 뒷문: 문짝을 바깥(앞 방향)으로 눕혀 발판으로 만들고, 지상군이 나올 자리를 준다
    public class FortressGate : MonoBehaviour
    {
        private const float OPEN_TIME = 0.35f;       // 다 열리거나 닫히는 시간 (초)
        private const float OPEN_ANGLE = 88f;        // 열렸을 때 문짝이 누운 각도 (도)
        private const float EXIT_DISTANCE = 1.1f;    // 문에서 병사가 다 나온 자리까지 거리 (m)
        private Transform door;
        private bool opening;
        private float open;   // 열린 정도 (0~1)

        public bool IsOpen => open >= 1f;
        public bool IsClosed => open <= 0f;
        public Vector3 Inside => transform.position;
        public Vector3 Exit => transform.position + transform.forward * EXIT_DISTANCE;

        /// <summary>여닫을 문짝을 받는다.</summary>
        /// <param name="panel">아래 끝이 축인 문짝</param>
        public void Init(Transform panel)
        {
            door = panel;
        }

        /// <summary>문을 열거나 닫기 시작한다.</summary>
        /// <param name="on">열지</param>
        public void SetOpen(bool on)
        {
            opening = on;
        }

        /// <summary>문짝을 정한 쪽으로 조금씩 움직인다.</summary>
        private void Update()
        {
            open = Mathf.MoveTowards(open, opening ? 1f : 0f, Time.deltaTime / OPEN_TIME);
            door.localRotation = Quaternion.Euler(OPEN_ANGLE * Mathf.SmoothStep(0f, 1f, open), 0f, 0f);
        }
    }
}

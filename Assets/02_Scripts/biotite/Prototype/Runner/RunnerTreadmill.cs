using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prototype.Runner
{
    // 배경 조각을 뒤로 흘려 보내고 지나간 조각을 맨 앞으로 옮겨, 멈춰 선 플레이어가 끝없이 앞으로 가는 것처럼 보이게 한다
    public class RunnerTreadmill : MonoBehaviour
    {
        [SerializeField] private List<Transform> chunks = new List<Transform>();   // 같은 길이의 배경 조각 (피벗이 조각 시작)
        [SerializeField, Min(1f)] private float chunkLength = 40f;
        [SerializeField, Min(0f)] private float recycleBehind = 20f;   // 끝이 플레이어 뒤로 이만큼 넘어간 조각을 앞으로 옮긴다 (m)
        private Vector3[] startPositions;   // 재시작 때 되돌릴 조각 위치

        public float Speed { get; set; }               // 뒤로 흘리는 속도 (m/초) = 플레이어가 걷는 속도
        public float Distance { get; private set; }    // 지금까지 흘린 거리 (m)

        public event Action<float> OnScrolled;   // 이번 프레임에 뒤로 민 거리 (m)

        /// <summary>재시작 때 쓸 조각 처음 위치를 기억한다.</summary>
        private void Awake()
        {
            startPositions = new Vector3[chunks.Count];
            for (int i = 0; i < chunks.Count; i++) startPositions[i] = chunks[i].localPosition;
        }

        /// <summary>속도만큼 조각을 뒤로 밀고 지나간 조각을 앞으로 옮긴 뒤 민 거리를 알린다.</summary>
        private void Update()
        {
            float step = Speed * Time.deltaTime;
            if (step <= 0f) return;
            Distance += step;
            foreach (Transform chunk in chunks) chunk.localPosition -= Vector3.forward * step;
            Recycle();
            OnScrolled?.Invoke(step);
        }

        /// <summary>흘린 거리와 조각 위치를 처음으로 되돌린다.</summary>
        public void ResetRun()
        {
            Distance = 0f;
            for (int i = 0; i < chunks.Count; i++) chunks[i].localPosition = startPositions[i];
        }

        /// <summary>끝이 플레이어 뒤로 넘어간 조각을 가장 앞 조각 바로 앞으로 옮긴다.</summary>
        private void Recycle()
        {
            float front = float.MinValue;
            foreach (Transform chunk in chunks) front = Mathf.Max(front, chunk.localPosition.z);
            foreach (Transform chunk in chunks)
            {
                if (chunk.localPosition.z + chunkLength >= -recycleBehind) continue;
                front += chunkLength;
                Vector3 position = chunk.localPosition;
                position.z = front;
                chunk.localPosition = position;
            }
        }
    }
}

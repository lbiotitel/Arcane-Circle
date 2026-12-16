using System.Collections.Generic;
using System;
using UnityEngine;

namespace RunSystem
{
    // 배경 조각을 뒤로 흘려 보내고 지나간 조각을 맨 앞으로 옮겨, 멈춰 선 플레이어가 끝없이 앞으로 가는 것처럼 보이게 한다
    public class RunnerTreadmill : MonoBehaviour
    {
        [SerializeField] private List<Transform> chunks = new List<Transform>();   // 같은 길이의 배경 조각 (피벗이 조각 시작)
        [SerializeField, Min(1f)] private float chunkLength = 40f;
        [SerializeField, Min(0f)] private float recycleBehind = 20f;   // 끝이 플레이어 뒤로 이만큼 넘어간 조각을 앞으로 옮긴다 (m)

        public float Speed { get; set; }               // 뒤로 흘리는 속도 (m/초) = 플레이어가 걷는 속도
        public float ChunkLength => chunkLength;
        public IReadOnlyList<Transform> Chunks => chunks;

        public event Action<float> OnScrolled;   // 이번 프레임에 뒤로 민 거리 (m)
        public event Action<Transform> OnRecycled;   // 맨 앞으로 옮긴 조각

        /// <summary>속도만큼 조각을 뒤로 밀고 지나간 조각을 앞으로 옮긴 뒤 민 거리를 알린다.</summary>
        private void Update()
        {
            float step = Speed * Time.deltaTime;
            if (step <= 0f) return;
            foreach (Transform chunk in chunks) chunk.localPosition -= Vector3.forward * step;
            Recycle();
            OnScrolled?.Invoke(step);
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
                OnRecycled?.Invoke(chunk);
            }
        }
    }
}

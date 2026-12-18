using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 대결이 길어져 두 요새가 닳기 시작하면 요새마다 토네이도가 뒤에서 덮쳐 와 머문다
    public class DuelStormView : MonoBehaviour
    {
        [SerializeField] private ParticleSystem tornadoPrefab;
        [SerializeField, Min(0.1f)] private float sweepTime = 1f;      // 뒤에서 요새 위로 덮쳐 오는 시간 (초)
        [SerializeField] private Vector3 startOffset = new Vector3(0f, 0f, 8f);   // 요새 기준 나타나는 자리 (화면 안쪽 뒤)

        private readonly List<(ParticleSystem storm, Transform target)> storms = new List<(ParticleSystem storm, Transform target)>();
        private float elapsed;

        /// <summary>요새마다 토네이도를 뒤에 세우고 덮쳐 오게 한다.</summary>
        /// <param name="wagons">닳기 시작한 요새들</param>
        public void Begin(params Wagon[] wagons)
        {
            Stop();
            elapsed = 0f;
            foreach (Wagon wagon in wagons)
            {
                ParticleSystem storm = Instantiate(tornadoPrefab, wagon.transform.position + startOffset, Quaternion.identity, transform);
                storm.Play(true);
                storms.Add((storm, wagon.transform));
            }
        }

        /// <summary>방출을 멈추고 남은 입자가 사라지면 지운다.</summary>
        public void Stop()
        {
            foreach ((ParticleSystem storm, Transform _) in storms)
            {
                if (storm == null) continue;
                storm.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(storm.gameObject, storm.main.startLifetime.constantMax + 0.5f);
            }
            storms.Clear();
        }

        /// <summary>토네이도를 요새 위로 옮기고 이후엔 요새를 따라간다.</summary>
        private void Update()
        {
            if (storms.Count == 0) return;
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / sweepTime);
            foreach ((ParticleSystem storm, Transform target) in storms)
                if (storm != null && target != null) storm.transform.position = target.position + Vector3.Lerp(startOffset, Vector3.zero, t);
        }
    }
}

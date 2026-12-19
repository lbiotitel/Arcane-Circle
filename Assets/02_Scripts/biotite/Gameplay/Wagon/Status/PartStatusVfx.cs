using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 기물에 걸린 상태이상의 파티클을 걸리면 켜고 풀리면 끈다
    public class PartStatusVfx : MonoBehaviour
    {
        private RunnerPart part;
        private readonly Dictionary<StatusData, ParticleSystem> playing = new Dictionary<StatusData, ParticleSystem>();   // 지금 나오는 파티클

        /// <summary>기물에 파티클 관리자를 단다.</summary>
        /// <param name="part">상태를 보여 줄 기물</param>
        public static void Create(RunnerPart part)
        {
            part.gameObject.AddComponent<PartStatusVfx>().part = part;
        }

        /// <summary>걸림과 풀림을 구독하고 이미 걸려 있던 것을 켠다.</summary>
        private void Start()
        {
            part.Status.OnAdded += Play;
            part.Status.OnRemoved += Stop;
            List<StatusData> actives = new List<StatusData>();
            part.Status.CollectActive(actives);
            foreach (StatusData data in actives) Play(data);
        }

        /// <summary>조립 모델에 남는 상태이상 모음의 구독을 푼다.</summary>
        private void OnDestroy()
        {
            part.Status.OnAdded -= Play;
            part.Status.OnRemoved -= Stop;
        }

        /// <summary>파티클을 기물 바닥 크기에 맞춰 켜고, 칸이 많으면 그만큼 많이 낸다.</summary>
        /// <param name="data">걸린 상태이상</param>
        private void Play(StatusData data)
        {
            if (data.VfxPrefab == null) return;
            ParticleSystem vfx = Instantiate(data.VfxPrefab, transform);
            vfx.transform.localScale = new Vector3(part.HalfWidth * 2f, 1f, part.HalfDepth * 2f);
            ParticleSystem.EmissionModule emission = vfx.emission;
            emission.rateOverTimeMultiplier *= part.Part.Cells.Count;
            playing[data] = vfx;
        }

        /// <summary>새로 내보내기를 멈춘다 (남은 알갱이가 사라지면 프리팹 설정대로 스스로 없어진다).</summary>
        /// <param name="data">풀린 상태이상</param>
        private void Stop(StatusData data)
        {
            if (playing.Remove(data, out ParticleSystem vfx)) vfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}

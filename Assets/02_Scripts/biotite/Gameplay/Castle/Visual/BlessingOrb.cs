using System;
using DG.Tweening;
using UnityEngine;

namespace CastleSystem
{
    // 시작 효과가 기물에서 대상으로 날아가는 빛 구슬 하나: 포물선으로 날아 닿으면 빛을 터뜨리고 사라진다
    public class BlessingOrb : MonoBehaviour
    {
        [SerializeField] private ParticleSystem core;    // 구슬과 꼬리
        [SerializeField] private ParticleSystem burst;   // 닿을 때 터지는 빛

        private const float HEIGHT = 2f;             // 날며 떠오르는 높이 (m)
        private const int BURST_COUNT = 8;           // 대상 하나에서 터지는 빛의 수
        private const float FADE_DURATION = 0.8f;    // 닿은 뒤 남은 빛이 사라질 때까지 (초)

        public const float DURATION = 0.6f;          // 나는 시간 (초)

        /// <summary>그 색으로 대상까지 날아가고, 닿으면 알린 뒤 사라진다.</summary>
        /// <param name="target">날아갈 자리</param>
        /// <param name="color">구슬 색</param>
        /// <param name="landed">닿으면 할 일</param>
        public void Fly(Vector3 target, Color color, Action<BlessingOrb> landed)
        {
            Paint(core, color);
            Paint(burst, color);
            core.Play();
            transform.DOJump(target, HEIGHT, 1, DURATION).SetEase(Ease.InOutSine).SetLink(gameObject).OnComplete(() => Land(landed));
        }

        /// <summary>그 자리에 빛을 터뜨린다.</summary>
        /// <param name="position">터뜨릴 자리</param>
        public void Burst(Vector3 position)
        {
            burst.Emit(new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true }, BURST_COUNT);
        }

        /// <summary>구슬을 멈추고 닿았다고 알린 뒤 빛이 사라지면 없앤다.</summary>
        /// <param name="landed">닿으면 할 일</param>
        private void Land(Action<BlessingOrb> landed)
        {
            core.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            landed(this);
            Destroy(gameObject, FADE_DURATION);
        }

        /// <summary>파티클의 색을 바꾼다.</summary>
        /// <param name="particles">칠할 파티클</param>
        /// <param name="color">색</param>
        private static void Paint(ParticleSystem particles, Color color)
        {
            ParticleSystem.MainModule main = particles.main;
            main.startColor = color;
        }
    }
}

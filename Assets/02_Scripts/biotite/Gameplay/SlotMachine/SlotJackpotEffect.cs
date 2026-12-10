using DG.Tweening;
using UnityEngine;

namespace Slots
{
    // 슬롯머신 리치 연출, 마지막 릴이 멈추기 전까지 빛줄기·무지개 빛·떨림으로 기대를 부풀리고 결과에 따라 터뜨리거나 꺼뜨린다
    public class SlotJackpotEffect : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] buildUpEffects;   // 기대하는 동안 반복 재생 (빛줄기·소용돌이)
        [SerializeField] private ParticleSystem[] winEffects;       // 당첨 순간 한 번 (보물 열림·폭죽·금화·색종이)
        [SerializeField] private ParticleSystem[] loseEffects;      // 빗나갔을 때 한 번 (연기)

        [SerializeField] private Light glowLight;                    // 무지개로 바뀌며 밝아지는 빛
        [SerializeField, Min(0f)] private float buildUpIntensity = 6f;   // 공개 직전 빛 세기
        [SerializeField, Min(0f)] private float flashIntensity = 20f;    // 당첨 순간 번쩍이는 세기
        [SerializeField, Min(0f)] private float hueSpeed = 1.5f;         // 초당 무지개가 도는 바퀴 수

        [SerializeField] private Transform shakeTarget;              // 기대하는 동안 떨릴 본체
        [SerializeField, Min(0f)] private float maxShake = 4f;       // 공개 직전 최대 떨림 각도
        private Quaternion shakeBase;                                // 떨림이 돌아올 원래 회전

        /// <summary>떨림이 돌아올 회전을 기억하고 빛을 꺼 둔다.</summary>
        private void Awake()
        {
            shakeBase = shakeTarget.localRotation;
            glowLight.enabled = false;
        }

        /// <summary>꺼질 때 남은 연출을 멈추고 원래대로 되돌린다.</summary>
        private void OnDisable()
        {
            DOTween.Kill(this);
            shakeTarget.localRotation = shakeBase;
            glowLight.enabled = false;
        }

        /// <summary>빛줄기·소용돌이를 켜고 빛과 떨림을 duration 동안 점점 키운다.</summary>
        /// <param name="duration">공개까지 남은 시간 (초)</param>
        public void PlayBuildUp(float duration)
        {
            DOTween.Kill(this);
            foreach (ParticleSystem fx in buildUpEffects) fx.Play(true);
            glowLight.enabled = true;
            DOVirtual.Float(0f, 1f, duration, SetBuildUp).SetEase(Ease.InQuad).SetTarget(this);
        }

        /// <summary>기대 연출을 멈추고 당첨이면 번쩍 터뜨리고, 아니면 빠르게 꺼뜨린다.</summary>
        /// <param name="win">대박이 났는지</param>
        public void PlayReveal(bool win)
        {
            DOTween.Kill(this);
            shakeTarget.localRotation = shakeBase;
            foreach (ParticleSystem fx in buildUpEffects) fx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (ParticleSystem fx in win ? winEffects : loseEffects) fx.Play(true);
            float from = win ? flashIntensity : glowLight.intensity;
            DOVirtual.Float(from, 0f, win ? 1.5f : 0.3f, SetGlow).SetEase(Ease.OutQuad).SetTarget(this).OnComplete(() => glowLight.enabled = false);
        }

        /// <summary>기대 진행도에 맞춰 빛을 밝히고 본체를 떨게 한다.</summary>
        /// <param name="t">0 = 시작, 1 = 공개 직전</param>
        private void SetBuildUp(float t)
        {
            SetGlow(buildUpIntensity * t);
            shakeTarget.localRotation = shakeBase * Quaternion.Euler(Random.insideUnitSphere * maxShake * t);
        }

        /// <summary>빛 세기를 바꾸고 색을 무지개로 돌린다.</summary>
        /// <param name="intensity">빛 세기</param>
        private void SetGlow(float intensity)
        {
            glowLight.intensity = intensity;
            glowLight.color = Color.HSVToRGB(Mathf.Repeat(Time.time * hueSpeed, 1f), 0.7f, 1f);
        }
    }
}

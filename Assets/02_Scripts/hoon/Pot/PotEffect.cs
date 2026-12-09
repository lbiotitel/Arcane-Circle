using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Pot
{
    // 항아리 연출: 넣을 때 꿀렁임, 끓을 때 떨림·거품, 결과별 빛·연기, 높은 등급 빛기둥과 합창, 확률표
    public class PotEffect : MonoBehaviour
    {
        private const string COLOR_PROPERTY = "_BaseColor";
        private const string EMISSION_PROPERTY = "_EmissionColor";

        [SerializeField] private Transform body;              // 꿀렁이고 떨릴 항아리 모델
        [SerializeField] private Renderer liquid;             // 액체면, 색과 발광을 바꾼다
        [SerializeField] private ParticleSystem bubbles;      // 액체면에서 오르는 거품
        [SerializeField] private ParticleSystem burst;        // 성공할 때 터지는 빛 입자
        [SerializeField] private ParticleSystem smoke;        // 유지·실패할 때 나는 연기
        [SerializeField] private Renderer beam;               // 높은 등급 결과의 빛기둥 (세로 쿼드)
        [SerializeField] private TMP_Text oddsLabel;          // 항아리 위 확률표
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip insertClip;        // 책이 들어갈 때 (첨벙)
        [SerializeField] private AudioClip brewClip;          // 끓을 때 (보글보글)
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip keepClip;
        [SerializeField] private AudioClip failClip;
        [SerializeField] private AudioClip grandClip;         // 높은 등급 결과의 합창
        [SerializeField] private Color liquidColor = new Color(0.35f, 0.25f, 0.8f);
        [SerializeField] private float idleGlow = 0.6f;       // 평소 액체 발광 세기
        [SerializeField] private float brewGlow = 2.5f;       // 끓을 때 깜빡이는 최대 발광 세기
        [SerializeField] private float idleBubbleRate = 3f;
        [SerializeField] private float brewBubbleRate = 40f;
        [SerializeField] private Vector3 insertPunch = new Vector3(0.15f, -0.2f, 0.15f);   // 넣을 때 늘었다 줄어드는 크기
        [SerializeField] private Vector3 failPunch = new Vector3(0.2f, -0.35f, 0.2f);      // 실패할 때 털썩 주저앉는 크기
        [SerializeField] private float brewShake = 6f;        // 끓을 때 흔들리는 각도
        [SerializeField] private Color keepSmokeColor = new Color(0.85f, 0.85f, 0.85f, 0.8f);
        [SerializeField] private Color failSmokeColor = new Color(0.1f, 0.08f, 0.12f, 0.9f);
        [SerializeField] private float beamHeight = 3f;
        [SerializeField] private float beamWidth = 0.6f;
        [SerializeField] private float beamDuration = 3f;     // 빛기둥이 서 있다가 사라질 때까지 (초)

        private Material liquidMaterial;   // 이 항아리만 색을 바꾸려고 만든 인스턴스
        private Material beamMaterial;
        private Vector3 bodyScale;
        private Tween glowTween;

        /// <summary>머티리얼 인스턴스를 만들고 평소 상태로 맞춘다.</summary>
        private void Awake()
        {
            liquidMaterial = liquid.material;
            beamMaterial = beam.material;
            bodyScale = body.localScale;
            beam.enabled = false;
            SetLiquid(liquidColor, idleGlow);
            SetBubbleRate(idleBubbleRate);
        }

        /// <summary>트윈과 머티리얼 인스턴스를 정리한다.</summary>
        private void OnDestroy()
        {
            body.DOKill();
            glowTween?.Kill();
            Destroy(liquidMaterial);
            Destroy(beamMaterial);
        }

        /// <summary>확률표와 빛기둥이 카메라를 보게 돌린다.</summary>
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            oddsLabel.transform.rotation = Quaternion.LookRotation(oddsLabel.transform.position - cam.transform.position);
            Vector3 toCamera = cam.transform.position - beam.transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude > 0.001f)
            {
                beam.transform.rotation = Quaternion.LookRotation(-toCamera);
            }
        }

        /// <summary>항아리 위 글자를 바꾼다.</summary>
        /// <param name="text">보여 줄 글자 (리치 텍스트)</param>
        public void ShowText(string text)
        {
            oddsLabel.text = text;
        }

        /// <summary>책이 들어갈 때 꿀렁이고 첨벙 거품을 낸다.</summary>
        public void PlayInsert()
        {
            Punch(insertPunch);
            bubbles.Emit(15);
            Play(insertClip);
        }

        /// <summary>정해진 시간 동안 떨리고 거품이 끓고 액체가 깜빡인다.</summary>
        /// <param name="duration">끓는 시간 (초)</param>
        public void PlayBrew(float duration)
        {
            body.DOKill(true);
            body.DOShakeRotation(duration, new Vector3(brewShake, 0f, brewShake), 25, 90f, false);
            SetBubbleRate(brewBubbleRate);
            glowTween?.Kill();
            glowTween = DOTween.To(() => idleGlow, glow => SetLiquid(liquidColor, glow), brewGlow, 0.15f).SetLoops(-1, LoopType.Yoyo);
            Play(brewClip);
        }

        /// <summary>결과에 맞는 연출을 낸다. 높은 등급이면 빛기둥과 합창도 낸다.</summary>
        /// <param name="result">합성 결과</param>
        /// <param name="color">나온 책의 등급 색</param>
        /// <param name="grand">높은 등급 연출을 낼지</param>
        public void PlayResult(EPotResult result, Color color, bool grand)
        {
            glowTween?.Kill();
            SetBubbleRate(idleBubbleRate);
            body.DOKill(true);
            body.localRotation = Quaternion.identity;
            audioSource.Stop();
            if (result == EPotResult.Success)
            {
                ParticleSystem.MainModule main = burst.main;
                main.startColor = color;
                burst.Play();
                Punch(insertPunch);
                FlashLiquid(color);
                Play(successClip);
            }
            else if (result == EPotResult.Keep)
            {
                PlaySmoke(keepSmokeColor);
                Punch(insertPunch * 0.5f);
                FlashLiquid(color);
                Play(keepClip);
            }
            else
            {
                PlaySmoke(failSmokeColor);
                Punch(failPunch);
                SetLiquid(liquidColor, idleGlow);
                Play(failClip);
            }
            if (grand)
            {
                PlayBeam(color);
                Play(grandClip);
            }
        }

        /// <summary>원래 크기에서 늘었다 줄어드는 탄성 트윈을 준다.</summary>
        /// <param name="punch">늘어날 크기</param>
        private void Punch(Vector3 punch)
        {
            body.DOKill(true);
            body.localScale = bodyScale;
            body.DOPunchScale(Vector3.Scale(punch, bodyScale), 0.45f, 6, 0.6f);
        }

        /// <summary>액체를 결과 색으로 밝게 빛냈다가 원래 색으로 돌린다.</summary>
        /// <param name="color">빛낼 색</param>
        private void FlashLiquid(Color color)
        {
            glowTween = DOTween.To(() => 0f, t => SetLiquid(Color.Lerp(color, liquidColor, t), Mathf.Lerp(brewGlow, idleGlow, t)), 1f, 1.5f);
        }

        /// <summary>연기 색을 정하고 한 번 피운다.</summary>
        /// <param name="color">연기 색</param>
        private void PlaySmoke(Color color)
        {
            ParticleSystem.MainModule main = smoke.main;
            main.startColor = color;
            smoke.Play();
        }

        /// <summary>등급 색 빛기둥을 세웠다가 서서히 사라지게 한다.</summary>
        /// <param name="color">빛기둥 색</param>
        private void PlayBeam(Color color)
        {
            beam.enabled = true;
            beam.transform.localScale = new Vector3(beamWidth, beamHeight, 1f);
            beam.transform.localPosition = new Vector3(0f, beamHeight * 0.5f, 0f);
            beamMaterial.DOKill();
            beamMaterial.SetColor(COLOR_PROPERTY, color);
            beamMaterial.DOFade(0f, COLOR_PROPERTY, beamDuration).SetEase(Ease.InQuad).OnComplete(() => beam.enabled = false);
        }

        /// <summary>액체 색과 발광 세기를 바꾼다.</summary>
        /// <param name="color">액체 색</param>
        /// <param name="glow">발광 세기</param>
        private void SetLiquid(Color color, float glow)
        {
            liquidMaterial.SetColor(COLOR_PROPERTY, color);
            liquidMaterial.SetColor(EMISSION_PROPERTY, color * glow);
        }

        /// <summary>거품이 오르는 양을 바꾼다.</summary>
        /// <param name="rate">초당 거품 수</param>
        private void SetBubbleRate(float rate)
        {
            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.rateOverTime = rate;
        }

        /// <summary>효과음이 있으면 한 번 재생한다.</summary>
        /// <param name="clip">재생할 효과음</param>
        private void Play(AudioClip clip)
        {
            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}

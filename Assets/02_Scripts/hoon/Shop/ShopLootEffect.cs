using Items;
using UnityEngine;

namespace Shop
{
    // 진열된 마법서의 등급 연출: 바닥 오라, 빛기둥, 오르는 입자, 팝업 후 떠서 회전
    public class ShopLootEffect : MonoBehaviour
    {
        private const string COLOR_PROPERTY = "_BaseColor";
        private const float POP_DURATION = 0.35f;
        private const float POP_OVERSHOOT = 1.70158f;   // 팝업이 목표보다 살짝 튀어 오르는 정도

        [SerializeField] private Renderer groundGlow;    // 바닥 오라 (눕힌 쿼드)
        [SerializeField] private Renderer beam;          // 빛기둥 (세로 쿼드, 카메라 쪽으로 돈다)
        [SerializeField] private ParticleSystem sparkles; // 기둥 안에서 오르는 입자
        [SerializeField] private float[] beamHeights = { 0f, 0.9f, 1.2f, 1.5f };   // 노말~레전드 빛기둥 높이, 0이면 없음
        [SerializeField] private float beamWidth = 0.45f;
        [SerializeField] private float floatHeight = 0.15f;   // 팝업 후 떠 있는 높이
        [SerializeField] private float bobAmplitude = 0.03f;  // 위아래 흔들림 폭
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float spinSpeed = 60f;       // 초당 회전 각도
        [SerializeField] private float pulseSpeed = 2.5f;     // 바닥 오라 맥동 속도
        [SerializeField] private float sparkleRatePerGrade = 14f;
        [SerializeField] private float sparkleSpeedPerGrade = 0.2f;

        private Material glowMaterial;   // 칸마다 색을 따로 바꾸려고 만든 인스턴스
        private Material beamMaterial;
        private Transform model;       // 떠서 도는 진열 모델
        private Vector3 modelScale;    // 팝업이 끝났을 때의 크기
        private Color color;
        private float glowAlpha;
        private float elapsed;

        /// <summary>머티리얼 인스턴스를 만들고 연출을 꺼 둔다.</summary>
        private void Awake()
        {
            glowMaterial = groundGlow.material;
            beamMaterial = beam.material;
            Stop();
        }

        /// <summary>만든 머티리얼 인스턴스를 없앤다.</summary>
        private void OnDestroy()
        {
            Destroy(glowMaterial);
            Destroy(beamMaterial);
        }

        /// <summary>등급 색과 세기로 연출을 켜고 모델 팝업을 시작한다.</summary>
        /// <param name="grade">진열된 아이템 등급</param>
        /// <param name="target">떠서 돌 진열 모델</param>
        public void Play(EItemGrade grade, Transform target)
        {
            int level = Mathf.Min((int)grade, beamHeights.Length - 1);
            color = ShopFormat.GradeColor(grade);
            glowAlpha = 0.5f + 0.15f * level;
            model = target;
            modelScale = target.localScale;
            elapsed = 0f;

            groundGlow.enabled = true;
            groundGlow.transform.localScale = Vector3.one * (0.7f + 0.15f * level);

            float height = beamHeights[level];
            beam.enabled = height > 0f;
            beam.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            beam.transform.localScale = new Vector3(beamWidth, height, 1f);
            SetColor(beamMaterial, color, 1f);

            sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (level > 0)
            {
                ParticleSystem.MainModule main = sparkles.main;
                main.startColor = color;
                main.startSpeed = sparkleSpeedPerGrade * level;
                ParticleSystem.EmissionModule emission = sparkles.emission;
                emission.rateOverTime = sparkleRatePerGrade * level;
                sparkles.Play();
            }
            UpdateModel();
        }

        /// <summary>모든 연출을 끈다.</summary>
        public void Stop()
        {
            model = null;
            groundGlow.enabled = false;
            beam.enabled = false;
            sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>모델을 움직이고 바닥 오라를 맥동시키며 빛기둥을 카메라 쪽으로 돌린다.</summary>
        private void LateUpdate()
        {
            if (model == null)
            {
                return;
            }
            elapsed += Time.deltaTime;
            UpdateModel();
            SetColor(glowMaterial, color, glowAlpha * (0.75f + 0.25f * Mathf.Sin(elapsed * pulseSpeed)));
            FaceCamera();
        }

        /// <summary>팝업 중이면 튀어 오르며 커지고, 끝나면 떠서 흔들리며 돈다.</summary>
        private void UpdateModel()
        {
            float pop = EaseOutBack(Mathf.Clamp01(elapsed / POP_DURATION));
            float bob = elapsed > POP_DURATION ? Mathf.Sin((elapsed - POP_DURATION) * bobSpeed) * bobAmplitude : 0f;
            model.localScale = modelScale * Mathf.Max(pop, 0f);
            model.localPosition = new Vector3(0f, floatHeight * pop + bob, 0f);
            model.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        /// <summary>빛기둥 쿼드를 세운 채로 카메라를 보게 돌린다.</summary>
        private void FaceCamera()
        {
            Camera cam = Camera.main;
            if (cam == null || !beam.enabled)
            {
                return;
            }
            Vector3 away = beam.transform.position - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
            {
                beam.transform.rotation = Quaternion.LookRotation(away);
            }
        }

        /// <summary>머티리얼 색을 알파와 함께 바꾼다.</summary>
        /// <param name="target">바꿀 머티리얼</param>
        /// <param name="tint">색</param>
        /// <param name="alpha">투명도</param>
        private static void SetColor(Material target, Color tint, float alpha)
        {
            tint.a = alpha;
            target.SetColor(COLOR_PROPERTY, tint);
        }

        /// <summary>목표를 살짝 넘었다가 돌아오는 감속 곡선.</summary>
        /// <param name="t">0~1 진행도</param>
        /// <returns>곡선 값</returns>
        private static float EaseOutBack(float t)
        {
            float p = t - 1f;
            return 1f + (POP_OVERSHOOT + 1f) * p * p * p + POP_OVERSHOOT * p * p;
        }
    }
}

using DG.Tweening;
using UnityEngine;

namespace RunSystem
{
    // 제목 화면이 켜져 있는 동안 이따금 먼 하늘에 별똥별 같은 운석을 하나씩 떨어뜨리고 카메라를 흔든다 (제목·메뉴 묶음에 붙인다)
    public class TitleMeteor : MonoBehaviour
    {
        [SerializeField] private Camera view;   // 흔들 카메라
        [SerializeField, Min(0f)] private float shakeDuration = 0.5f;
        [SerializeField, Min(0f)] private float shakeStrength = 0.048f;   // 운석 크기 1마다 흔들리는 폭 (m)
        private Vector3 viewHome;   // 흔들기 전 카메라 자리

        [SerializeField, Min(0f)] private float minInterval = 8f;    // 다음 운석까지 가장 짧은 시간 (초)
        [SerializeField, Min(0f)] private float maxInterval = 12f;   // 다음 운석까지 가장 긴 시간 (초)
        [SerializeField, Min(0.1f)] private float fallDuration = 5f;

        [SerializeField, Min(1f)] private float distance = 40f;   // 카메라에서 운석까지 거리 (m), 안개가 끝나는 45m보다 가까워야 보인다
        [SerializeField] private Rect startArea = new Rect(0.05f, 1.03f, 0.95f, 0.05f);   // 나타날 자리 범위 (화면 비율, 1보다 크면 화면 밖)
        [SerializeField] private Vector2 drift = new Vector2(0.25f, 0.55f);     // 떨어지며 옆으로 가는 거리 범위 (화면 비율)
        [SerializeField] private Vector2 horizon = new Vector2(0.565f, 0.58f);   // 사라질 지평선 높이 범위 (화면 비율)

        [SerializeField] private Vector2 meteorScale = new Vector2(1.5f, 4.5f);   // 운석 크기 범위
        [SerializeField, Min(0.1f)] private float explosionRatio = 2f;            // 운석 크기에 곱할 폭발 크기
        [SerializeField, Min(1f)] private float tailLength = 5f;   // 꼬리가 남아 있는 시간 배율
        private ParticleSystem meteor;
        private ParticleSystem explosion;

        private Sequence sequence;

        /// <summary>어드레서블로 올라온 파티클을 꺼내 만들고 카메라 자리를 기억한다.</summary>
        private void Awake()
        {
            viewHome = view.transform.position;
            meteor = Create(Defines.Resource.Vfx.TITLE_METEOR);
            explosion = Create(Defines.Resource.Vfx.TITLE_METEOR_EXPLOSION);
            StretchTail();
        }

        /// <summary>제목 화면이 켜지면 운석을 떨어뜨리기 시작한다.</summary>
        private void OnEnable()
        {
            Drop();
        }

        /// <summary>제목 화면이 꺼지면 운석을 지우고 카메라를 제자리로 돌린다.</summary>
        private void OnDisable()
        {
            sequence.Kill();
            if (view != null) view.transform.position = viewHome;
            if (meteor != null) meteor.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (explosion != null) explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>만든 파티클을 치운다.</summary>
        private void OnDestroy()
        {
            if (meteor != null) Destroy(meteor.gameObject);
            if (explosion != null) Destroy(explosion.gameObject);
        }

        /// <summary>주소의 파티클을 멈춘 채로 만든다.</summary>
        /// <param name="address">파티클 프리팹 주소</param>
        /// <returns>만든 파티클</returns>
        private ParticleSystem Create(string address)
        {
            ParticleSystem particle = Instantiate(Managers.Resource.Get<GameObject>(address)).GetComponent<ParticleSystem>();
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return particle;
        }

        /// <summary>꼬리 입자를 오래 남기고, 그만큼 느리게 해 퍼지는 폭은 그대로 둔다.</summary>
        private void StretchTail()
        {
            foreach (ParticleSystem tail in meteor.GetComponentsInChildren<ParticleSystem>())
            {
                if (tail == meteor) continue;
                ParticleSystem.MainModule main = tail.main;
                main.startLifetime = Multiply(main.startLifetime, tailLength);
                main.startSpeed = Multiply(main.startSpeed, 1f / tailLength);
            }
        }

        /// <summary>파티클 값의 최소·최대에 배율을 곱한다.</summary>
        /// <param name="value">파티클 값</param>
        /// <param name="scale">배율</param>
        /// <returns>곱한 값</returns>
        private ParticleSystem.MinMaxCurve Multiply(ParticleSystem.MinMaxCurve value, float scale)
        {
            value.constantMin *= scale;
            value.constantMax *= scale;
            return value;
        }

        /// <summary>크기와 자리를 새로 뽑아 잠시 기다렸다가 운석 하나를 떨어뜨리고, 지평선에 닿아 흔들림이 끝나면 다시 반복한다.</summary>
        private void Drop()
        {
            float scale = Random.Range(meteorScale.x, meteorScale.y);
            Vector3 start = PickStart();
            Vector3 landing = view.ViewportToWorldPoint(PickLanding(start));
            start = view.ViewportToWorldPoint(start);
            sequence = DOTween.Sequence()
                .AppendInterval(Random.Range(minInterval, maxInterval))
                .AppendCallback(() => Launch(start, landing, scale))
                .Append(meteor.transform.DOMove(landing, fallDuration).SetEase(Ease.Linear))
                .AppendCallback(() => Impact(landing, scale))
                .Append(view.transform.DOShakePosition(shakeDuration, shakeStrength * scale, 18))
                .OnComplete(Drop);
        }

        /// <summary>화면 위쪽에서 운석이 나타날 자리를 무작위로 고른다.</summary>
        /// <returns>나타날 자리 (화면 비율, z는 카메라에서 거리)</returns>
        private Vector3 PickStart()
        {
            return new Vector3(Random.Range(startArea.xMin, startArea.xMax), Random.Range(startArea.yMin, startArea.yMax), distance);
        }

        /// <summary>나타난 자리에서 화면이 넓게 남은 쪽 지평선에 떨어질 자리를 무작위로 고른다.</summary>
        /// <param name="start">나타날 자리 (화면 비율)</param>
        /// <returns>떨어질 자리 (화면 비율, z는 카메라에서 거리)</returns>
        private Vector3 PickLanding(Vector3 start)
        {
            float side = start.x > 0.5f ? -1f : 1f;
            return new Vector3(start.x + side * Random.Range(drift.x, drift.y), Random.Range(horizon.x, horizon.y), distance);
        }

        /// <summary>운석을 출발 자리로 옮겨 불꽃을 켠다.</summary>
        /// <param name="start">나타날 자리</param>
        /// <param name="landing">떨어질 자리</param>
        /// <param name="scale">운석 크기</param>
        private void Launch(Vector3 start, Vector3 landing, float scale)
        {
            meteor.transform.localScale = Vector3.one * scale;
            meteor.transform.position = start;
            meteor.transform.LookAt(landing);
            meteor.Play(true);
        }

        /// <summary>운석의 불꽃을 끄고 그 자리에 폭발을 터뜨린다.</summary>
        /// <param name="landing">떨어진 자리</param>
        /// <param name="scale">운석 크기</param>
        private void Impact(Vector3 landing, float scale)
        {
            meteor.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            meteor.Clear(false);   // 알맹이만 바로 지우고 꼬리는 남긴다
            explosion.transform.position = landing;
            explosion.transform.localScale = Vector3.one * (scale * explosionRatio);
            explosion.Play(true);
        }
    }
}

using UnityEngine;

namespace Skills
{
    // 날아가는 스킬 VFX 하나, 도착하면 방출을 멈추고 lifetime이 지나면 반납된다, Beam은 제자리에서 대상을 바라보며 여러 번 때린다
    public class Projectile
    {
        private readonly Vector3 selfPosition;   // 시전 순간의 시전자 위치
        private readonly ParticleSystem particle;  // 도착 때 방출을 멈출 파티클 (자식 포함)
        private readonly Vector3 jitter;           // 발마다 다른 시작 위치 흔들림
        private int hitsDone;                      // 지금까지 때린 횟수
        private Vector3 lastTargetPosition;      // 대상이 사라져도 마지막 위치로 날아간다
        private float elapsed;
        private bool arrived;

        public SkillContext Context { get; }
        public GameObject Instance { get; }   // 풀에서 꺼낸 VFX
        public GameObject Prefab { get; }     // 돌려줄 풀의 키
        public Vector3 HitPosition => Context.Data.Vfx.MotionType == ESkillMotionType.Beam ? lastTargetPosition : Instance.transform.position;   // 도착 VFX를 낼 위치

        /// <summary>시전 정보와 풀에서 꺼낸 VFX로 만들고 시작 위치에서 파티클을 처음부터 재생한다.</summary>
        /// <param name="context">시전 정보</param>
        /// <param name="instance">VFX 인스턴스</param>
        /// <param name="prefab">VFX 프리팹 (풀 키)</param>
        public Projectile(SkillContext context, GameObject instance, GameObject prefab)
        {
            Context = context;
            Instance = instance;
            Prefab = prefab;
            selfPosition = context.Self.transform.position;
            lastTargetPosition = context.Target.TargetPoint.position;
            jitter = Random.insideUnitSphere * context.Data.Vfx.SpawnSpread;
            Instance.transform.position = SkillMotion.Evaluate(context.Data.Vfx, selfPosition, lastTargetPosition, 0f, jitter);
            if (context.Data.Vfx.MotionType == ESkillMotionType.Beam) FaceTarget();
            particle = instance.GetComponentInChildren<ParticleSystem>();
            if (particle != null)
            {
                particle.Clear(true);
                particle.Play(true);
            }
        }

        /// <summary>도착 전에는 VFX를 옮기고, 이번 프레임에 때린 횟수를 알려 주며, lifetime이 끝났는지 반환한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="hits">이번 프레임에 때린 횟수</param>
        /// <returns>lifetime이 끝나 반납할지</returns>
        public bool Tick(float deltaTime, out int hits)
        {
            SkillVfxData vfx = Context.Data.Vfx;
            elapsed += deltaTime;
            hits = 0;
            if (!arrived)
            {
                Move(vfx);
                int total = vfx.HitsPerCast;
                int due = elapsed >= vfx.Duration ? total : vfx.MotionType == ESkillMotionType.Beam ? Mathf.FloorToInt(elapsed / vfx.Duration * total) : 0;
                hits = due - hitsDone;
                hitsDone = due;
                if (elapsed >= vfx.Duration)
                {
                    arrived = true;
                    if (particle != null)
                    {
                        particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // 남은 꼬리는 자연스럽게 사라진다
                    }
                }
            }
            return elapsed >= vfx.Lifetime;
        }

        /// <summary>진행도에 맞게 VFX를 옮기고 진행 방향을 보게 한다. Beam은 대상을 바라보게만 한다.</summary>
        /// <param name="vfx">움직임 데이터</param>
        private void Move(SkillVfxData vfx)
        {
            Transform target = (Context.Target as Object) != null ? Context.Target.TargetPoint : null;
            if (target != null)
            {
                lastTargetPosition = target.position;
            }
            if (vfx.MotionType == ESkillMotionType.Beam)
            {
                FaceTarget();
                return;
            }
            Vector3 previous = Instance.transform.position;
            Vector3 next = SkillMotion.Evaluate(vfx, selfPosition, lastTargetPosition, elapsed / vfx.Duration, jitter);
            Instance.transform.position = next;
            if ((next - previous).sqrMagnitude > 0.000001f)
            {
                Instance.transform.rotation = Quaternion.LookRotation(next - previous);
            }
        }

        /// <summary>VFX가 대상의 마지막 위치를 바라보게 한다.</summary>
        private void FaceTarget()
        {
            Vector3 direction = lastTargetPosition - Instance.transform.position;
            if (direction.sqrMagnitude > 0.000001f) Instance.transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}

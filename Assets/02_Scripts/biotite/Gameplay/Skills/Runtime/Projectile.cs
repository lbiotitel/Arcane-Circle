using UnityEngine;

namespace Skills
{
    // 날아가는 스킬 VFX 하나, 도착하면 방출을 멈추고 lifetime이 지나면 반납된다
    public class Projectile
    {
        private readonly Vector3 selfPosition;   // 시전 순간의 시전자 위치
        private readonly ParticleSystem particle;  // 도착 때 방출을 멈출 파티클 (자식 포함)
        private Vector3 lastTargetPosition;      // 대상이 사라져도 마지막 위치로 날아간다
        private float elapsed;
        private bool arrived;

        public SkillContext Context { get; }
        public GameObject Instance { get; }   // 풀에서 꺼낸 VFX
        public GameObject Prefab { get; }     // 돌려줄 풀의 키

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
            Instance.transform.position = SkillMotion.Evaluate(context.Data.Vfx, selfPosition, lastTargetPosition, 0f);
            particle = instance.GetComponentInChildren<ParticleSystem>();
            if (particle != null)
            {
                particle.Clear(true);
                particle.Play(true);
            }
        }

        /// <summary>도착 전에는 VFX를 옮기고, 도착한 프레임을 알려 주며, lifetime이 끝났는지 반환한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="justArrived">이번 프레임에 도착했는지</param>
        /// <returns>lifetime이 끝나 반납할지</returns>
        public bool Tick(float deltaTime, out bool justArrived)
        {
            SkillVfxData vfx = Context.Data.Vfx;
            elapsed += deltaTime;
            justArrived = false;
            if (!arrived)
            {
                Move(vfx);
                if (elapsed >= vfx.Duration)
                {
                    arrived = true;
                    justArrived = true;
                    if (particle != null)
                    {
                        particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // 남은 꼬리는 자연스럽게 사라진다
                    }
                }
            }
            return elapsed >= vfx.Lifetime;
        }

        /// <summary>진행도에 맞게 VFX를 옮기고 진행 방향을 보게 한다.</summary>
        /// <param name="vfx">움직임 데이터</param>
        private void Move(SkillVfxData vfx)
        {
            Transform target = (Context.Target as Object) != null ? Context.Target.TargetPoint : null;
            if (target != null)
            {
                lastTargetPosition = target.position;
            }
            Vector3 previous = Instance.transform.position;
            Vector3 next = SkillMotion.Evaluate(vfx, selfPosition, lastTargetPosition, elapsed / vfx.Duration);
            Instance.transform.position = next;
            if ((next - previous).sqrMagnitude > 0.000001f)
            {
                Instance.transform.rotation = Quaternion.LookRotation(next - previous);
            }
        }
    }
}

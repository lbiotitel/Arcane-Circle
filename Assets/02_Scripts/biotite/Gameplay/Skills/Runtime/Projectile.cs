using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 스킬 VFX 하나, 노린 대상이 있으면 직선은 그 대상을 따라가 그 대상만, 원은 대상 몸 가운데 주변의 적 전부를, 빔은 대상 쪽을 여러 번 때린다 (대상이 없으면 조준점으로 비유도 비행하고 직선은 처음 닿은 적)
    public class Projectile
    {
        private const float HIT_HEIGHT = 0.6f;    // 직선 판정 높이 (바닥 위 m)
        private const float AREA_HEIGHT = 2f;     // 원 판정 기둥 높이 (m)
        private const float BEAM_BELOW = 2f;     // 빔 판정이 총구·끝보다 아래로 내려가는 깊이 (m)
        private const float BEAM_ABOVE = 0.5f;   // 빔 판정이 총구·끝보다 위로 올라가는 높이 (m)
        private static readonly Collider[] Overlaps = new Collider[64];

        private readonly Vector3 selfPosition;     // 시전 순간의 시전 위치 (손이 있으면 손, 없으면 발밑)
        private readonly bool fromHand;            // 손에서 쏘는지 (시작 오프셋을 더하지 않음)
        private readonly bool followsHand;         // 손 앞 제자리 VFX라 움직이는 시전자의 손을 따라가는지
        private Vector3 endPosition;               // 대상 직선이면 대상 지점, 빔·조준점 직선이면 사거리 끝, 원이면 중심 (대상을 따라 갱신)
        private ITargetable target;                // 노린 대상, 없거나 도중에 잃으면 null
        private readonly LayerMask hitMask;        // 판정할 적 레이어
        private readonly ParticleSystem particle;  // 도착 때 방출을 멈출 파티클 (자식 포함)
        private readonly Vector3 jitter;           // 발마다 다른 시작 위치 흔들림

        private readonly float duration;           // 날거나 뿜는 시간 (초), 빔은 평타 간격을 넘지 않는다
        private readonly float lifetime;           // 풀에 돌려줄 때까지의 시간 (초)
        private readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();   // 이번 시전에 이미 맞은 적
        private int hitsDone;                      // 빔이 지금까지 때린 횟수
        private float elapsed;
        private bool arrived;

        public SkillContext Context { get; }
        public GameObject Instance { get; }   // 풀에서 꺼낸 VFX
        public GameObject Prefab { get; }     // 돌려줄 풀의 키
        public Vector3 EndPosition => endPosition;
        public bool HasArrived => arrived;    // 다 날아가 판정을 마쳤는지
        public bool IsBeaming => !arrived && Context.Data.Vfx.MotionType == ESkillMotionType.Beam;   // 빔을 뿜는 중인지

        #region 쏘고 나아가기

        /// <summary>시전 정보와 풀에서 꺼낸 VFX로 만들고 시작 위치에서 파티클을 처음부터 재생한다.</summary>
        /// <param name="context">시전 정보</param>
        /// <param name="instance">VFX 인스턴스</param>
        /// <param name="prefab">VFX 프리팹 (풀 키)</param>
        /// <param name="hitMask">판정할 적 레이어</param>
        /// <param name="beamLimit">빔을 뿜을 최대 시간 (초)</param>
        public Projectile(SkillContext context, GameObject instance, GameObject prefab, LayerMask hitMask, float beamLimit)
        {
            Context = context;
            Instance = instance;
            Prefab = prefab;
            this.hitMask = hitMask;
            SkillVfxData vfx = context.Data.Vfx;
            duration = vfx.MotionType == ESkillMotionType.Beam ? Mathf.Min(vfx.Duration, beamLimit) : vfx.Duration;
            lifetime = vfx.Lifetime - vfx.Duration + duration;
            fromHand = context.Self.CastPoint != null;
            followsHand = fromHand && vfx.SpawnOrigin == ESpawnOrigin.Self && vfx.MotionType == ESkillMotionType.Impact;
            selfPosition = GetCastPosition(context.Self);
            target = context.AimTarget;
            endPosition = FindEnd(vfx, context.AimPoint);
            jitter = Random.insideUnitSphere * vfx.SpawnSpread;
            Instance.transform.position = SkillMotion.Evaluate(vfx, selfPosition, endPosition, 0f, jitter, !fromHand);
            if (vfx.MotionType == ESkillMotionType.Beam || vfx.MotionType == ESkillMotionType.Impact) FaceEnd();
            particle = instance.GetComponentInChildren<ParticleSystem>();
            if (particle != null)
            {
                particle.Clear(true);
                particle.Play(true);
            }
        }

        /// <summary>도착 전에는 VFX를 옮기며 판정하고, 이번 프레임에 맞은 적과 도착 VFX 위치를 채운 뒤 lifetime이 끝났는지 반환한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="hits">이번 프레임에 맞은 적 (때린 횟수만큼 중복)</param>
        /// <param name="impacts">이번 프레임에 도착 VFX를 낼 위치</param>
        /// <returns>lifetime이 끝나 반납할지</returns>
        public bool Tick(float deltaTime, List<IDamageable> hits, List<Vector3> impacts)
        {
            SkillVfxData vfx = Context.Data.Vfx;
            elapsed += deltaTime;
            if (followsHand) Instance.transform.position = Context.Self.CastPoint.position + jitter;
            if (arrived) return elapsed >= lifetime;
            Vector3 previous = Instance.transform.position;
            if (target != null && !target.IsTargetable) target = null;   // 죽거나 풀에 돌아가면 대상을 버리고 마지막 위치까지 날며 닿은 적을 맞힌다
            if (target != null) endPosition = FindEnd(vfx, target.Position);
            Move(vfx);
            if (vfx.MotionType == ESkillMotionType.Beam)
            {
                int total = vfx.HitsPerCast;
                int due = elapsed >= duration ? total : Mathf.FloorToInt(elapsed / duration * total);
                for (; hitsDone < due; hitsDone++) Strike(vfx, hits, impacts);
            }
            else if (vfx.IsLine && target != null)
            {
                if (elapsed >= duration) HitTarget(hits, impacts);
            }
            else if (vfx.IsLine)
            {
                if (TrySweep(previous, Instance.transform.position, vfx.LineHalfWidth, out IDamageable target))
                {
                    hits.Add(target);
                    impacts.Add(Instance.transform.position);
                    Arrive();
                    return false;
                }
            }
            else if (elapsed >= duration)
            {
                Strike(vfx, hits, impacts);
            }
            if (elapsed >= duration) Arrive();
            return elapsed >= lifetime;
        }

        /// <summary>VFX 없이 바로 한 번 판정한다 (대상 직선은 그 대상, 그 밖의 직선은 범위 전부, 원은 중심의 적 전부).</summary>
        /// <param name="context">시전 정보</param>
        /// <param name="hitMask">판정할 적 레이어</param>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="impacts">도착 VFX 위치를 채울 목록</param>
        public static void StrikeInstant(SkillContext context, LayerMask hitMask, List<IDamageable> hits, List<Vector3> impacts)
        {
            SkillVfxData vfx = context.Data.Vfx;
            Vector3 self = GetCastPosition(context.Self);
            ITargetable aimTarget = context.AimTarget != null && context.AimTarget.IsTargetable ? context.AimTarget : null;
            Vector3 end = GetEndPosition(vfx, self, context.AimPoint, aimTarget);
            if (aimTarget != null && IsHoming(vfx))
            {
                if (aimTarget is IDamageable damageable) hits.Add(damageable);
                impacts.Add(end);
            }
            else if (vfx.IsLine) CollectLine(new Vector3(self.x, end.y, self.z), end, vfx.LineHalfWidth, hitMask, hits, impacts);
            else CollectCircle(end, vfx.Radius, hitMask, hits, impacts);
        }

        /// <summary>진행도에 맞게 VFX를 옮기고 진행 방향을 보게 한다. 빔은 끝을 바라보게만 한다.</summary>
        /// <param name="vfx">움직임 데이터</param>
        private void Move(SkillVfxData vfx)
        {
            if (followsHand) return;
            if (vfx.MotionType == ESkillMotionType.Beam)
            {
                FaceEnd();
                return;
            }
            Vector3 previous = Instance.transform.position;
            Vector3 next = SkillMotion.Evaluate(vfx, selfPosition, endPosition, elapsed / duration, jitter, !fromHand);
            Instance.transform.position = next;
            if ((next - previous).sqrMagnitude > 0.000001f) Instance.transform.rotation = Quaternion.LookRotation(next - previous);
        }

        /// <summary>도착 처리: 판정을 끝내고 방출을 멈춘 뒤, 날아온 탄이면 핵 입자만 지운다 (남은 꼬리는 자연스럽게 사라진다).</summary>
        public void Arrive()
        {
            arrived = true;
            if (particle == null) return;
            particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            ESkillMotionType motion = Context.Data.Vfx.MotionType;
            if (motion != ESkillMotionType.Straight && motion != ESkillMotionType.Bezier) return;
            foreach (ParticleSystem part in Instance.GetComponentsInChildren<ParticleSystem>())
                if (part.main.simulationSpace == ParticleSystemSimulationSpace.Local) part.Clear(false);   // 로컬 = 탄을 따라다니는 핵
        }

        /// <summary>VFX가 끝 위치를 바라보게 한다.</summary>
        private void FaceEnd()
        {
            Vector3 direction = endPosition - Instance.transform.position;
            if (direction.sqrMagnitude > 0.000001f) Instance.transform.rotation = Quaternion.LookRotation(direction);
        }

        #endregion

        #region 도착할 곳 정하기

        /// <summary>대상이 있으면 단일·광역은 대상 몸 가운데, 빔은 대상 방향 사거리 끝(판정 높이)을, 대상이 없으면 조준점(빔은 조준점 쪽 사거리 끝)을 반환한다.</summary>
        /// <param name="vfx">범위 데이터</param>
        /// <param name="self">시전자 위치</param>
        /// <param name="aim">조준한 바닥 지점</param>
        /// <param name="aimTarget">노린 대상, 없으면 null</param>
        /// <returns>날아갈 끝 위치</returns>
        private static Vector3 GetEndPosition(SkillVfxData vfx, Vector3 self, Vector3 aim, ITargetable aimTarget)
        {
            if (aimTarget != null && aimTarget.IsTargetable)
            {
                if (!vfx.IsLine || IsHoming(vfx)) return aimTarget.TargetPoint.position;   // 단일·광역은 몸 가운데로
                aim = aimTarget.Position;   // 빔은 발밑 기준 판정 높이로
            }
            if (!vfx.IsLine) return aim;
            if (IsHoming(vfx)) return aim + Vector3.up * HIT_HEIGHT;   // 연발 도중 대상이 죽었으면 노렸던 자리에서 끝난다
            Vector3 direction = aim - self;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
            return new Vector3(self.x, aim.y + HIT_HEIGHT, self.z) + direction.normalized * vfx.Range;
        }

        /// <summary>날아갈 끝을 구한다, 빔은 총구에서 대상 쪽으로 시전자 사거리까지 (대상이 더 멀면 대상까지) 뻗는다.</summary>
        /// <param name="vfx">범위 데이터</param>
        /// <param name="aim">대상이나 조준점의 위치</param>
        /// <returns>끝 위치</returns>
        private Vector3 FindEnd(SkillVfxData vfx, Vector3 aim)
        {
            Vector3 end = GetEndPosition(vfx, selfPosition, aim, target);
            if (vfx.MotionType != ESkillMotionType.Beam || !vfx.IsLine) return end;
            Vector3 start = new Vector3(selfPosition.x, end.y, selfPosition.z);
            float reach = Mathf.Max((float)Context.Self.Stats.GetValue(EStatType.AttackRange), Vector3.Distance(new Vector3(aim.x, end.y, aim.z), start));
            return start + (end - start).normalized * reach;
        }

        /// <summary>시전자의 손 위치를, 손이 없으면 발밑을 반환한다.</summary>
        /// <param name="self">시전자</param>
        /// <returns>시전 위치</returns>
        private static Vector3 GetCastPosition(ISkillUser self)
        {
            return self.CastPoint != null ? self.CastPoint.position : self.Position;
        }

        /// <summary>대상이 있을 때 그 대상만 맞히는 단일 직선 투사체인지 (빔은 제외).</summary>
        /// <param name="vfx">범위 데이터</param>
        /// <returns>대상을 따라가는 투사체인지</returns>
        private static bool IsHoming(SkillVfxData vfx)
        {
            return vfx.IsLine && vfx.MotionType != ESkillMotionType.Beam;
        }

        #endregion

        #region 맞은 상대 모으기

        /// <summary>범위 모양에 맞춰 한 번 때린다 (직선 빔은 처음 맞은 적마다, 원은 중심에 도착 VFX).</summary>
        /// <param name="vfx">범위 데이터</param>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="impacts">도착 VFX 위치를 채울 목록</param>
        private void Strike(SkillVfxData vfx, List<IDamageable> hits, List<Vector3> impacts)
        {
            if (vfx.IsLine) CollectBeam(vfx.LineHalfWidth, hits, impacts);
            else CollectCircle(endPosition, vfx.Radius, hitMask, hits, impacts);
        }

        /// <summary>도착한 자리에 VFX를 내고, 대상이 아직 살아 있으면 그 대상만 맞힌다.</summary>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="impacts">도착 VFX 위치를 채울 목록</param>
        private void HitTarget(List<IDamageable> hits, List<Vector3> impacts)
        {
            if (target.IsTargetable && target is IDamageable damageable) hits.Add(damageable);
            impacts.Add(endPosition);
        }

        /// <summary>이번 명중을 세는 무게를 구한다: 적마다 첫 타격은 한 번에 때리는 횟수, 그 뒤는 0.</summary>
        /// <param name="hit">맞은 적</param>
        /// <returns>명중으로 세는 무게</returns>
        public int TakeHitWeight(IDamageable hit)
        {
            return struck.Add(hit) ? Context.Data.Vfx.HitsPerCast : 0;
        }

        /// <summary>바닥 원(높이 AREA_HEIGHT 기둥) 안의 적을 모두 넣고 중심에 도착 VFX를 둔다.</summary>
        /// <param name="center">원 중심 (바닥)</param>
        /// <param name="radius">반경 (m)</param>
        /// <param name="mask">적 레이어</param>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="impacts">도착 VFX 위치를 채울 목록</param>
        private static void CollectCircle(Vector3 center, float radius, LayerMask mask, List<IDamageable> hits, List<Vector3> impacts)
        {
            int count = Physics.OverlapCapsuleNonAlloc(center, center + Vector3.up * AREA_HEIGHT, radius, Overlaps, mask, QueryTriggerInteraction.Ignore);
            AddTargets(count, hits, null);
            impacts.Add(center);
        }

        /// <summary>위에서 볼 때 불길과 같은 직선 상자 안의 적을 모두 넣고 처음 맞은 적에게만 도착 VFX를 둔다.</summary>
        /// <param name="halfWidth">판정 반폭 (m)</param>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="impacts">도착 VFX 위치를 채울 목록</param>
        private void CollectBeam(float halfWidth, List<IDamageable> hits, List<Vector3> impacts)
        {
            float bottom = Mathf.Min(selfPosition.y, endPosition.y) - BEAM_BELOW;
            float top = Mathf.Max(selfPosition.y, endPosition.y) + BEAM_ABOVE;
            Vector3 along = new Vector3(endPosition.x - selfPosition.x, 0f, endPosition.z - selfPosition.z);
            Vector3 center = new Vector3((selfPosition.x + endPosition.x) * 0.5f, (bottom + top) * 0.5f, (selfPosition.z + endPosition.z) * 0.5f);
            Vector3 half = new Vector3(halfWidth, (top - bottom) * 0.5f, along.magnitude * 0.5f);
            int count = Physics.OverlapBoxNonAlloc(center, half, Overlaps, Quaternion.LookRotation(along), hitMask, QueryTriggerInteraction.Ignore);
            int first = hits.Count;
            AddTargets(count, hits, null);
            for (int i = first; i < hits.Count; i++) if (!struck.Contains(hits[i]) && Context.Self.CanHit(hits[i]) && hits[i] is ITargetable body) impacts.Add(body.TargetPoint.position);
        }

        /// <summary>직선 캡슐 안의 적을 모두 넣고 맞은 적마다 도착 VFX를 둔다.</summary>
        /// <param name="from">직선 시작</param>
        /// <param name="to">직선 끝</param>
        /// <param name="halfWidth">판정 반폭 (m)</param>
        /// <param name="mask">적 레이어</param>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="impacts">도착 VFX 위치를 채울 목록</param>
        private static void CollectLine(Vector3 from, Vector3 to, float halfWidth, LayerMask mask, List<IDamageable> hits, List<Vector3> impacts)
        {
            int count = Physics.OverlapCapsuleNonAlloc(from, to, halfWidth, Overlaps, mask, QueryTriggerInteraction.Ignore);
            AddTargets(count, hits, impacts);
        }

        /// <summary>이번 판정의 콜라이더에서 적을 중복 없이 꺼내 넣는다.</summary>
        /// <param name="count">Overlaps에 채워진 수</param>
        /// <param name="hits">맞은 적을 채울 목록</param>
        /// <param name="positions">적 위치를 채울 목록, null이면 안 채움</param>
        private static void AddTargets(int count, List<IDamageable> hits, List<Vector3> positions)
        {
            int first = hits.Count;   // 이번 판정 안에서만 중복을 거른다
            for (int i = 0; i < count; i++)
            {
                IDamageable target = Overlaps[i].GetComponentInParent<IDamageable>();
                if (target == null || hits.IndexOf(target, first) >= 0) continue;
                hits.Add(target);
                positions?.Add(Overlaps[i].bounds.center);
            }
        }

        /// <summary>지난 위치에서 지금 위치까지 쓸고 지나간 캡슐에서 시작점에 가장 가까운 적을 찾는다.</summary>
        /// <param name="from">지난 위치</param>
        /// <param name="to">지금 위치</param>
        /// <param name="halfWidth">판정 반폭 (m)</param>
        /// <param name="target">처음 닿은 적</param>
        /// <returns>닿은 적이 있는지</returns>
        private bool TrySweep(Vector3 from, Vector3 to, float halfWidth, out IDamageable target)
        {
            target = null;
            float best = float.MaxValue;
            int count = Physics.OverlapCapsuleNonAlloc(from, to, halfWidth, Overlaps, hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable candidate = Overlaps[i].GetComponentInParent<IDamageable>();
                if (candidate == null) continue;
                float distance = (Overlaps[i].ClosestPoint(from) - from).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = candidate;
            }
            return target != null;
        }

        #endregion
    }
}

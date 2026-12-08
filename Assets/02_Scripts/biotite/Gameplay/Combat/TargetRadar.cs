using UnityEngine;

namespace Combat
{
    // 일정 간격으로 주변을 훑어 가장 가까운 공격 대상을 잡아 두는 레이더
    public class TargetRadar
    {
        private readonly float radius;
        private readonly float interval;
        private readonly LayerMask mask;   // 탐색할 레이어 (공격 대상만)
        private readonly Collider[] buffer = new Collider[32];   // 탐색마다 배열을 새로 만들지 않으려고 재사용
        private float timer;   // 다음 탐색까지 남은 시간, 0이면 바로 탐색

        public ITargetable Current { get; private set; }

        /// <summary>탐색 반경·간격·레이어를 받아 만든다.</summary>
        /// <param name="radius">탐색 반경 (m)</param>
        /// <param name="interval">탐색 간격 (초)</param>
        /// <param name="mask">탐색할 레이어</param>
        public TargetRadar(float radius, float interval, LayerMask mask)
        {
            this.radius = radius;
            this.interval = interval;
            this.mask = mask;
        }

        /// <summary>잡은 대상이 사라졌으면 놓고, 간격이 지났거나 대상이 없으면 중심 주변을 훑어 가장 가까운 대상을 Current로 정한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="center">탐색 중심</param>
        public void Tick(float deltaTime, Vector3 center)
        {
            if (Current is Component component && (component == null || !component.gameObject.activeInHierarchy))
            {
                Current = null;   // 부서져 풀에 돌아간 대상에는 쏘지 않는다
            }
            timer -= deltaTime;
            if (timer > 0f && Current != null)   // 대상이 없으면 매 프레임 찾는다
            {
                return;
            }
            timer = interval;
            Current = FindNearest(center);
        }

        /// <summary>잡아 둔 대상을 잊고 다음 Tick에 바로 탐색하게 한다.</summary>
        public void Clear()
        {
            Current = null;
            timer = 0f;
        }

        /// <summary>반경 안의 ITargetable 중 중심에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="center">탐색 중심</param>
        /// <returns>가장 가까운 대상, 없으면 null</returns>
        private ITargetable FindNearest(Vector3 center)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, buffer, mask, QueryTriggerInteraction.Ignore);
            ITargetable nearest = null;
            float nearestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                ITargetable target = buffer[i].GetComponentInParent<ITargetable>();
                if (target == null)
                {
                    continue;
                }
                float sqr = (target.TargetPoint.position - center).sqrMagnitude;
                if (sqr < nearestSqr)
                {
                    nearest = target;
                    nearestSqr = sqr;
                }
            }
            return nearest;
        }
    }
}

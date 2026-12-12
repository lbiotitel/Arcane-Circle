using UnityEngine;

namespace Combat
{
    // 반경 안에서 가장 가까운 살아 있는 상대를 잡아 두고, 그 상대가 죽거나 사라지면 다시 찾는 레이더
    public class TargetRadar
    {
        private readonly float radius;
        private readonly LayerMask mask;   // 찾을 상대 레이어
        private readonly Collider[] buffer = new Collider[32];   // 찾을 때마다 배열을 새로 만들지 않으려고 재사용

        public Entity Current { get; private set; }

        /// <summary>탐색 반경과 레이어를 받아 만든다.</summary>
        /// <param name="radius">탐색 반경 (m)</param>
        /// <param name="mask">찾을 상대 레이어</param>
        public TargetRadar(float radius, LayerMask mask)
        {
            this.radius = radius;
            this.mask = mask;
        }

        /// <summary>잡은 상대가 죽었거나 풀에 돌아갔으면 중심에서 가장 가까운 상대를 다시 찾는다.</summary>
        /// <param name="center">탐색 중심</param>
        public void Tick(Vector3 center)
        {
            if (Current != null && !Current.IsDead && Current.gameObject.activeInHierarchy) return;
            Current = FindNearest(center);
        }

        /// <summary>잡아 둔 상대를 잊는다.</summary>
        public void Clear()
        {
            Current = null;
        }

        /// <summary>반경 안의 살아 있는 상대 중 중심에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="center">탐색 중심</param>
        /// <returns>가장 가까운 상대, 없으면 null</returns>
        private Entity FindNearest(Vector3 center)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, buffer, mask, QueryTriggerInteraction.Ignore);
            Entity nearest = null;
            float nearestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Entity target = buffer[i].GetComponentInParent<Entity>();
                if (target == null || target.IsDead) continue;
                float sqr = (target.transform.position - center).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = target;
            }
            return nearest;
        }
    }
}

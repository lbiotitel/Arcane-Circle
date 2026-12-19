using System.Collections.Generic;
using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 병사가 때릴 대상을 고른다: 결투 상대 → 가까운 상대 병사 → 기물 순서다
    public class UnitTargeting
    {
        private const float ENGAGE_RADIUS = 2.5f;   // 이 안에 상대 병사가 있으면 기물보다 먼저 싸운다 (m)
        private const float GUARD_RADIUS = 4f;      // 지키는 병사가 막으러 나서는 거리 (m)
        private readonly Unit self;
        private readonly IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private ITargetable tower;                         // 때리러 갈 기물, 부서지면 다시 고른다

        private Unit challenger;   // 결투 상대, 있으면 그 병사만 노린다

        /// <summary>대상을 고를 병사와 상대 진영을 받아 만든다.</summary>
        /// <param name="self">대상을 고를 병사</param>
        /// <param name="hostiles">상대 진영 전투원</param>
        public UnitTargeting(Unit self, IReadOnlyList<Entity> hostiles)
        {
            this.self = self;
            this.hostiles = hostiles;
        }

        /// <summary>그 병사하고만 싸우게 한다.</summary>
        /// <param name="rival">결투 상대</param>
        public void Challenge(Unit rival)
        {
            challenger = rival;
        }

        /// <summary>지금 때릴 대상을 고른다 (지키는 병사는 상대 병사만 노린다).</summary>
        /// <returns>때릴 대상, 없으면 null</returns>
        public ITargetable Choose()
        {
            if (self.Part.Traits.Has(ETrait.UnitGuard)) return Guard();
            Unit rival = PickRival(ENGAGE_RADIUS, false);
            if (rival != null) return rival;
            if (tower == null || !tower.IsTargetable || tower is Wagon) tower = PickTower();
            return tower;
        }

        /// <summary>다가온 상대 병사를 막아서고, 떠 있는 병사면 나와 싸우게 만든다.</summary>
        /// <returns>막아설 병사, 없으면 null</returns>
        private Unit Guard()
        {
            Unit rival = PickRival(GUARD_RADIUS, true);
            if (rival != null && rival.IsAirborne) rival.Challenge(self);
            return rival;
        }

        /// <summary>결투 상대나 가까운 상대 병사를 고른다 (공성 병사는 결투만 받는다).</summary>
        /// <param name="radius">찾을 거리 (m)</param>
        /// <param name="anyLayer">지상·공중을 가리지 않을지 (지키는 병사)</param>
        /// <returns>먼저 싸울 병사, 없으면 null</returns>
        private Unit PickRival(float radius, bool anyLayer)
        {
            if (challenger != null && challenger.IsTargetable) return challenger;
            return self.Part.Traits.Has(ETrait.Siege) ? null : FindRival(radius, anyLayer);
        }

        /// <summary>가까이 있는 살아 있는 상대 병사 중 같은 층(지상·공중)에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="radius">찾을 거리 (m)</param>
        /// <param name="anyLayer">지상·공중을 가리지 않을지 (지키는 병사)</param>
        /// <returns>먼저 싸울 병사, 없으면 null</returns>
        private Unit FindRival(float radius, bool anyLayer)
        {
            float nearestSqr = radius * radius;
            Unit nearest = null;
            foreach (Entity enemy in hostiles)
            {
                if (!(enemy is Unit rival) || rival == null || !rival.IsTargetable || (!anyLayer && rival.IsAirborne != self.IsAirborne)) continue;
                Vector3 offset = rival.Position - self.Position;
                offset.y = 0f;   // 높이 차이는 세지 않는다
                float sqr = offset.sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = rival;
            }
            return nearest;
        }

        /// <summary>상대 요새를 찾는다.</summary>
        /// <returns>남은 상대 요새, 없으면 null</returns>
        public Wagon FindFort()
        {
            foreach (Entity enemy in hostiles) if (enemy is Wagon wagon && wagon.IsTargetable) return wagon;
            return null;
        }

        /// <summary>상대 요새의 가장 가까운 열에서 때리러 갈 기물을 고른다.</summary>
        /// <returns>노릴 곳, 없으면 null</returns>
        private ITargetable PickTower()
        {
            Wagon fort = FindFort();
            if (fort == null) return null;
            if (self.Part.Traits.Has(ETrait.Hunter) && fort.GetWeakest() != null) return fort.GetWeakest();
            return self.Part.Traits.Has(ETrait.Ambush) ? fort.GetBackTarget() : fort.GetTarget(self.Position);
        }
    }
}

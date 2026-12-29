using System.Collections.Generic;
using Combat;
using UnityEngine;

namespace CastleSystem
{
    // 한 진영 병사들의 위치를 프레임마다 한 번만 모아 두고, 가장 가까운 상대와 겹친 이웃에게서 밀려날 양을 찾아 준다
    public class RivalField
    {
        // 이번 프레임에 모은 병사 하나
        private struct Rival
        {
            public Unit Unit;
            public float X;
            public float Z;
            public bool IsAirborne;
            public float BodyRadius;   // 몸이 차지하는 반지름 (m)
        }

        private const float MARKED = 1e6f;   // 표식이나 도발이 걸린 병사를 늘 먼저 고르게 빼는 점수

        private const float BODY_RADIUS = 0.2f;     // 크기 배율 1인 병사의 몸 반지름, 그림보다 좁아 살짝 겹친다 (m)
        public const float DEPTH_STRETCH = 1.56f;    // 40도 카메라에서 앞뒤(z) 간격이 좌우와 같아 보이게 늘리는 배율 (1 / sin 40°)
        private const float SCATTER_ANGLE = 137.5f;  // 한 점에 겹친 병사들을 서로 다른 쪽으로 흩는 각도

        private readonly List<Entity> entities;
        public IReadOnlyList<Entity> Entities => entities;   // 모으는 진영의 전투원 전부

        private readonly List<Rival> rivals = new List<Rival>();
        private int frame = -1;    // 마지막으로 모은 프레임
        private int entityCount;   // 모을 때의 전투원 수, 편이 바뀌어 달라지면 다시 모은다

        /// <summary>모을 진영을 받는다.</summary>
        /// <param name="entities">진영의 전투원 목록</param>
        public RivalField(List<Entity> entities)
        {
            this.entities = entities;
        }

        /// <summary>거리 안에서 가장 가까운 살아 있는 병사를 찾는다 (높이 차이는 세지 않는다).</summary>
        /// <param name="from">찾는 병사의 위치</param>
        /// <param name="radius">찾을 거리 (m)</param>
        /// <param name="isAirborne">찾는 병사가 떠 있는지</param>
        /// <param name="isAnyLayer">지상·공중을 가리지 않을지</param>
        /// <param name="layer">때릴 수 있는 층</param>
        /// <returns>가장 가까운 병사, 없으면 null</returns>
        public Unit FindNearest(Vector3 from, float radius, bool isAirborne, bool isAnyLayer, EAttackLayer layer = EAttackLayer.Both)
        {
            Refresh();
            while (true)
            {
                int index = FindIndex(from, radius, isAirborne, isAnyLayer, layer);
                if (index < 0) return null;
                Unit nearest = rivals[index].Unit;
                if (nearest != null && nearest.IsTargetable) return nearest;
                rivals.RemoveAt(index);   // 모은 뒤 이번 프레임에 쓰러졌으면 빼고 다시 찾는다
            }
        }

        /// <summary>표식이나 도발이 걸린 병사를 먼저, 없으면 노리기로 정한 병사를 찾는다.</summary>
        /// <param name="aim">노리는 대상</param>
        /// <param name="from">찾는 자리</param>
        /// <param name="radius">찾을 반경 (m)</param>
        /// <param name="layer">때릴 수 있는 층</param>
        /// <returns>고른 병사, 정한 것이 없거나 맞는 병사가 없으면 null</returns>
        public Unit FindAimed(EAim aim, Vector3 from, float radius, EAttackLayer layer = EAttackLayer.Both)
        {
            Refresh();
            Castle castle = Castle.Find(entities);
            Unit best = null;
            float lowest = float.PositiveInfinity;
            foreach (Rival rival in rivals)
            {
                Unit unit = rival.Unit;
                if (unit == null || !unit.IsTargetable || !layer.CanReach(unit)) continue;
                float sqr = (unit.Position - from).sqrMagnitude;
                if (sqr > radius * radius) continue;
                float score = unit.Status.HasFlag(EStatusFlag.Targeted) ? sqr - MARKED : Score(aim, unit, sqr, castle);
                if (score >= lowest) continue;
                lowest = score;
                best = unit;
            }
            return best;
        }

        /// <summary>노리는 순서를 점수로 낸다, 낮을수록 먼저다.</summary>
        /// <param name="aim">노리는 대상</param>
        /// <param name="unit">상대 병사</param>
        /// <param name="sqr">찾는 자리에서 거리의 제곱 (m²)</param>
        /// <param name="castle">상대 성</param>
        /// <returns>점수, 노리지 않으면 무한대</returns>
        private static float Score(EAim aim, Unit unit, float sqr, Castle castle)
        {
            if (aim.HasFlag(EAim.Shooters)) return unit.IsRanged ? sqr : float.PositiveInfinity;
            if (aim.HasFlag(EAim.Weakest)) return (float)unit.Hp;
            if (aim.HasFlag(EAim.Strongest)) return -(float)unit.Hp;
            return aim.HasFlag(EAim.BackRow) && castle != null ? (unit.Position - castle.Position).sqrMagnitude : float.PositiveInfinity;
        }

        /// <summary>그 병사에게서 가장 가까운 다른 상대 병사를 찾는다.</summary>
        /// <param name="hit">기준 병사</param>
        /// <param name="radius">찾을 반경 (m)</param>
        /// <returns>다른 병사, 없으면 null</returns>
        public Unit FindOther(Unit hit, float radius)
        {
            Refresh();
            Unit nearest = null;
            float nearestSqr = radius * radius;
            foreach (Rival rival in rivals)
            {
                if (rival.Unit == null || rival.Unit == hit || !rival.Unit.IsTargetable) continue;
                float sqr = (rival.Unit.Position - hit.Position).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = rival.Unit;
            }
            return nearest;
        }

        /// <summary>같은 층에서 화면에 겹쳐 보이는 이웃들에게서 밀려날 방향과 거리를 더한다, 때리러 가는 대상과의 거리는 사거리가 정하니 뺀다.</summary>
        /// <param name="unit">밀려날 병사</param>
        /// <returns>밀려날 양 (높이 없음), 겹친 이웃이 없으면 0</returns>
        public Vector3 GetSeparation(Unit unit)
        {
            Refresh();
            Vector3 position = unit.Position;
            bool isAirborne = unit.IsAirborne;
            float bodyRadius = BODY_RADIUS * unit.Size;
            Vector3 separation = Vector3.zero;
            foreach (Rival rival in rivals)
            {
                if (rival.IsAirborne != isAirborne || ReferenceEquals(rival.Unit, unit) || ReferenceEquals(rival.Unit, unit.Target)) continue;
                Vector3 away = new Vector3(position.x - rival.X, 0f, (position.z - rival.Z) / DEPTH_STRETCH);
                float spacing = bodyRadius + rival.BodyRadius;
                float sqr = away.sqrMagnitude;
                if (sqr >= spacing * spacing) continue;
                float distance = Mathf.Sqrt(sqr);
                Vector3 direction = distance > Mathf.Epsilon ? away / distance : Quaternion.Euler(0f, unit.GetHashCode() % 360 * SCATTER_ANGLE, 0f) * Vector3.forward;
                separation += direction * (spacing - distance);
            }
            separation.z *= DEPTH_STRETCH;
            return separation;
        }

        /// <summary>모아 둔 위치만 비교해 가장 가까운 병사의 번호를 찾는다.</summary>
        /// <param name="from">찾는 병사의 위치</param>
        /// <param name="radius">찾을 거리 (m)</param>
        /// <param name="isAirborne">찾는 병사가 떠 있는지</param>
        /// <param name="isAnyLayer">지상·공중을 가리지 않을지</param>
        /// <param name="layer">때릴 수 있는 층</param>
        /// <returns>병사 번호, 없으면 -1</returns>
        private int FindIndex(Vector3 from, float radius, bool isAirborne, bool isAnyLayer, EAttackLayer layer)
        {
            float nearestSqr = radius * radius;
            int nearest = -1;
            for (int i = 0; i < rivals.Count; i++)
            {
                Rival rival = rivals[i];
                if (!isAnyLayer && rival.IsAirborne != isAirborne) continue;
                if (layer != EAttackLayer.Both && (rival.Unit == null || !layer.CanReach(rival.Unit))) continue;
                float x = rival.X - from.x;
                float z = rival.Z - from.z;
                float sqr = x * x + z * z;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = i;
            }
            return nearest;
        }

        /// <summary>이번 프레임에 아직 안 모았거나 전투원 수가 바뀌었으면 살아 있는 병사의 위치를 모은다.</summary>
        private void Refresh()
        {
            if (frame == Time.frameCount && entityCount == entities.Count) return;
            frame = Time.frameCount;
            entityCount = entities.Count;
            rivals.Clear();
            foreach (Entity entity in entities)
            {
                if (!(entity is Unit unit) || unit == null || !unit.IsTargetable) continue;
                Vector3 position = unit.Position;
                rivals.Add(new Rival { Unit = unit, X = position.x, Z = position.z, IsAirborne = unit.IsAirborne, BodyRadius = BODY_RADIUS * unit.Size });
            }
        }
    }
}

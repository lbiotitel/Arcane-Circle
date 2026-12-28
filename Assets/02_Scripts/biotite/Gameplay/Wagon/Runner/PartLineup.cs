using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 마차에 놓인 기물의 몸 모음: 남은 기물 가운데 조건에 맞는 것을 찾는다 (차체는 모른다)
    public class PartLineup
    {
        private const float ROW_TOLERANCE = 0.1f;   // 이 안의 차이는 같은 줄로 본다 (m)

        private readonly List<PartBody> parts = new List<PartBody>();
        public IReadOnlyList<PartBody> All => parts;   // 판자를 뺀 기물의 몸 (부서진 것도 든다)
        public bool HasStanding => parts.Exists(IsStanding);
        public float FrontSide { get; set; } = -1f;    // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

        private PartBody taunter;   // 적의 공격을 끌어오는 기물
        private int tauntLeft;      // 더 끌어올 공격 수
        public PartBody Taunter => tauntLeft > 0 && taunter != null && IsStanding(taunter) ? taunter : null;   // 지금 먼저 노려야 할 기물, 없으면 null

        #region 공격 끌어오기

        /// <summary>조립이 바뀌면 기물을 바꾼다.</summary>
        /// <param name="bodies">놓인 기물들</param>
        public void Set(IReadOnlyList<PartBody> bodies)
        {
            parts.Clear();
            parts.AddRange(bodies);
        }

        /// <summary>적의 다음 공격 몇 번을 그 기물로 끌어온다.</summary>
        /// <param name="body">끌어올 기물, 그만두면 null</param>
        /// <param name="count">공격 수</param>
        public void Taunt(PartBody body, int count)
        {
            taunter = body;
            tauntLeft = count;
        }

        /// <summary>도발한 기물이 맞았으면 끌어올 공격 수를 하나 줄인다.</summary>
        /// <param name="body">맞은 기물</param>
        public void CountTaunt(PartBody body)
        {
            if (body == taunter) tauntLeft--;
        }

        #endregion

        #region 기물 하나 찾기

        /// <summary>그 기물의 몸을 찾는다.</summary>
        /// <param name="part">기물</param>
        /// <returns>몸, 없으면 null</returns>
        public PartBody Find(PlacedPart part)
        {
            return parts.Find(body => body.Part == part);
        }

        /// <summary>상대 포탑이 먼저 노릴 상태이상이 걸린 남은 기물을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public PartBody FindTargeted()
        {
            return parts.Find(body => IsStanding(body) && body.Status.HasFlag(EStatusFlag.Targeted));
        }

        /// <summary>남은 기물 중 상대 쪽으로 가장 나온 줄에서 가장 가까운 것을 찾는다.</summary>
        /// <param name="from">거리를 잴 위치</param>
        /// <returns>맨 앞 기물, 없으면 null</returns>
        public PartBody FindFront(Vector3 from)
        {
            PartBody front = null;
            float bestEdge = float.MinValue;
            float bestDistance = float.MaxValue;
            foreach (PartBody body in parts)
            {
                if (!IsStanding(body)) continue;
                float edge = GetEdge(body);
                float distance = (body.Position - from).sqrMagnitude;
                if (edge < bestEdge - ROW_TOLERANCE || (edge <= bestEdge + ROW_TOLERANCE && distance >= bestDistance)) continue;
                bestEdge = edge;
                bestDistance = distance;
                front = body;
            }
            return front;
        }

        /// <summary>상대에게서 가장 먼 줄의 남은 기물을 찾는다.</summary>
        /// <returns>뒷줄 기물, 없으면 null</returns>
        public PartBody FindBack()
        {
            PartBody back = null;
            foreach (PartBody body in parts) if (IsStanding(body) && (back == null || body.Position.x * FrontSide < back.Position.x * FrontSide)) back = body;
            return back;
        }

        /// <summary>그 기물과 가장 가까운 다른 남은 기물을 찾는다.</summary>
        /// <param name="origin">기준 기물</param>
        /// <returns>기물, 없으면 null</returns>
        public PartBody FindNearest(PartBody origin)
        {
            PartBody nearest = null;
            foreach (PartBody body in parts)
                if (body != origin && IsStanding(body) && (nearest == null || (body.Position - origin.Position).sqrMagnitude < (nearest.Position - origin.Position).sqrMagnitude)) nearest = body;
            return nearest;
        }

        /// <summary>남은 기물 중 체력이 가장 낮은 것을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public PartBody FindWeakest()
        {
            PartBody weakest = null;
            foreach (PartBody body in parts) if (IsStanding(body) && (weakest == null || body.Hp < weakest.Hp)) weakest = body;
            return weakest;
        }

        /// <summary>기준으로 남은 기물 하나를 고른다.</summary>
        /// <param name="pick">고르는 기준</param>
        /// <returns>기물, 없으면 null</returns>
        public PartBody Pick(EPick pick)
        {
            if (pick == EPick.Weakest) return FindWeakest();
            List<PartBody> left = parts.FindAll(IsStanding);
            if (pick == EPick.Random) return left.Count > 0 ? left[Random.Range(0, left.Count)] : null;
            PartBody best = null;
            foreach (PartBody body in left) if (best == null || body.Part.Data.Price > best.Part.Data.Price) best = body;
            return best;
        }

        #endregion

        #region 기물 줄 찾기

        /// <summary>상대 쪽 맨 앞줄에 남은 기물을 모두 찾는다.</summary>
        /// <returns>앞줄 기물</returns>
        public List<PartBody> GetFrontRow()
        {
            float edge = float.MinValue;
            foreach (PartBody body in parts) if (IsStanding(body)) edge = Mathf.Max(edge, GetEdge(body));
            return parts.FindAll(body => IsStanding(body) && GetEdge(body) >= edge - ROW_TOLERANCE);
        }

        /// <summary>그 기물과 좌우로 한 줄에 겹치는 다른 남은 기물을 찾는다.</summary>
        /// <param name="origin">맞은 기물</param>
        /// <returns>같은 줄 기물 (자신 제외)</returns>
        public List<PartBody> GetLine(PartBody origin)
        {
            return parts.FindAll(body => body != origin && IsStanding(body) && Mathf.Abs(body.Position.z - origin.Position.z) < body.HalfDepth + origin.HalfDepth - ROW_TOLERANCE);
        }

        /// <summary>부서지지 않고 남은 기물인지 확인한다.</summary>
        /// <param name="body">기물</param>
        /// <returns>남았는지</returns>
        private static bool IsStanding(PartBody body)
        {
            return body.Hp > 0d;
        }

        /// <summary>기물이 상대 쪽으로 나온 정도를 구한다.</summary>
        /// <param name="body">기물</param>
        /// <returns>상대 쪽 끝의 자리, 클수록 앞 (m)</returns>
        private float GetEdge(PartBody body)
        {
            return body.Position.x * FrontSide + body.HalfWidth;
        }

        #endregion
    }
}

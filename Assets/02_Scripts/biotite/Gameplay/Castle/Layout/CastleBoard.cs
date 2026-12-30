using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 성 바닥판: 기본 차대와 판자가 바닥층, 나머지는 바닥 위에 겹치지 않게 놓인다. 어디에 놓을 수 있는지와 무엇이 놓였는지만 안다 (y는 뒤쪽)
    public class CastleBoard
    {
        public const int LAND_LIMIT = 9;   // 성벽 안에 들어가는 땅의 가로·세로 최대 칸 수

        private readonly HashSet<Vector2Int> chassis = new HashSet<Vector2Int>();   // 땅 칸
        private readonly RectInt startLand;                                         // 처음 땅
        public RectInt Land { get; private set; }                                   // 지금 땅, 한 줄씩 넓어진다
        public Vector2 LandCenter => Land.center - Vector2.one * 0.5f;              // 땅 한가운데 칸 (소수), 늘 성벽 가운데에 온다

        private readonly List<PlacedPart> placed = new List<PlacedPart>();
        private readonly PlacedPart[,] tops;   // 칸마다 놓인 윗층 기물, 없으면 null

        public EffectBank EffectBank { get; }   // 놓인 기물의 효과를 보관하는 은행, 상대 성과 함께 쓴다

        public Vector2Int GridSize { get; }
        public Vector2Int DriverCell { get; }   // 처음 차대의 가운데 칸, 모형 위치의 기준
        public IReadOnlyCollection<Vector2Int> Chassis => chassis;
        public IReadOnlyList<PlacedPart> Placed => placed;

        #region 놓고 빼기

        /// <summary>격자 크기와 기본 차대, 가운데 칸을 받아 만든다.</summary>
        /// <param name="gridSize">격자 가로·세로 칸 수</param>
        /// <param name="chassisRect">기본 차대 칸 범위</param>
        /// <param name="driverCell">가운데 칸 (차대 안)</param>
        /// <param name="effectBank">두 성이 함께 쓰는 효과 은행</param>
        public CastleBoard(Vector2Int gridSize, RectInt chassisRect, Vector2Int driverCell, EffectBank effectBank)
        {
            EffectBank = effectBank;
            GridSize = gridSize;
            tops = new PlacedPart[gridSize.x, gridSize.y];
            DriverCell = driverCell;
            startLand = chassisRect;
            SetLand(chassisRect);
        }

        /// <summary>자리를 확인하지 않고 기물을 올리고 효과 통장을 연다.</summary>
        /// <param name="part">올릴 기물</param>
        internal void Add(PlacedPart part)
        {
            placed.Add(part);
            Cover(part);
            EffectBank.Open(part);
        }

        /// <summary>자리를 확인하지 않고 놓인 기물을 옮긴다.</summary>
        /// <param name="part">옮길 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        internal void Move(PlacedPart part, Vector2Int position, int rotation)
        {
            Uncover(part);
            part.Position = position;
            part.Rotation = rotation;
            Cover(part);
        }

        /// <summary>기물을 내리고 효과 통장을 없앤다.</summary>
        /// <param name="part">내릴 기물</param>
        internal void Remove(PlacedPart part)
        {
            placed.Remove(part);
            Uncover(part);
            EffectBank.Close(part);
        }

        /// <summary>윗층 기물이 차지한 칸을 적는다.</summary>
        /// <param name="part">놓은 기물</param>
        private void Cover(PlacedPart part)
        {
            if (part.Data.IsPlank) return;
            foreach (Vector2Int offset in part.Cells)
            {
                Vector2Int cell = part.Position + offset;
                if (InGrid(cell)) tops[cell.x, cell.y] = part;
            }
        }

        /// <summary>그 기물이 차지했던 칸을 비운다.</summary>
        /// <param name="part">치울 기물</param>
        private void Uncover(PlacedPart part)
        {
            foreach (Vector2Int offset in part.Cells)
            {
                Vector2Int cell = part.Position + offset;
                if (GetTopAt(cell) == part) tops[cell.x, cell.y] = null;
            }
        }

        /// <summary>기물을 모두 내리고 효과 통장도 없앤 뒤 땅을 처음 크기로 되돌린다.</summary>
        internal void Clear()
        {
            foreach (PlacedPart part in placed) EffectBank.Close(part);
            placed.Clear();
            System.Array.Clear(tops, 0, tops.Length);
            SetLand(startLand);
        }

        #endregion

        #region 땅 넓히기

        /// <summary>그쪽으로 한 줄 넓혀도 성벽과 격자 안인지 확인한다.</summary>
        /// <param name="side">넓힐 쪽 (상하좌우 한 칸)</param>
        /// <returns>넓힐 수 있는지</returns>
        public bool CanExpand(Vector2Int side)
        {
            RectInt wider = Widen(side);
            return wider.width <= LAND_LIMIT && wider.height <= LAND_LIMIT && InGrid(wider.min) && InGrid(wider.max - Vector2Int.one);
        }

        /// <summary>확인하지 않고 그쪽으로 땅을 한 줄 넓힌다.</summary>
        /// <param name="side">넓힐 쪽 (상하좌우 한 칸)</param>
        internal void Expand(Vector2Int side)
        {
            SetLand(Widen(side));
        }

        /// <summary>땅을 그 범위로 바꾼다.</summary>
        /// <param name="land">새 땅</param>
        internal void SetLand(RectInt land)
        {
            Land = land;
            chassis.Clear();
            foreach (Vector2Int cell in land.allPositionsWithin) chassis.Add(cell);
        }

        /// <summary>그쪽으로 한 줄 넓힌 범위를 구한다.</summary>
        /// <param name="side">넓힐 쪽 (상하좌우 한 칸)</param>
        /// <returns>넓힌 범위</returns>
        private RectInt Widen(Vector2Int side)
        {
            RectInt wider = Land;
            wider.min = Vector2Int.Min(Land.min, Land.min + side);
            wider.max = Vector2Int.Max(Land.max, Land.max + side);
            return wider;
        }

        #endregion

        #region 칸 보기

        /// <summary>칸이 기본 차대인지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>차대인지</returns>
        public bool IsChassis(Vector2Int cell)
        {
            return chassis.Contains(cell);
        }

        /// <summary>칸이 바닥(기본 차대나 판자)인지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <param name="ignore">없는 셈 칠 판자, 없으면 null</param>
        /// <returns>바닥인지</returns>
        public bool IsDeck(Vector2Int cell, PlacedPart ignore = null)
        {
            if (chassis.Contains(cell)) return true;
            foreach (PlacedPart part in placed)
            {
                if (part != ignore && part.Data.IsPlank && part.Covers(cell)) return true;
            }
            return false;
        }

        /// <summary>칸을 차지한 윗층 기물(판자가 아닌 기물)을 찾는다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart GetTopAt(Vector2Int cell)
        {
            return InGrid(cell) ? tops[cell.x, cell.y] : null;
        }

        /// <summary>칸의 윗층 기물, 없으면 그 칸의 판자를 찾는다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart GetPartAt(Vector2Int cell)
        {
            PlacedPart top = GetTopAt(cell);
            if (top != null) return top;
            foreach (PlacedPart part in placed) if (part.Covers(cell)) return part;
            return null;
        }

        /// <summary>칸이 격자 안인지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>안인지</returns>
        private bool InGrid(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < GridSize.x && cell.y < GridSize.y;
        }

        #endregion

        #region 놓을 수 있는지

        /// <summary>그 자리에 놓으면 모든 칸이 바닥 밖인지 확인한다 (놓인 기물을 꺼내려는 것으로 본다).</summary>
        /// <param name="data">기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">없는 셈 칠 판자, 없으면 null</param>
        /// <returns>모두 바닥 밖인지</returns>
        public bool IsOffDeck(PieceData data, Vector2Int position, int rotation, PlacedPart ignore = null)
        {
            foreach (Vector2Int offset in data.GetCells(rotation)) if (IsDeck(position + offset, ignore)) return false;
            return true;
        }

        /// <summary>기물을 그 자리·회전으로 놓을 수 있는지 확인한다.</summary>
        /// <param name="data">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">옮기는 중인 자기 자리, 없으면 null</param>
        /// <returns>놓을 수 있는지</returns>
        public bool CanPlace(PieceData data, Vector2Int position, int rotation, PlacedPart ignore = null)
        {
            if (ignore != null && !CanLift(ignore)) return false;
            bool isTouchingDeck = false;
            foreach (Vector2Int offset in data.GetCells(rotation))
            {
                Vector2Int cell = position + offset;
                if (!InGrid(cell)) return false;
                if (data.IsPlank)
                {
                    if (IsDeck(cell, ignore)) return false;
                    if (TouchesDeck(cell, ignore)) isTouchingDeck = true;
                    continue;
                }
                if (!IsDeck(cell)) return false;
                PlacedPart occupant = GetTopAt(cell);
                if (occupant != null && occupant != ignore) return false;
            }
            return !data.IsPlank || isTouchingDeck;
        }

        /// <summary>기물을 들어 올릴 수 있는지 확인한다. 판자는 위에 기물이 없고, 빼도 바닥이 차대와 이어져 있어야 한다.</summary>
        /// <param name="part">들 기물</param>
        /// <returns>들 수 있는지</returns>
        public bool CanLift(PlacedPart part)
        {
            if (!part.Data.IsPlank) return true;
            foreach (Vector2Int offset in part.Cells)
            {
                if (GetTopAt(part.Position + offset) != null) return false;
            }
            return StaysConnected(part);
        }

        /// <summary>칸의 상하좌우에 바닥이 있는지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <param name="ignore">없는 셈 칠 판자</param>
        /// <returns>맞닿는지</returns>
        private bool TouchesDeck(Vector2Int cell, PlacedPart ignore)
        {
            return IsDeck(cell + Vector2Int.up, ignore) || IsDeck(cell + Vector2Int.down, ignore) || IsDeck(cell + Vector2Int.left, ignore) || IsDeck(cell + Vector2Int.right, ignore);
        }

        /// <summary>판자를 빼도 남은 판자가 모두 차대와 이어져 있는지 넓이 우선으로 확인한다.</summary>
        /// <param name="removed">뺄 판자</param>
        /// <returns>이어져 있는지</returns>
        private bool StaysConnected(PlacedPart removed)
        {
            HashSet<Vector2Int> deck = new HashSet<Vector2Int>(chassis);
            foreach (PlacedPart part in placed)
            {
                if (part == removed || !part.Data.IsPlank) continue;
                foreach (Vector2Int offset in part.Cells) deck.Add(part.Position + offset);
            }
            HashSet<Vector2Int> reached = new HashSet<Vector2Int>(chassis);
            Queue<Vector2Int> queue = new Queue<Vector2Int>(chassis);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = cell + step;
                    if (deck.Contains(next) && reached.Add(next)) queue.Enqueue(next);
                }
            }
            return reached.Count == deck.Count;
        }

        #endregion

        #region 이웃과 개수 세기

        /// <summary>받는 기물이 준 기물의 보너스 범위 안에 있는지 확인한다.</summary>
        /// <param name="giver">보너스를 주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <param name="area">범위</param>
        /// <returns>범위 안인지</returns>
        public bool IsInArea(PlacedPart giver, PlacedPart receiver, ENeighborArea area)
        {
            return PieceArea.IsInArea(giver, receiver, area);
        }

        /// <summary>판자를 뺀 기물을 센다.</summary>
        /// <returns>기물 수</returns>
        public int CountPieces()
        {
            int count = 0;
            foreach (PlacedPart part in placed) if (!part.Data.IsPlank) count++;
            return count;
        }

        /// <summary>그 기물의 별 칸에 놓인 기물을 센다 (판자 제외).</summary>
        /// <param name="owner">별을 가진 기물</param>
        /// <returns>기물 수</returns>
        public int CountStarred(PlacedPart owner)
        {
            int count = 0;
            foreach (PlacedPart part in placed) if (!part.Data.IsPlank && IsInArea(owner, part, ENeighborArea.Star)) count++;
            return count;
        }

        #endregion
    }
}

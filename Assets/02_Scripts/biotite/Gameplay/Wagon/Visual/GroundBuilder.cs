using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WagonSystem
{
    // 종족 땅의 모형 묶음
    [Serializable]
    public class GroundModels
    {
        [SerializeField] private List<GameObject> tiles = new List<GameObject>();     // 기물이 놓이는 칸, 칸마다 섞어 쓴다
        [SerializeField] private List<GameObject> edges = new List<GameObject>();     // 둘레의 가장자리, 비우면 둘레를 두르지 않는다
        [SerializeField] private List<GameObject> corners = new List<GameObject>();   // 둘레의 모서리
        [SerializeField, Min(0f)] private float sinkDepth = 0.0583f;   // 땅 윗면이 배경 바닥과 맞게 묻는 깊이 (m)

        public IReadOnlyList<GameObject> Tiles => tiles;
        public IReadOnlyList<GameObject> Edges => edges;
        public IReadOnlyList<GameObject> Corners => corners;
        public float SinkDepth => sinkDepth;
    }

    // 종족의 땅을 깐다: 기물이 놓이는 칸마다 땅이나 판자를, 그 둘레 한 칸에 가장자리와 모서리를 놓는다
    public class GroundBuilder
    {
        private const float QUARTER_TURN = 90f;   // 옆 변으로 돌리는 각도 (도)
        private const int PATTERN_X = 7;          // 칸마다 무늬를 섞는 값
        private const int PATTERN_Y = 13;

        // 바깥 변과 모서리, 모형이 바라보는 앞(칸 y가 작은 쪽)부터 오른쪽으로 도는 순서
        private static readonly Vector2Int[] sides = { Vector2Int.down, Vector2Int.right, Vector2Int.up, Vector2Int.left };
        private static readonly Vector2Int[] corners = { new Vector2Int(1, -1), new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };

        private readonly GroundModels models;
        private readonly Transform root;    // 만든 땅의 부모
        private readonly Vector2 origin;    // 부모 가운데에 올 칸
        private readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();   // 기물을 놓을 수 있는 칸

        private readonly List<(PlacedPart part, Transform model)> planks = new List<(PlacedPart part, Transform model)>();
        public IReadOnlyList<(PlacedPart part, Transform model)> Planks => planks;   // 깐 판자와 그 기물
        public Rect Area { get; private set; }     // 칸 전부를 두른 자리 (x는 좌우, y는 앞뒤, 로컬 m)
        public float Reach { get; private set; }   // 가운데에서 칸 끝까지 가장 먼 거리 (m)

        #region 깔기

        /// <summary>땅 모형과 놓을 곳을 받는다.</summary>
        /// <param name="models">종족 땅의 모형</param>
        /// <param name="origin">부모 가운데에 올 칸</param>
        /// <param name="root">만든 땅의 부모</param>
        private GroundBuilder(GroundModels models, Vector2 origin, Transform root)
        {
            this.models = models;
            this.origin = origin;
            this.root = root;
        }

        /// <summary>조립 모델의 바닥과 판자에 맞춰 땅을 깐다.</summary>
        /// <param name="models">종족 땅의 모형</param>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="root">만든 땅의 부모</param>
        /// <returns>깐 땅</returns>
        public static GroundBuilder Build(GroundModels models, WagonLayout layout, Transform root)
        {
            GroundBuilder ground = new GroundBuilder(models, layout.DriverCell, root);
            foreach (Vector2Int cell in layout.Board.Chassis) ground.SpawnTile(cell);
            foreach (PlacedPart part in layout.Placed) if (part.Data.IsPlank) ground.BuildPlank(part);
            ground.BuildBorder();
            ground.Measure();
            return ground;
        }

        /// <summary>정한 크기의 네모난 땅을 부모 가운데에 깐다 (타이틀·종족 선택용).</summary>
        /// <param name="models">종족 땅의 모형</param>
        /// <param name="size">가로·세로 칸 수</param>
        /// <param name="root">만든 땅의 부모</param>
        public static void BuildPatch(GroundModels models, Vector2Int size, Transform root)
        {
            GroundBuilder ground = new GroundBuilder(models, (Vector2)(size - Vector2Int.one) * 0.5f, root);
            for (int i = 0; i < size.x * size.y; i++) ground.SpawnTile(new Vector2Int(i % size.x, i / size.x));
            ground.BuildBorder();
        }

        /// <summary>칸 하나에 땅을 깐다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>깐 땅</returns>
        private Transform SpawnTile(Vector2Int cell)
        {
            cells.Add(cell);
            return Spawn(models.Tiles, cell, PatternOf(cell));
        }

        /// <summary>판자 모형을 윗면이 땅과 맞게 묻고, 모형이 없으면 칸마다 땅을 깐다.</summary>
        /// <param name="part">놓인 판자</param>
        private void BuildPlank(PlacedPart part)
        {
            GameObject model = part.Data.Model;
            foreach (Vector2Int offset in part.Cells)
            {
                Vector2Int cell = part.Position + offset;
                if (model == null) planks.Add((part, SpawnTile(cell)));
                else cells.Add(cell);
            }
            if (model == null) return;
            Vector2 center = part.Position + (Vector2)(part.Size - Vector2Int.one) * 0.5f;
            Bounds bounds = model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            planks.Add((part, Place(model, center, part.Rotation, bounds.max.y)));
        }

        #endregion

        #region 둘레

        /// <summary>기물 칸을 둘러싼 한 칸에 가장자리와 모서리를 놓는다 (모형이 없는 종족은 두르지 않는다).</summary>
        private void BuildBorder()
        {
            if (models.Edges.Count == 0) return;
            HashSet<Vector2Int> border = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in cells)
            {
                foreach (Vector2Int side in sides) border.Add(cell + side);
                foreach (Vector2Int corner in corners) border.Add(cell + corner);
            }
            border.ExceptWith(cells);
            foreach (Vector2Int cell in border) BuildBorder(cell);
        }

        /// <summary>둘레 한 칸에 맞닿은 안쪽 칸 수를 보고 모서리·가장자리·메우는 땅 중 하나를 놓는다.</summary>
        /// <param name="cell">둘레 칸</param>
        private void BuildBorder(Vector2Int cell)
        {
            int touching = 0;
            int turn = 0;
            for (int i = 0; i < sides.Length; i++)
            {
                if (!cells.Contains(cell - sides[i])) continue;
                touching++;
                turn = i;
            }
            if (touching == 1) Spawn(models.Edges, cell, turn);
            else if (touching > 1) Spawn(models.Tiles, cell, PatternOf(cell));   // 안으로 꺾인 자리는 땅으로 메운다
            if (touching > 0) return;
            for (int i = 0; i < corners.Length; i++) if (cells.Contains(cell - corners[i])) turn = i;
            Spawn(models.Corners, cell, turn);
        }

        /// <summary>칸 전부를 두른 자리와 가장 먼 거리를 잰다.</summary>
        private void Measure()
        {
            float half = CastleGrid.CELL_SIZE * 0.5f;
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (Vector2Int cell in cells)
            {
                Vector3 local = CastleGrid.CellToLocal(origin, cell, 0f);
                min = Vector2.Min(min, new Vector2(local.x - half, local.z - half));
                max = Vector2.Max(max, new Vector2(local.x + half, local.z + half));
                Reach = Mathf.Max(Reach, new Vector2(Mathf.Abs(local.x) + half, Mathf.Abs(local.z) + half).magnitude);
            }
            Area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        #endregion

        #region 모형 놓기

        /// <summary>칸마다 늘 같은 무늬 번호를 정한다 (다시 지어도 땅이 바뀌지 않는다).</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>0 이상의 무늬 번호</returns>
        private static int PatternOf(Vector2Int cell)
        {
            return Mathf.Abs(cell.x * PATTERN_X + cell.y * PATTERN_Y);
        }

        /// <summary>목록에서 칸에 맞는 무늬를 골라 놓는다.</summary>
        /// <param name="choices">고를 모형 목록</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="turn">오른쪽으로 돌린 횟수 (90도씩)</param>
        /// <returns>놓은 모형</returns>
        private Transform Spawn(IReadOnlyList<GameObject> choices, Vector2Int cell, int turn)
        {
            return Place(choices[PatternOf(cell) % choices.Count], cell, turn, models.SinkDepth);
        }

        /// <summary>모형 하나를 그 칸에 묻어 놓는다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <param name="cell">격자 칸 (소수 가능)</param>
        /// <param name="turn">오른쪽으로 돌린 횟수 (90도씩)</param>
        /// <param name="sink">땅 윗면에서 아래로 묻는 깊이 (m)</param>
        /// <returns>놓은 모형</returns>
        private Transform Place(GameObject model, Vector2 cell, int turn, float sink)
        {
            Transform placed = Object.Instantiate(model, root).transform;
            placed.localPosition = CastleGrid.CellToLocal(origin, cell, CastleGrid.GROUND_TOP - sink);
            placed.localRotation = Quaternion.Euler(0f, turn * QUARTER_TURN, 0f);
            return placed;
        }

        #endregion
    }
}

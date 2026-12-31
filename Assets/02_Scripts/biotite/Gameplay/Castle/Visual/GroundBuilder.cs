using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CastleSystem
{
    // 종족 땅의 모형 묶음
    [Serializable]
    public class GroundModels
    {
        [SerializeField] private GameObject tile;   // 기물이 놓이는 칸마다 까는 땅
        [SerializeField] private GameObject yard;   // 성벽 안쪽 전체에 까는 땅, 비우면 없음

        public GameObject Tile => tile;
        public GameObject Yard => yard;
    }

    // 종족의 땅을 깐다: 성벽 안쪽에 땅을 한 장 깔고 기물이 놓이는 칸마다 땅이나 판자를 놓는다
    public class GroundBuilder
    {
        private const float QUARTER_TURN = 90f;   // 옆 변으로 돌리는 각도 (도)
        private const float YARD_TOP = CastleGrid.GROUND_TOP * 0.5f;   // 안쪽 땅의 윗면 높이 (m), 칸과 배경 바닥 사이

        private readonly GroundModels models;
        private readonly Transform root;    // 만든 땅의 부모
        private readonly Vector2 origin;    // 부모 가운데에 올 칸

        private readonly List<(PlacedPart part, Transform model)> planks = new List<(PlacedPart part, Transform model)>();
        public IReadOnlyList<(PlacedPart part, Transform model)> Planks => planks;   // 깐 판자와 그 기물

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

        /// <summary>성벽 안쪽 땅을 깔고 조립 모델의 바닥과 판자에 맞춰 칸을 깐다.</summary>
        /// <param name="models">종족 땅의 모형</param>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="root">만든 땅의 부모</param>
        /// <returns>깐 땅</returns>
        public static GroundBuilder Build(GroundModels models, CastleLayout layout, Transform root)
        {
            GroundBuilder ground = new GroundBuilder(models, layout.Board.LandCenter, root);
            if (models.Yard != null) ground.Place(models.Yard, ground.origin, 0, YARD_TOP);
            foreach (Vector2Int cell in layout.Board.Chassis) ground.SpawnTile(cell);
            foreach (PlacedPart part in layout.Placed) if (part.Data.IsPlank) ground.BuildPlank(part);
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
        }

        /// <summary>칸 하나에 땅을 깐다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>깐 땅</returns>
        private Transform SpawnTile(Vector2Int cell)
        {
            return Place(models.Tile, cell, 0);
        }

        /// <summary>판자 모형을 윗면이 땅과 맞게 묻고, 모형이 없으면 칸마다 땅을 깐다.</summary>
        /// <param name="part">놓인 판자</param>
        private void BuildPlank(PlacedPart part)
        {
            GameObject model = part.Data.Model;
            if (model == null)
            {
                foreach (Vector2Int offset in part.Cells) planks.Add((part, SpawnTile(part.Position + offset)));
                return;
            }
            Vector2 center = part.Position + (Vector2)(part.Size - Vector2Int.one) * 0.5f;
            planks.Add((part, Place(model, center, part.Rotation)));
        }

        /// <summary>모형 하나를 윗면이 정한 높이에 맞게 묻어 놓는다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <param name="cell">격자 칸 (소수 가능)</param>
        /// <param name="turn">오른쪽으로 돌린 횟수 (90도씩)</param>
        /// <param name="top">윗면 높이 (m), 비우면 칸 땅의 높이</param>
        /// <returns>놓은 모형</returns>
        private Transform Place(GameObject model, Vector2 cell, int turn, float top = CastleGrid.GROUND_TOP)
        {
            float sink = model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.max.y;
            Transform placed = Object.Instantiate(model, root).transform;
            placed.localPosition = CastleGrid.CellToLocal(origin, cell, top - sink);
            placed.localRotation = Quaternion.Euler(0f, turn * QUARTER_TURN, 0f);
            return placed;
        }
    }
}

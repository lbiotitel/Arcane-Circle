using System.Collections.Generic;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 종족의 성 모습: 땅 뒤쪽에 왕성을, 앞마당에 시작 기물을 세운다 (타이틀 배경과 종족 선택이 함께 쓴다)
    public static class CastleModel
    {
        private static readonly Vector2Int CourtSize = new Vector2Int(5, 4);   // 왕성과 앞마당의 가로·세로 칸 수
        private const float CASTLE_ROW = 0.75f;   // 왕성 가운데가 놓일 줄, 뒷벽이 땅 뒤쪽 끝에 맞는다
        private const int PIECE_ROW = 3;          // 시작 기물을 놓을 맨 앞줄

        private static readonly Quaternion FacingView = Quaternion.Euler(0f, 180f, 0f);   // 정문이 카메라를 보게 돌린 각도

        private const float TOWER_SCALE = 2.2f;   // 왕성이 없는 종족의 타워를 크게 세우는 비율
        private static readonly Vector2Int TowerGroundSize = new Vector2Int(4, 4);   // 타워만 세울 땅의 가로·세로 칸 수

        /// <summary>부모 아래에 종족의 땅과 왕성을 세운다, 왕성이 없는 종족은 타워를 크게 세운다.</summary>
        /// <param name="faction">보일 종족</param>
        /// <param name="parent">세울 부모</param>
        public static void Build(FactionData faction, Transform parent)
        {
            if (faction.RoyalCastle == null) BuildTower(faction, parent);
            else BuildRoyalCastle(faction, parent);
        }

        /// <summary>땅 뒤쪽에 왕성을, 정문 앞을 비운 양옆에 시작 기물을 세운다.</summary>
        /// <param name="faction">보일 종족</param>
        /// <param name="parent">세울 부모</param>
        private static void BuildRoyalCastle(FactionData faction, Transform parent)
        {
            Transform court = new GameObject("Court").transform;
            court.SetParent(parent, false);
            court.localRotation = FacingView;
            GroundBuilder.BuildPatch(faction.Ground, CourtSize, court);

            float middleColumn = (CourtSize.x - 1) * 0.5f;
            Place(faction.RoyalCastle, new Vector2(middleColumn, CASTLE_ROW), court);

            IReadOnlyList<WagonPartData> starters = faction.Starters;
            Place(starters[0].Model, new Vector2(0f, PIECE_ROW), court);
            Place(starters[1].Model, new Vector2(1f, PIECE_ROW), court);
            float lastColumn = CourtSize.x - (starters[2].GetSize(0).x + 1) * 0.5f;   // 오른쪽 끝에 맞춘 가운데
            Place(starters[2].Model, new Vector2(lastColumn, PIECE_ROW), court);
        }

        /// <summary>땅 위에 타워 하나를 크게 세운다.</summary>
        /// <param name="faction">보일 종족</param>
        /// <param name="parent">세울 부모</param>
        private static void BuildTower(FactionData faction, Transform parent)
        {
            GroundBuilder.BuildPatch(faction.Ground, TowerGroundSize, parent);
            Transform tower = Object.Instantiate(faction.Starters[0].Model, parent).transform;
            tower.localPosition = Vector3.up * CastleGrid.GROUND_TOP;
            tower.localScale *= TOWER_SCALE;
        }

        /// <summary>모형을 앞마당의 그 칸에 세운다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <param name="cell">모형 가운데가 올 칸 (소수 가능)</param>
        /// <param name="court">앞마당</param>
        private static void Place(GameObject model, Vector2 cell, Transform court)
        {
            Vector2 center = (Vector2)(CourtSize - Vector2Int.one) * 0.5f;
            Transform placed = Object.Instantiate(model, court).transform;
            placed.localPosition = CastleGrid.CellToLocal(center, cell, CastleGrid.GROUND_TOP);
        }
    }
}

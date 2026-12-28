using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 종족의 작은 성: 그 종족의 땅 위에 타워 하나를 크게 세운다 (타이틀 배경과 종족 선택이 함께 쓴다)
    public static class CastleModel
    {
        private const float TOWER_SCALE = 2.2f;   // 타워만 보이니 크게 세우는 비율
        private static readonly Vector2Int GroundSize = new Vector2Int(4, 4);   // 땅 가로·세로 칸 수

        /// <summary>부모 아래에 종족의 땅과 타워를 세운다.</summary>
        /// <param name="faction">보일 종족</param>
        /// <param name="parent">세울 부모</param>
        public static void Build(FactionData faction, Transform parent)
        {
            GroundBuilder.BuildPatch(faction.Ground, GroundSize, parent);
            Transform tower = Object.Instantiate(faction.Starters[0].Model, parent).transform;
            tower.localPosition = Vector3.up * CastleGrid.GROUND_TOP;
            tower.localScale *= TOWER_SCALE;
        }
    }
}

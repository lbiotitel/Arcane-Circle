using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 마차 격자에 놓인 부품 한 자리: 부품, 왼쪽 위 칸, 회전 단계, 레벨(같은 부품을 겹쳐 올림), 성장 횟수
    public class PlacedPart : IPartAttacker
    {
        public WagonPartData Data { get; }
        public Vector2Int Position { get; internal set; }
        public int Rotation { get; internal set; }                            // 시계 방향 90° 단위 (0~3)
        public IReadOnlyList<Vector2Int> Cells => Data.GetCells(Rotation);   // 회전을 반영한 차지 칸 (Position 기준)
        public Vector2Int Size => Data.GetSize(Rotation);
        public int Level { get; internal set; } = 1;
        public double LevelScale => 1d + 0.5d * (Level - 1);   // 레벨마다 스탯·이웃 보너스 +50%
        public int Growth { get; internal set; } = 1;           // 성장형 보너스가 쌓인 횟수 (놓을 때 1)
        public double MaxHp => Data.Hp * LevelScale;            // 레벨을 반영한 부품 체력
        public bool IsBroken { get; internal set; }             // 대결 중 부서졌는지, 부서지면 공격·소환·이웃 보너스가 멈춘다

        public PartBoosts Boosts { get; } = new PartBoosts();   // 능력으로 쌓인 강화
        public StatusHolder Status { get; } = new StatusHolder();   // 걸린 상태이상
        PlacedPart IPartAttacker.Part => this;                  // 폭발처럼 부품이 직접 준 피해를 자기 몫으로 센다

        /// <summary>놓인 자리를 만든다.</summary>
        /// <param name="data">부품</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        public PlacedPart(WagonPartData data, Vector2Int position, int rotation)
        {
            Data = data;
            Position = position;
            Rotation = rotation;
        }

        /// <summary>이번 대결에만 쓰는 강화와 상태이상을 없앤다.</summary>
        public void ClearDuel()
        {
            Boosts.ClearDuel();
            Status.Clear();
        }

        /// <summary>이 부품이 그 칸을 차지하는지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>차지하는지</returns>
        public bool Covers(Vector2Int cell)
        {
            Vector2Int offset = cell - Position;
            foreach (Vector2Int shapeCell in Cells)
            {
                if (shapeCell == offset) return true;
            }
            return false;
        }
    }
}

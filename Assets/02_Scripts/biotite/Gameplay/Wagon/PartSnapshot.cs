using System;
using UnityEngine;

namespace WagonSystem
{
    // 저장한 배치의 기물 하나: 기물 id, 왼쪽 위 칸, 회전 단계, 레벨
    [Serializable]
    public class PartSnapshot
    {
        [SerializeField] private string pieceId;
        [SerializeField] private Vector2Int position;
        [SerializeField] private int rotation;
        [SerializeField] private int level = 1;

        public string PieceId => pieceId;
        public Vector2Int Position => position;
        public int Rotation => rotation;
        public int Level { get => level; set => level = value; }

        /// <summary>놓인 기물을 옮겨 적는다.</summary>
        /// <param name="part">놓인 기물</param>
        public PartSnapshot(PlacedPart part)
        {
            pieceId = part.Data.Id;
            position = part.Position;
            rotation = part.Rotation;
            level = part.Level;
        }
    }
}

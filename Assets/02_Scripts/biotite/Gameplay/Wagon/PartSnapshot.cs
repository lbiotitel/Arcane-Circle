using System;
using UnityEngine;

namespace WagonSystem
{
    // 저장한 배치의 부품 하나: 카드 id, 왼쪽 위 칸, 회전 단계, 레벨
    [Serializable]
    public class PartSnapshot
    {
        [SerializeField] private string cardId;
        [SerializeField] private Vector2Int position;
        [SerializeField] private int rotation;
        [SerializeField] private int level = 1;

        public string CardId => cardId;
        public Vector2Int Position => position;
        public int Rotation => rotation;
        public int Level { get => level; set => level = value; }

        /// <summary>놓인 부품을 옮겨 적는다.</summary>
        /// <param name="part">놓인 부품</param>
        public PartSnapshot(PlacedPart part)
        {
            cardId = part.Data.Id;
            position = part.Position;
            rotation = part.Rotation;
            level = part.Level;
        }
    }
}

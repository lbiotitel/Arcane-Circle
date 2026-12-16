using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 저장한 배치의 기물 하나: 기물 id, 왼쪽 위 칸, 회전 단계, 레벨, 지금까지 쌓인 성장·보호막·강화
    [Serializable]
    public class PartSnapshot
    {
        [SerializeField] private string pieceId;
        [SerializeField] private Vector2Int position;
        [SerializeField] private int rotation;
        [SerializeField] private int level = 1;

        [SerializeField] private int growth = 1;       // 성장 횟수, 옛 파일에 없으면 놓을 때 1로 맞춘다
        [SerializeField] private double keptShield;    // 다음 대결로 가져갈 보호막
        [SerializeField] private List<EquipmentStat> boosts = new List<EquipmentStat>();   // 판이 끝날 때까지 남는 강화

        public string PieceId => pieceId;
        public Vector2Int Position => position;
        public int Rotation => rotation;
        public int Level { get => level; set => level = value; }

        public int Growth => growth;
        public double KeptShield => keptShield;
        public IReadOnlyList<EquipmentStat> Boosts => boosts;

        /// <summary>놓인 기물을 옮겨 적는다.</summary>
        /// <param name="part">놓인 기물</param>
        public PartSnapshot(PlacedPart part)
        {
            pieceId = part.Data.Id;
            position = part.Position;
            rotation = part.Rotation;
            level = part.Level;
            growth = part.Growth;
            keptShield = part.KeptShield;
            boosts.AddRange(part.Boosts.Run);
        }
    }
}

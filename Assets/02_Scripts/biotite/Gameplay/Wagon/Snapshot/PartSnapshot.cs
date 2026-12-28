using System.Collections.Generic;
using System;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 저장한 배치의 기물 하나: 기물 id, 왼쪽 위 칸, 회전 단계, 뒤집힘, 지금까지 쌓인 성장·보호막·강화
    [Serializable]
    public class PartSnapshot
    {
        [SerializeField] private string pieceId;
        [SerializeField] private Vector2Int position;
        [SerializeField] private int rotation;
        [SerializeField] private bool isMirrored;   // 좌우로 뒤집어 놓았는지, 옛 파일에 없으면 false

        [SerializeField] private int growth = 1;       // 성장 횟수, 옛 파일에 없으면 놓을 때 1로 맞춘다
        [SerializeField] private double keptShield;    // 다음 대결로 가져갈 보호막
        [SerializeField] private List<StatModifier> boosts = new List<StatModifier>();   // 게임이 끝날 때까지 남는 강화

        public string PieceId => pieceId;
        public Vector2Int Position => position;
        public int Rotation => rotation;
        public bool IsMirrored => isMirrored;

        public int Growth => growth;
        public double KeptShield => keptShield;
        public IReadOnlyList<StatModifier> Boosts => boosts;

        /// <summary>놓인 기물을 옮겨 적는다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="boosts">게임이 끝날 때까지 남는 강화</param>
        public PartSnapshot(PlacedPart part, IReadOnlyList<StatModifier> boosts)
        {
            pieceId = part.Data.Id;
            position = part.Position;
            rotation = part.Rotation;
            isMirrored = part.IsMirrored;
            growth = part.Growth;
            keptShield = part.KeptShield;
            this.boosts.AddRange(boosts);
        }
    }
}

using System;
using System.Collections.Generic;
using CastleSystem;
using Stats;
using UnityEngine;

namespace RunSaving
{
    // 저장한 창고 기물 하나: 기물 id, 성장 횟수, 쌓인 강화
    [Serializable]
    public class StoredSave
    {
        [SerializeField] private string pieceId;
        [SerializeField] private int growth;
        [SerializeField] private List<StatModifier> boosts = new List<StatModifier>();

        public string PieceId => pieceId;
        public int Growth => growth;
        public IReadOnlyList<StatModifier> Boosts => boosts;

        /// <summary>창고 기물을 옮겨 적는다.</summary>
        /// <param name="stored">창고 기물</param>
        public StoredSave(StoredPart stored)
        {
            pieceId = stored.Data.Id;
            growth = stored.Growth;
            boosts.AddRange(stored.Boosts);
        }
    }
}

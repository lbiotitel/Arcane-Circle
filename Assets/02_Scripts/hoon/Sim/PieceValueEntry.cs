using System;
using UnityEngine;

namespace Sim
{
    // 가치표의 기물 하나: id와 배운 가치 (가격과 같은 단위)
    [Serializable]
    public class PieceValueEntry
    {
        [SerializeField] private string id;
        [SerializeField] private double value;

        public string Id => id;
        public double Value => value;

        /// <summary>기물 가치 한 줄을 만든다.</summary>
        /// <param name="id">기물 id</param>
        /// <param name="value">배운 가치</param>
        public PieceValueEntry(string id, double value)
        {
            this.id = id;
            this.value = value;
        }
    }
}

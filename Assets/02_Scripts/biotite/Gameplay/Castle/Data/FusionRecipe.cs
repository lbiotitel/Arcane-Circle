using System;
using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 합체 하나: 서로 이어져 맞닿은 채로 대결을 마치면 결과 기물이 되는 재료 2~3개
    [Serializable]
    public class FusionRecipe
    {
        [SerializeField] private List<PieceData> materials = new List<PieceData>();
        [SerializeField] private PieceData result;

        public IReadOnlyList<PieceData> Materials => materials;
        public PieceData Result => result;

        /// <summary>재료와 결과를 정해 만든다.</summary>
        /// <param name="materials">재료 2~3개</param>
        /// <param name="result">결과</param>
        public FusionRecipe(IEnumerable<PieceData> materials, PieceData result)
        {
            this.materials.AddRange(materials);
            this.result = result;
        }

        /// <summary>두 기물이 이 합체의 서로 다른 재료 칸인지 확인한다.</summary>
        /// <param name="a">기물</param>
        /// <param name="b">다른 기물</param>
        /// <returns>맞는지</returns>
        public bool Matches(PieceData a, PieceData b)
        {
            int first = materials.IndexOf(a);
            if (first < 0) return false;
            int second = materials.IndexOf(b);
            if (second < 0) return false;
            return first != second || materials.LastIndexOf(b) != second;
        }
    }
}

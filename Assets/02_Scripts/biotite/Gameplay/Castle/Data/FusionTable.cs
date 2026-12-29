using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 합체 전체 목록
    [CreateAssetMenu(fileName = "FusionTable", menuName = "Castle/Fusion Table")]
    public class FusionTable : ScriptableObject
    {
        [SerializeField] private List<FusionRecipe> recipes = new List<FusionRecipe>();

        public IReadOnlyList<FusionRecipe> Recipes => recipes;
    }
}

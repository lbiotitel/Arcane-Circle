using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 지역 하나의 겉모습: 바닥 재질, 땅에 뿌릴 소품 묶음, 안개색
    [CreateAssetMenu(fileName = "NewMapTheme", menuName = "Run/Map Theme Data")]
    public class MapThemeData : ScriptableObject
    {
        [SerializeField] private Material groundMaterial;

        [SerializeField] private List<ThemePropGroup> propGroups = new List<ThemePropGroup>();

        [SerializeField] private Color fogColor = new Color(0.16f, 0.24f, 0.2f);

        public Material GroundMaterial => groundMaterial;
        public IReadOnlyList<ThemePropGroup> PropGroups => propGroups;
        public Color FogColor => fogColor;
    }
}

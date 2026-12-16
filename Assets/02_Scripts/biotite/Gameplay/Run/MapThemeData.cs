using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 지역 하나의 겉모습: 바닥·길 재질, 길가에 뿌릴 소품 묶음, 안개색
    [CreateAssetMenu(fileName = "NewMapTheme", menuName = "Run/Map Theme Data")]
    public class MapThemeData : ScriptableObject
    {
        [SerializeField] private Material groundMaterial;
        [SerializeField] private Material pathMaterial;
        [SerializeField, Min(0.1f)] private float pathWidth = 2.5f;   // 길 폭 (m)

        [SerializeField] private List<ThemePropGroup> propGroups = new List<ThemePropGroup>();

        [SerializeField] private Color fogColor = new Color(0.16f, 0.24f, 0.2f);

        public Material GroundMaterial => groundMaterial;
        public Material PathMaterial => pathMaterial;
        public float PathWidth => pathWidth;
        public IReadOnlyList<ThemePropGroup> PropGroups => propGroups;
        public Color FogColor => fogColor;
    }
}

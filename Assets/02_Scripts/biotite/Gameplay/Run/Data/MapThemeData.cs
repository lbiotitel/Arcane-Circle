using UnityEngine;

namespace RunSystem
{
    // 지역 하나의 겉모습: 바닥 재질, 벽과 언덕을 담은 전장, 안개색
    [CreateAssetMenu(fileName = "NewMapTheme", menuName = "Run/Map Theme Data")]
    public class MapThemeData : ScriptableObject
    {
        [SerializeField] private Material groundMaterial;

        [SerializeField] private GameObject arenaPrefab;   // 둘레 벽과 벽 뒤 언덕을 담은 전장, 비우면 없음

        [SerializeField] private Color fogColor = new Color(0.16f, 0.24f, 0.2f);

        public Material GroundMaterial => groundMaterial;
        public GameObject ArenaPrefab => arenaPrefab;
        public Color FogColor => fogColor;
    }
}

using UnityEngine;

namespace RunSystem
{
    // 지역 하나의 겉모습: 땅과 물과 하늘을 담은 전장, 안개색
    [CreateAssetMenu(fileName = "NewMapTheme", menuName = "Run/Map Theme Data")]
    public class MapThemeData : ScriptableObject
    {
        [SerializeField] private GameObject arenaPrefab;   // 절벽·다리·물·배경을 담은 전장, 비우면 없음

        [SerializeField] private Color fogColor = new Color(0.16f, 0.24f, 0.2f);

        public GameObject ArenaPrefab => arenaPrefab;
        public Color FogColor => fogColor;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 배경 조각을 지역 테마로 꾸민다: 바닥 재질과 안개색을 바꾸고 전장 프리팹을 세운다 (대결과 타이틀이 함께 쓴다)
    public class RunnerScenery : MonoBehaviour
    {
        private const string FLOOR = "Floor";

        [SerializeField] private List<Transform> chunks = new List<Transform>();   // 바닥을 이루는 배경 조각

        [SerializeField] private Transform arenaRoot;   // 전장 프리팹을 세울 자리
        private GameObject arena;   // 지금 세운 전장

        private MapThemeData theme;

        /// <summary>테마를 바꾸고 바닥과 전장을 다시 꾸민다.</summary>
        /// <param name="next">새 테마, null이면 그대로</param>
        public void SetTheme(MapThemeData next)
        {
            if (next == null) return;
            theme = next;
            RenderSettings.fogColor = theme.FogColor;
            if (theme.GroundMaterial != null)
                foreach (Transform chunk in chunks) chunk.Find(FLOOR).GetComponent<Renderer>().sharedMaterial = theme.GroundMaterial;
            BuildArena();
        }

        /// <summary>이전 전장을 지우고 테마의 전장 프리팹을 세운다.</summary>
        private void BuildArena()
        {
            if (arena != null) Destroy(arena);
            if (theme.ArenaPrefab != null) arena = Instantiate(theme.ArenaPrefab, arenaRoot);
        }
    }
}

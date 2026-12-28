using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 배경 조각을 지역 테마로 꾸민다: 바닥 재질과 안개색을 바꾸고 복셀 소품을 뿌리며, 전장을 둘러싸는 자연벽의 모형을 갈아 끼운다
    public class RunnerScenery : MonoBehaviour
    {
        private const string FLOOR = "Floor";

        [SerializeField] private List<Transform> chunks = new List<Transform>();   // 같은 길이의 배경 조각 (피벗이 조각 시작)
        [SerializeField, Min(1f)] private float chunkLength = 40f;   // 조각 하나의 길이 (m)

        [SerializeField] private Material propMaterial;   // 배경 복셀 재질
        [SerializeField, Min(0f)] private float duelClearing = 18f;   // 땅 가운데에서 오른쪽으로 이 거리까지는 큰 소품을 비운다 (m), 상점과 두 성이 싸우는 자리
        [SerializeField, Min(0f)] private float tallHeight = 1.5f;    // 이보다 키 큰 소품만 비운다 (m), 풀·돌은 남긴다

        [SerializeField] private List<MeshFilter> walls = new List<MeshFilter>();   // 전장을 둘러싸는 자연벽 덩어리, 비우면 벽이 없다

        private MapThemeData theme;
        private readonly System.Random random = new System.Random();
        private readonly Dictionary<Transform, List<MeshFilter>> props = new Dictionary<Transform, List<MeshFilter>>();   // 조각마다 만들어 둔 소품

        /// <summary>테마를 바꾸고 모든 조각을 다시 꾸민다.</summary>
        /// <param name="next">새 테마, null이면 그대로</param>
        public void SetTheme(MapThemeData next)
        {
            if (next == null) return;
            theme = next;
            RenderSettings.fogColor = theme.FogColor;
            foreach (MeshFilter wall in walls) wall.sharedMesh = PickWall();
            foreach (Transform chunk in chunks) Dress(chunk);
        }

        /// <summary>테마의 자연벽 덩어리 가운데 하나를 무작위로 고른다.</summary>
        /// <returns>고른 모형, 없으면 null</returns>
        private Mesh PickWall()
        {
            return theme.WallModels.Count > 0 ? theme.WallModels[random.Next(theme.WallModels.Count)] : null;
        }

        /// <summary>조각 하나의 바닥 재질을 바꾸고 소품을 새로 뿌린다.</summary>
        /// <param name="chunk">꾸밀 조각</param>
        private void Dress(Transform chunk)
        {
            if (theme.GroundMaterial != null) chunk.Find(FLOOR).GetComponent<Renderer>().sharedMaterial = theme.GroundMaterial;
            if (!props.TryGetValue(chunk, out List<MeshFilter> list)) props[chunk] = list = new List<MeshFilter>();
            int used = 0;
            foreach (ThemePropGroup group in theme.PropGroups)
            {
                for (int i = 0; i < group.CountPerChunk; i++)
                {
                    var (model, position, size, rotation) = group.Roll(random, chunkLength);
                    if (model == null || (model.bounds.size.y * size > tallHeight && position.x > 0f && position.x < duelClearing)) continue;
                    if (list.Count <= used) list.Add(CreateProp(chunk));
                    MeshFilter prop = list[used++];
                    prop.gameObject.SetActive(true);
                    prop.sharedMesh = model;
                    prop.transform.SetLocalPositionAndRotation(position, rotation);
                    prop.transform.localScale = Vector3.one * size;
                }
            }
            for (int i = used; i < list.Count; i++) list[i].gameObject.SetActive(false);
        }

        /// <summary>조각 아래에 빈 소품 하나를 만든다.</summary>
        /// <param name="chunk">조각</param>
        /// <returns>복셀 메시를 넣을 메시 필터</returns>
        private MeshFilter CreateProp(Transform chunk)
        {
            GameObject target = new GameObject("Prop");
            target.transform.SetParent(chunk, false);
            MeshFilter prop = target.AddComponent<MeshFilter>();
            MeshRenderer propRenderer = target.AddComponent<MeshRenderer>();
            propRenderer.sharedMaterial = propMaterial;
            return prop;
        }
    }
}

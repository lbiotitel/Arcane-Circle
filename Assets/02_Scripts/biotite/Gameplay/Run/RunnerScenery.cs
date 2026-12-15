using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 배경 조각을 지역 테마로 꾸민다: 바닥·길 재질을 바꾸고 소품 스프라이트를 뿌리며, 테마가 바뀌면 앞으로 오는 조각부터 바꾸고 안개색을 천천히 옮긴다
    public class RunnerScenery : MonoBehaviour
    {
        private const string FLOOR = "Floor";
        private const string PATH = "Path";

        [SerializeField] private RunnerTreadmill treadmill;
        [SerializeField] private Material propMaterial;   // 소품 스프라이트 재질
        [SerializeField, Min(0f)] private float duelClearing = 18f;   // 길 왼쪽 이 거리까지는 큰 소품을 비운다 (m), 나란히 달릴 적 마차 자리
        [SerializeField, Min(0f)] private float tallHeight = 1.5f;    // 이보다 키 큰 소품만 비운다 (m), 풀·돌은 남긴다

        [SerializeField, Min(0.1f)] private float fogBlendTime = 4f;   // 안개색이 새 테마로 바뀌는 시간 (초)
        private Color fogFrom;
        private float fogTime = -1f;   // 안개색을 옮긴 시간 (초), 음수면 옮기지 않음

        private MapThemeData theme;
        private readonly System.Random random = new System.Random();
        private readonly Dictionary<Transform, List<SpriteRenderer>> props = new Dictionary<Transform, List<SpriteRenderer>>();   // 조각마다 만들어 둔 소품

        /// <summary>조각이 맨 앞으로 옮겨질 때 다시 꾸미게 구독한다.</summary>
        private void Awake()
        {
            treadmill.OnRecycled += Dress;
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnRecycled -= Dress;
        }

        /// <summary>안개색을 새 테마 쪽으로 옮긴다.</summary>
        private void Update()
        {
            if (fogTime < 0f || theme == null) return;
            fogTime += Time.deltaTime;
            float t = Mathf.Clamp01(fogTime / fogBlendTime);
            RenderSettings.fogColor = Color.Lerp(fogFrom, theme.FogColor, t);
            if (t >= 1f) fogTime = -1f;
        }

        /// <summary>테마를 바꾼다. 바로 바꾸면 모든 조각을 지금 꾸미고, 아니면 앞으로 오는 조각부터 바뀐다.</summary>
        /// <param name="next">새 테마, null이면 그대로</param>
        /// <param name="instant">모든 조각과 안개를 바로 바꿀지</param>
        public void SetTheme(MapThemeData next, bool instant)
        {
            if (next == null || (next == theme && !instant)) return;
            theme = next;
            if (!instant)
            {
                fogFrom = RenderSettings.fogColor;
                fogTime = 0f;
                return;
            }
            RenderSettings.fogColor = theme.FogColor;
            fogTime = -1f;
            foreach (Transform chunk in treadmill.Chunks) Dress(chunk);
        }

        /// <summary>조각 하나의 바닥·길 재질을 바꾸고 소품을 새로 뿌린다.</summary>
        /// <param name="chunk">꾸밀 조각</param>
        private void Dress(Transform chunk)
        {
            if (theme == null) return;
            DressPlane(chunk.Find(FLOOR), theme.GroundMaterial, -1f);
            DressPlane(chunk.Find(PATH), theme.PathMaterial, theme.PathWidth);
            if (!props.TryGetValue(chunk, out List<SpriteRenderer> list)) props[chunk] = list = new List<SpriteRenderer>();
            int used = 0;
            foreach (ThemePropGroup group in theme.PropGroups)
            {
                for (int i = 0; i < group.CountPerChunk; i++)
                {
                    var (sprite, position, size, brightness, flip) = group.Roll(random, treadmill.ChunkLength);
                    if (sprite == null || (sprite.bounds.size.y * size > tallHeight && position.x < 0f && position.x > -duelClearing)) continue;
                    if (list.Count <= used) list.Add(CreateProp(chunk));
                    SpriteRenderer prop = list[used++];
                    prop.gameObject.SetActive(true);
                    prop.sprite = sprite;
                    prop.flipX = flip;
                    prop.color = new Color(brightness, brightness, brightness);
                    prop.transform.localPosition = position;
                    prop.transform.localScale = Vector3.one * size;
                }
            }
            for (int i = used; i < list.Count; i++) list[i].gameObject.SetActive(false);
        }

        /// <summary>바닥·길 판의 재질과 폭을 바꾼다.</summary>
        /// <param name="plane">판, 없으면 넘어감</param>
        /// <param name="material">재질, null이면 그대로</param>
        /// <param name="width">폭 (m), 음수면 그대로</param>
        private static void DressPlane(Transform plane, Material material, float width)
        {
            if (plane == null) return;
            if (material != null) plane.GetComponent<Renderer>().sharedMaterial = material;
            if (width < 0f) return;
            Vector3 scale = plane.localScale;
            scale.x = width;
            plane.localScale = scale;
        }

        /// <summary>조각 아래에 소품 스프라이트 하나를 만든다.</summary>
        /// <param name="chunk">조각</param>
        /// <returns>만든 스프라이트 렌더러</returns>
        private SpriteRenderer CreateProp(Transform chunk)
        {
            SpriteRenderer prop = new GameObject("Prop").AddComponent<SpriteRenderer>();
            prop.transform.SetParent(chunk, false);
            if (propMaterial != null) prop.sharedMaterial = propMaterial;
            return prop;
        }
    }
}

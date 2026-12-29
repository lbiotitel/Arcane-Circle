using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 부대가 줄어든 만큼 성의 기물을 어둡게 그을린다
    public class CastleScorch
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float DARKEST = 0.45f;   // 부대가 전멸한 성의 기물 밝기

        private readonly List<(Renderer renderer, Color color)> renderers = new List<(Renderer renderer, Color color)>();   // 기물의 렌더러와 원래 색
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private float shown = 1f;   // 지금 칠한 밝기

        /// <summary>새로 만든 기물의 렌더러와 원래 색을 모은다.</summary>
        /// <param name="pieces">판자를 뺀 기물</param>
        public void Track(IReadOnlyList<PartBody> pieces)
        {
            renderers.Clear();
            shown = 1f;
            foreach (PartBody piece in pieces)
            {
                foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.sharedMaterial == null || !renderer.sharedMaterial.HasProperty(BaseColorId)) continue;
                    renderer.GetPropertyBlock(block);
                    renderers.Add((renderer, block.HasColor(BaseColorId) ? block.GetColor(BaseColorId) : renderer.sharedMaterial.GetColor(BaseColorId)));
                }
            }
        }

        /// <summary>남은 체력에 맞춰 밝기를 바꾼다.</summary>
        /// <param name="hpRatio">남은 부대 체력 비율</param>
        public void Set(float hpRatio)
        {
            float brightness = Mathf.Lerp(DARKEST, 1f, hpRatio);
            if (Mathf.Approximately(brightness, shown)) return;
            shown = brightness;
            foreach ((Renderer renderer, Color color) in renderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a));
                renderer.SetPropertyBlock(block);
            }
        }
    }
}

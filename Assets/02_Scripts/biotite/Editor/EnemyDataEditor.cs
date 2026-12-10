using System.Collections.Generic;
using Enemies;
using UnityEditor;
using UnityEngine;

namespace EnemyEditor
{
    // Inspector 미리보기 칸과 프로젝트 창 썸네일에 컨트롤러의 Idle 애니메이션을 보여준다
    [CustomEditor(typeof(EnemyData))]
    public class EnemyDataEditor : Editor
    {
        private const string IDLE_CLIP = "Idle";
        private const float PREVIEW_FPS = 8f;

        private RuntimeAnimatorController Controller => ((EnemyData)target).Animator;

        /// <summary>컨트롤러가 있을 때만 미리보기 칸을 연다.</summary>
        /// <returns>미리보기를 그릴지</returns>
        public override bool HasPreviewGUI()
        {
            return Controller != null;
        }

        /// <summary>Idle 프레임을 돌려 보이도록 계속 다시 그린다.</summary>
        /// <returns>항상 다시 그릴지</returns>
        public override bool RequiresConstantRepaint()
        {
            return Controller != null;
        }

        /// <summary>Idle 애니메이션을 재생해 그린다.</summary>
        /// <param name="r">그릴 영역</param>
        /// <param name="background">배경 스타일</param>
        public override void OnInteractivePreviewGUI(Rect r, GUIStyle background)
        {
            DrawAnimated(r, Controller);
        }

        /// <summary>프로젝트 창 썸네일을 Idle 첫 프레임으로 만든다.</summary>
        /// <param name="assetPath">에셋 경로</param>
        /// <param name="subAssets">하위 에셋</param>
        /// <param name="width">썸네일 너비</param>
        /// <param name="height">썸네일 높이</param>
        /// <returns>썸네일, 컨트롤러가 없거나 아직 준비 안 됐으면 null</returns>
        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            List<Sprite> frames = GetIdleFrames(Controller);
            if (frames.Count == 0) return null;
            Texture2D preview = AssetPreview.GetAssetPreview(frames[0]);
            if (preview == null) return null;
            Texture2D thumbnail = new Texture2D(width, height);
            EditorUtility.CopySerialized(preview, thumbnail);
            return thumbnail;
        }

        /// <summary>컨트롤러의 Idle 프레임을 시간에 맞춰 영역 가운데에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="controller">그릴 컨트롤러</param>
        public static void DrawAnimated(Rect rect, RuntimeAnimatorController controller)
        {
            List<Sprite> frames = GetIdleFrames(controller);
            if (frames.Count == 0) return;
            int index = (int)(EditorApplication.timeSinceStartup * PREVIEW_FPS) % frames.Count;
            DrawSprite(rect, frames[index]);
        }

        /// <summary>스프라이트를 비율을 지켜 영역 가운데에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="sprite">그릴 스프라이트</param>
        public static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null) return;
            Rect source = sprite.textureRect;
            Texture2D texture = sprite.texture;
            float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
            Vector2 size = source.size * scale;
            Rect fit = new Rect(rect.center - size * 0.5f, size);
            Rect uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(fit, texture, uv);
        }

        /// <summary>컨트롤러에서 이름에 Idle이 든 클립(없으면 첫 클립)의 스프라이트 프레임을 꺼낸다.</summary>
        /// <param name="controller">찾을 컨트롤러</param>
        /// <returns>프레임 목록, 없으면 빈 목록</returns>
        public static List<Sprite> GetIdleFrames(RuntimeAnimatorController controller)
        {
            List<Sprite> frames = new List<Sprite>();
            if (controller == null || controller.animationClips.Length == 0) return frames;
            AnimationClip clip = controller.animationClips[0];
            foreach (AnimationClip candidate in controller.animationClips)
            {
                if (candidate == null || !candidate.name.Contains(IDLE_CLIP)) continue;
                clip = candidate;
                break;
            }
            if (clip == null) return frames;
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                if (binding.type != typeof(SpriteRenderer)) continue;
                foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                {
                    if (key.value is Sprite sprite) frames.Add(sprite);
                }
                break;
            }
            return frames;
        }
    }
}

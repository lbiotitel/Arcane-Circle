using RunSystem;
using UnityEditor;
using UnityEngine;

namespace RunEditor
{
    // 맵 테마의 배경 조각 하나를 위에서 본 그림: 소품 묶음별 색 점
    public static class MapThemePreview
    {
        private const float CHUNK_LENGTH = 40f;   // 미리볼 조각 길이 (m), 씬 배경 조각과 같게
        private const float HALF_WIDTH = 32f;     // 땅 가운데에서 그림 끝까지 (m)
        private const float DOT_SIZE = 4f;

        private static readonly Color[] groupColors =
        {
            new Color(0.35f, 0.8f, 0.35f), new Color(0.85f, 0.65f, 0.35f), new Color(0.5f, 0.75f, 1f),
            new Color(1f, 0.5f, 0.75f), new Color(0.95f, 0.95f, 0.45f), new Color(0.7f, 0.55f, 1f),
        };

        /// <summary>소품 묶음 번호에 맞는 점 색을 준다.</summary>
        /// <param name="index">묶음 번호</param>
        /// <returns>점 색</returns>
        public static Color GroupColor(int index)
        {
            return groupColors[index % groupColors.Length];
        }

        /// <summary>조각을 가로로 눕혀(왼쪽이 뒤, 오른쪽이 앞) 소품 점을 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="theme">테마</param>
        /// <param name="seed">소품 배치 난수 씨앗</param>
        public static void Draw(Rect rect, MapThemeData theme, int seed)
        {
            EditorGUI.DrawRect(rect, theme.FogColor * 0.6f + Color.black * 0.4f);
            System.Random random = new System.Random(seed);
            for (int g = 0; g < theme.PropGroups.Count; g++)
            {
                ThemePropGroup group = theme.PropGroups[g];
                Color color = GroupColor(g);
                for (int i = 0; i < group.CountPerChunk; i++)
                {
                    var (_, position, size, brightness, _) = group.Roll(random, CHUNK_LENGTH);
                    float x = rect.x + position.z / CHUNK_LENGTH * rect.width;
                    float y = rect.center.y - position.x / (HALF_WIDTH * 2f) * rect.height;
                    float dot = DOT_SIZE * Mathf.Clamp(size, 0.5f, 2f);
                    Color shade = color * Mathf.Clamp(brightness, 0.4f, 1f);
                    shade.a = 1f;
                    EditorGUI.DrawRect(new Rect(x - dot * 0.5f, y - dot * 0.5f, dot, dot), shade);
                }
            }
            GUI.Label(new Rect(rect.x + 4f, rect.y + 2f, rect.width, 16f), "← 뒤      위에서 본 배경 조각 40 m      앞 →", EditorStyles.whiteMiniLabel);
        }
    }
}

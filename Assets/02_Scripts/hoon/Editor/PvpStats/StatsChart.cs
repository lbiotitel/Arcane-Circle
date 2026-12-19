using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PvpStats
{
    // 통계 창의 산점도와 꺾은선 그리기 (IMGUI)
    public static class StatsChart
    {
        private const float POINT_SIZE = 8f;
        private const float HIT_RADIUS = 7f;
        private static readonly Color background = new Color(0.16f, 0.16f, 0.16f);
        private static readonly Color grid = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color guide = new Color(1f, 0.85f, 0.3f, 0.7f);

        /// <summary>0~1 점들을 찍고 가운데 기준선 두 개로 네 칸을 나눈다.</summary>
        /// <param name="rect">그릴 곳</param>
        /// <param name="points">x·y가 0~1인 점</param>
        /// <param name="colors">점 색</param>
        /// <param name="guideX">세로 기준선 (0~1)</param>
        /// <param name="guideY">가로 기준선 (0~1)</param>
        /// <param name="maxX">가로 축 최대값 (점 x를 이 값으로 나눠 늘린다)</param>
        /// <returns>마우스가 올라간 점 번호, 없으면 -1</returns>
        public static int Scatter(Rect rect, IReadOnlyList<Vector2> points, IReadOnlyList<Color> colors, float guideX, float guideY, float maxX)
        {
            EditorGUI.DrawRect(rect, background);
            DrawGrid(rect);
            Handles.color = guide;
            Vector2 guidePoint = ToScreen(rect, new Vector2(guideX / maxX, guideY));
            Handles.DrawLine(new Vector3(guidePoint.x, rect.yMin), new Vector3(guidePoint.x, rect.yMax));
            Handles.DrawLine(new Vector3(rect.xMin, guidePoint.y), new Vector3(rect.xMax, guidePoint.y));

            int hovered = -1;
            Vector2 mouse = Event.current.mousePosition;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 screen = ToScreen(rect, new Vector2(points[i].x / maxX, points[i].y));
                EditorGUI.DrawRect(new Rect(screen.x - POINT_SIZE * 0.5f, screen.y - POINT_SIZE * 0.5f, POINT_SIZE, POINT_SIZE), colors[i]);
                if (rect.Contains(mouse) && Vector2.Distance(mouse, screen) <= HIT_RADIUS)
                {
                    hovered = i;
                }
            }
            return hovered;
        }

        /// <summary>판 번호(가로)별 값(세로 0~1) 꺾은선들을 그린다.</summary>
        /// <param name="rect">그릴 곳</param>
        /// <param name="series">선마다 색과 (판 번호, 값) 점</param>
        /// <param name="maxRound">가로 축 최대 판 번호</param>
        public static void Lines(Rect rect, IReadOnlyList<(Color color, List<Vector2> points)> series, int maxRound)
        {
            EditorGUI.DrawRect(rect, background);
            DrawGrid(rect);
            Handles.color = guide;
            float half = ToScreen(rect, new Vector2(0f, 0.5f)).y;
            Handles.DrawLine(new Vector3(rect.xMin, half), new Vector3(rect.xMax, half));
            foreach ((Color color, List<Vector2> points) line in series)
            {
                Vector3[] screen = new Vector3[line.points.Count];
                for (int i = 0; i < screen.Length; i++)
                {
                    screen[i] = ToScreen(rect, new Vector2((line.points[i].x - 1f) / Mathf.Max(1, maxRound - 1), line.points[i].y));
                    EditorGUI.DrawRect(new Rect(screen[i].x - 2f, screen[i].y - 2f, 4f, 4f), line.color);
                }
                Handles.color = line.color;
                if (screen.Length > 1)
                {
                    Handles.DrawAAPolyLine(2.5f, screen);
                }
            }
        }

        /// <summary>10% 간격 격자를 그린다.</summary>
        /// <param name="rect">그릴 곳</param>
        private static void DrawGrid(Rect rect)
        {
            for (int i = 1; i < 10; i++)
            {
                float x = Mathf.Lerp(rect.xMin, rect.xMax, i / 10f);
                float y = Mathf.Lerp(rect.yMin, rect.yMax, i / 10f);
                EditorGUI.DrawRect(new Rect(x, rect.yMin, 1f, rect.height), grid);
                EditorGUI.DrawRect(new Rect(rect.xMin, y, rect.width, 1f), grid);
            }
        }

        /// <summary>0~1 값을 화면 좌표로 바꾼다 (y는 위가 1).</summary>
        /// <param name="rect">그릴 곳</param>
        /// <param name="value">0~1 값</param>
        /// <returns>화면 좌표</returns>
        private static Vector2 ToScreen(Rect rect, Vector2 value)
        {
            return new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, Mathf.Clamp01(value.x)), Mathf.Lerp(rect.yMax, rect.yMin, Mathf.Clamp01(value.y)));
        }
    }
}

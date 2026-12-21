using System.Collections.Generic;
using UISystem;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace PvpStats
{
    // 런 마지막 배치를 마차 격자 위에 그린다: 차체 칸, 판자, 기물 칸을 등급 색으로 칠하고 아이콘을 얹는다
    public static class LayoutView
    {
        private static readonly Color EMPTY_COLOR = new Color(0.16f, 0.16f, 0.16f);
        private static readonly Color CHASSIS_COLOR = new Color(0.32f, 0.3f, 0.27f);
        private static readonly Color PLANK_COLOR = new Color(0.5f, 0.38f, 0.24f);
        private static readonly Color UNKNOWN_COLOR = new Color(0.6f, 0.2f, 0.6f);   // 에셋을 못 찾은 기물
        private const float PART_ALPHA = 0.6f;
        private const float ICON_SCALE = 0.85f;

        /// <summary>배치를 그리고 마우스 아래 기물 id를 준다 (판자 먼저, 그 위에 다른 기물).</summary>
        /// <param name="area">그릴 곳</param>
        /// <param name="gridSize">마차 격자 크기</param>
        /// <param name="chassis">차체 칸</param>
        /// <param name="parts">놓인 기물</param>
        /// <param name="pieces">기물 id → 에셋</param>
        /// <returns>마우스 아래 기물 id, 없으면 null</returns>
        public static string Draw(Rect area, Vector2Int gridSize, IReadOnlyList<Vector2Int> chassis, IReadOnlyList<PartSnapshot> parts, IReadOnlyDictionary<string, WagonPartData> pieces)
        {
            if (gridSize.x <= 0 || gridSize.y <= 0)
            {
                return null;
            }
            float cell = Mathf.Floor(Mathf.Min(area.width / gridSize.x, area.height / gridSize.y));
            Vector2 origin = new Vector2(area.x + (area.width - cell * gridSize.x) / 2f, area.y + (area.height - cell * gridSize.y) / 2f);
            for (int x = 0; x < gridSize.x; x++)
            {
                for (int y = 0; y < gridSize.y; y++)
                {
                    EditorGUI.DrawRect(Inset(CellRect(origin, cell, new Vector2Int(x, y))), EMPTY_COLOR);
                }
            }
            foreach (Vector2Int position in chassis)
            {
                EditorGUI.DrawRect(Inset(CellRect(origin, cell, position)), CHASSIS_COLOR);
            }
            string hovered = null;
            Vector2 mouse = Event.current.mousePosition;
            foreach (bool planks in new[] { true, false })
            {
                foreach (PartSnapshot part in parts)
                {
                    pieces.TryGetValue(part.PieceId, out WagonPartData data);
                    bool plank = data != null && data.Kind == EWagonPartKind.Plank;
                    if (plank != planks)
                    {
                        continue;
                    }
                    if (DrawPart(origin, cell, part, data, plank, mouse))
                    {
                        hovered = part.PieceId;
                    }
                }
            }
            return hovered;
        }

        /// <summary>스프라이트 한 장을 칸에 그린다.</summary>
        /// <param name="rect">그릴 곳</param>
        /// <param name="sprite">스프라이트</param>
        public static void DrawSprite(Rect rect, Sprite sprite)
        {
            Rect uv = sprite.textureRect;
            Texture texture = sprite.texture;
            GUI.DrawTextureWithTexCoords(rect, texture, new Rect(uv.x / texture.width, uv.y / texture.height, uv.width / texture.width, uv.height / texture.height));
        }

        /// <summary>기물 하나의 칸을 칠하고 아이콘을 얹는다.</summary>
        /// <param name="origin">격자 왼쪽 위</param>
        /// <param name="cell">칸 크기 (픽셀)</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="data">기물 에셋, 못 찾았으면 null</param>
        /// <param name="plank">판자인지</param>
        /// <param name="mouse">마우스 위치</param>
        /// <returns>마우스가 이 기물 위에 있는지</returns>
        private static bool DrawPart(Vector2 origin, float cell, PartSnapshot part, WagonPartData data, bool plank, Vector2 mouse)
        {
            IReadOnlyList<Vector2Int> cells = data != null ? data.GetCells(part.Rotation) : new[] { Vector2Int.zero };
            Color color = plank ? PLANK_COLOR : data != null ? GradeStyle.GetColor(data.Grade) : UNKNOWN_COLOR;
            color.a = plank ? 1f : PART_ALPHA;
            Rect bounds = CellRect(origin, cell, part.Position + cells[0]);
            bool hovered = false;
            foreach (Vector2Int offset in cells)
            {
                Rect rect = CellRect(origin, cell, part.Position + offset);
                EditorGUI.DrawRect(Inset(rect), color);
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, rect.xMin), Mathf.Min(bounds.yMin, rect.yMin), Mathf.Max(bounds.xMax, rect.xMax), Mathf.Max(bounds.yMax, rect.yMax));
                hovered |= rect.Contains(mouse);
            }
            if (!plank && data != null && data.Icon != null)
            {
                float size = Mathf.Min(cell, bounds.width, bounds.height) * ICON_SCALE;
                DrawSprite(new Rect(bounds.center.x - size / 2f, bounds.center.y - size / 2f, size, size), data.Icon);
            }
            return hovered;
        }

        /// <summary>격자 칸의 화면 영역을 준다 (왼쪽 위가 0, 아래로 갈수록 y가 크다).</summary>
        /// <param name="origin">격자 왼쪽 위</param>
        /// <param name="cell">칸 크기</param>
        /// <param name="position">칸 좌표</param>
        /// <returns>화면 영역</returns>
        private static Rect CellRect(Vector2 origin, float cell, Vector2Int position)
        {
            return new Rect(origin.x + position.x * cell, origin.y + position.y * cell, cell, cell);
        }

        /// <summary>칸 사이에 틈이 보이게 한 픽셀 줄인다.</summary>
        /// <param name="rect">칸</param>
        /// <returns>줄인 칸</returns>
        private static Rect Inset(Rect rect)
        {
            return new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace EditorTools.Voxel
{
    // 복셀 모형 텍스트(크기·기물·머리·도형 목록)를 읽고 레벨마다 복셀 격자로 칠한다
    public class VoxelModelFile
    {
        public const int EMPTY = -1;
        private const string AIR = "air";

        private class Shape
        {
            public int minLevel;
            public int maxLevel;
            public bool head;     // 포탑 머리에 속하는 도형
            public string kind;   // box·cyl·cone·gable (gable: x0 y0 z0 x1 z1 축)
            public float[] args;
            public string axis;   // gable 용마루 방향 (x·z)
            public int color;     // 팔레트 색 번호, air면 EMPTY
        }

        private class LevelPoint
        {
            public int minLevel;
            public int maxLevel;
            public Vector3 value;
        }

        private readonly List<Shape> shapes = new List<Shape>();

        private readonly List<LevelPoint> headPivots = new List<LevelPoint>();   // 머리가 도는 중심 (복셀 좌표), 뒤 줄이 덮어씀
        private readonly List<LevelPoint> muzzles = new List<LevelPoint>();      // 투사체가 나가는 곳 (복셀 좌표), 뒤 줄이 덮어씀

        public Vector3Int Size { get; private set; }
        public string PieceId { get; private set; }
        public int Levels { get; private set; }   // levels 줄로 정한 레벨 수, 0이면 굽는 쪽 기본값
        public bool HasHead => headPivots.Count > 0;

        /// <summary>모형 텍스트를 읽는다.</summary>
        /// <param name="text">모형 파일 내용</param>
        /// <param name="palette">색 이름을 찾을 팔레트</param>
        /// <returns>읽은 모형</returns>
        public static VoxelModelFile Parse(string text, VoxelPalette palette)
        {
            VoxelModelFile file = new VoxelModelFile();
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Split('#')[0].Trim();
                if (line.Length == 0) continue;
                string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                try
                {
                    file.ParseLine(tokens, palette);
                }
                catch (Exception e)
                {
                    throw new FormatException($"{i + 1}줄 '{line}': {e.Message}");
                }
            }
            if (file.Size == Vector3Int.zero) throw new FormatException("size 줄이 없다");
            return file;
        }

        /// <summary>그 레벨의 머리 회전 중심을 돌려준다.</summary>
        /// <param name="level">기물 레벨</param>
        /// <returns>복셀 좌표</returns>
        public Vector3 HeadPivotAt(int level)
        {
            return PointAt(headPivots, level);
        }

        /// <summary>그 레벨의 투사체 출발점을 돌려준다.</summary>
        /// <param name="level">기물 레벨</param>
        /// <returns>복셀 좌표</returns>
        public Vector3 MuzzleAt(int level)
        {
            return PointAt(muzzles, level);
        }

        /// <summary>그 레벨에 해당하는 도형을 순서대로 칠한 격자를 만든다 (뒤 도형이 덮어씀).</summary>
        /// <param name="level">기물 레벨</param>
        /// <param name="head">true면 머리 도형만, false면 몸통 도형만</param>
        /// <returns>팔레트 색 번호 격자, 빈 칸은 EMPTY</returns>
        public int[,,] Rasterize(int level, bool head)
        {
            int[,,] grid = new int[Size.x, Size.y, Size.z];
            for (int x = 0; x < Size.x; x++)
                for (int y = 0; y < Size.y; y++)
                    for (int z = 0; z < Size.z; z++)
                        grid[x, y, z] = EMPTY;
            foreach (Shape shape in shapes)
            {
                if (shape.head != head || level < shape.minLevel || level > shape.maxLevel) continue;
                Paint(grid, shape);
            }
            return grid;
        }

        /// <summary>한 줄을 읽어 설정이나 도형으로 넣는다.</summary>
        /// <param name="tokens">공백으로 나눈 낱말</param>
        /// <param name="palette">색 이름을 찾을 팔레트</param>
        private void ParseLine(string[] tokens, VoxelPalette palette)
        {
            switch (tokens[0])
            {
                case "size":
                    Size = new Vector3Int(ToInt(tokens[1]), ToInt(tokens[2]), ToInt(tokens[3]));
                    return;
                case "piece":
                    PieceId = tokens[1];
                    return;
                case "levels":
                    Levels = ToInt(tokens[1]);
                    return;
                case "head":
                    headPivots.Add(ParsePoint(tokens));
                    return;
                case "muzzle":
                    muzzles.Add(ParsePoint(tokens));
                    return;
            }
            Shape shape = new Shape();
            ParseRange(tokens[0], out shape.minLevel, out shape.maxLevel);
            int next = 1;
            if (tokens[next] == "head")
            {
                shape.head = true;
                next++;
            }
            shape.kind = tokens[next++];
            int argCount = shape.kind == "box" ? 6 : 5;
            if (shape.kind != "box" && shape.kind != "cyl" && shape.kind != "cone" && shape.kind != "gable") throw new FormatException($"모르는 도형 '{shape.kind}'");
            shape.args = new float[argCount];
            for (int i = 0; i < argCount; i++) shape.args[i] = ToFloat(tokens[next++]);
            if (shape.kind == "gable") shape.axis = tokens[next++];
            string colorName = tokens[next];
            shape.color = colorName == AIR ? EMPTY : palette.GetIndex(colorName);
            shapes.Add(shape);
        }

        /// <summary>head·muzzle 줄(x y z [레벨범위])을 읽는다, 범위가 없으면 모든 레벨.</summary>
        /// <param name="tokens">공백으로 나눈 낱말</param>
        /// <returns>레벨 범위가 붙은 좌표</returns>
        private static LevelPoint ParsePoint(string[] tokens)
        {
            LevelPoint point = new LevelPoint { minLevel = int.MinValue, maxLevel = int.MaxValue };
            point.value = new Vector3(ToFloat(tokens[1]), ToFloat(tokens[2]), ToFloat(tokens[3]));
            if (tokens.Length > 4) ParseRange(tokens[4], out point.minLevel, out point.maxLevel);
            return point;
        }

        /// <summary>"3" 또는 "3-5" 꼴 레벨 범위를 읽는다.</summary>
        /// <param name="token">낱말</param>
        /// <param name="min">시작 레벨</param>
        /// <param name="max">끝 레벨</param>
        private static void ParseRange(string token, out int min, out int max)
        {
            string[] range = token.Split('-');
            min = ToInt(range[0]);
            max = range.Length > 1 ? ToInt(range[1]) : min;
        }

        /// <summary>그 레벨에 해당하는 마지막 좌표를 고른다.</summary>
        /// <param name="points">레벨 범위가 붙은 좌표 목록</param>
        /// <param name="level">기물 레벨</param>
        /// <returns>복셀 좌표, 없으면 0</returns>
        private static Vector3 PointAt(List<LevelPoint> points, int level)
        {
            Vector3 result = Vector3.zero;
            foreach (LevelPoint point in points)
                if (level >= point.minLevel && level <= point.maxLevel) result = point.value;
            return result;
        }

        /// <summary>도형이 덮는 칸에 색을 칠한다.</summary>
        /// <param name="grid">칠할 격자</param>
        /// <param name="shape">도형</param>
        private void Paint(int[,,] grid, Shape shape)
        {
            float[] a = shape.args;
            switch (shape.kind)
            {
                case "box":
                    Fill(grid, (int)a[0], (int)a[1], (int)a[2], (int)a[3], (int)a[4], (int)a[5], shape.color);
                    break;
                case "cyl":
                    for (int y = (int)a[2]; y <= (int)a[3]; y++) FillDisc(grid, a[0], a[1], y, a[4], shape.color);
                    break;
                case "cone":
                    int height = (int)a[3];
                    for (int i = 0; i < height; i++) FillDisc(grid, a[0], a[1], (int)a[2] + i, a[4] * (height - i) / height, shape.color);
                    break;
                case "gable":
                    for (int i = 0; ; i++)
                    {
                        bool alongZ = shape.axis == "z";
                        int low = (int)(alongZ ? a[0] : a[2]) + i, high = (int)(alongZ ? a[3] : a[4]) - i;
                        if (low > high) break;
                        int y = (int)a[1] + i;
                        if (alongZ) Fill(grid, low, y, (int)a[2], high, y, (int)a[4], shape.color);
                        else Fill(grid, (int)a[0], y, low, (int)a[3], y, high, shape.color);
                    }
                    break;
            }
        }

        /// <summary>두 모서리를 포함하는 상자를 칠한다 (격자 밖은 버림).</summary>
        /// <param name="grid">칠할 격자</param>
        /// <param name="x0">시작 x</param>
        /// <param name="y0">시작 y</param>
        /// <param name="z0">시작 z</param>
        /// <param name="x1">끝 x</param>
        /// <param name="y1">끝 y</param>
        /// <param name="z1">끝 z</param>
        /// <param name="color">색 번호</param>
        private void Fill(int[,,] grid, int x0, int y0, int z0, int x1, int y1, int z1, int color)
        {
            for (int x = Mathf.Max(0, Mathf.Min(x0, x1)); x <= Mathf.Min(Size.x - 1, Mathf.Max(x0, x1)); x++)
                for (int y = Mathf.Max(0, Mathf.Min(y0, y1)); y <= Mathf.Min(Size.y - 1, Mathf.Max(y0, y1)); y++)
                    for (int z = Mathf.Max(0, Mathf.Min(z0, z1)); z <= Mathf.Min(Size.z - 1, Mathf.Max(z0, z1)); z++)
                        grid[x, y, z] = color;
        }

        /// <summary>한 층에서 칸 가운데가 원 안에 드는 칸을 칠한다.</summary>
        /// <param name="grid">칠할 격자</param>
        /// <param name="cx">원 중심 x (복셀 경계 좌표)</param>
        /// <param name="cz">원 중심 z</param>
        /// <param name="y">층</param>
        /// <param name="radius">반지름 (복셀)</param>
        /// <param name="color">색 번호</param>
        private void FillDisc(int[,,] grid, float cx, float cz, int y, float radius, int color)
        {
            if (y < 0 || y >= Size.y || radius <= 0f) return;
            for (int x = 0; x < Size.x; x++)
                for (int z = 0; z < Size.z; z++)
                {
                    float dx = x + 0.5f - cx, dz = z + 0.5f - cz;
                    if (dx * dx + dz * dz <= radius * radius) grid[x, y, z] = color;
                }
        }

        /// <summary>정수를 읽는다.</summary>
        /// <param name="token">낱말</param>
        /// <returns>정수</returns>
        private static int ToInt(string token)
        {
            return int.Parse(token, CultureInfo.InvariantCulture);
        }

        /// <summary>실수를 읽는다.</summary>
        /// <param name="token">낱말</param>
        /// <returns>실수</returns>
        private static float ToFloat(string token)
        {
            return float.Parse(token, CultureInfo.InvariantCulture);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace EditorTools.Voxel
{
    // 복셀 색 이름별 음영 목록, 팔레트 텍스처 한 줄의 픽셀 위치와 발광 여부를 정한다
    public class VoxelPalette
    {
        private class Entry
        {
            public int start;      // 텍스처에서 첫 음영 픽셀
            public int count;      // 음영 수
            public bool brick;     // 벽돌처럼 가로로 몇 칸씩 같은 음영
            public bool glow;      // 발광
        }

        private readonly Dictionary<string, int> indexByName = new Dictionary<string, int>();
        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<Color32> pixels = new List<Color32>();
        private readonly List<bool> glowPixels = new List<bool>();

        public int PixelCount => pixels.Count;

        /// <summary>팔레트 텍스트(이름, 16진 색 여러 개, brick·glow 표시)를 읽는다.</summary>
        /// <param name="text">palette.txt 내용</param>
        /// <returns>읽은 팔레트</returns>
        public static VoxelPalette Parse(string text)
        {
            VoxelPalette palette = new VoxelPalette();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Split('#')[0].Trim();
                if (line.Length == 0) continue;
                string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                Entry entry = new Entry { start = palette.pixels.Count };
                for (int i = 1; i < tokens.Length; i++)
                {
                    if (tokens[i] == "brick") entry.brick = true;
                    else if (tokens[i] == "glow") entry.glow = true;
                    else palette.pixels.Add(ParseHex(tokens[i]));
                }
                entry.count = palette.pixels.Count - entry.start;
                if (entry.count == 0) throw new FormatException($"팔레트 '{tokens[0]}'에 색이 없다");
                for (int i = 0; i < entry.count; i++) palette.glowPixels.Add(entry.glow);
                palette.indexByName[tokens[0]] = palette.entries.Count;
                palette.entries.Add(entry);
            }
            return palette;
        }

        /// <summary>색 이름의 번호를 찾는다.</summary>
        /// <param name="name">팔레트 색 이름</param>
        /// <returns>색 번호</returns>
        public int GetIndex(string name)
        {
            if (!indexByName.TryGetValue(name, out int index)) throw new FormatException($"팔레트에 없는 색 '{name}'");
            return index;
        }

        /// <summary>복셀 위치로 음영 하나를 골라 텍스처 픽셀 위치를 돌려준다.</summary>
        /// <param name="colorIndex">색 번호</param>
        /// <param name="x">복셀 x</param>
        /// <param name="y">복셀 y</param>
        /// <param name="z">복셀 z</param>
        /// <returns>텍스처 픽셀 위치</returns>
        public int PickPixel(int colorIndex, int x, int y, int z)
        {
            Entry entry = entries[colorIndex];
            int key = entry.brick ? Hash((x + z + (y % 2) * 2) / 3, y, 0) : Hash(x, y, z);
            return entry.start + key % entry.count;
        }

        /// <summary>음영을 한 줄로 늘어놓은 색 텍스처를 만든다.</summary>
        /// <param name="emission">true면 발광 색만 칠하고 나머지는 검정</param>
        /// <returns>가로 픽셀 수 × 1 텍스처</returns>
        public Texture2D CreateTexture(bool emission)
        {
            Texture2D texture = new Texture2D(pixels.Count, 1, TextureFormat.RGBA32, false);
            Color32[] colors = new Color32[pixels.Count];
            for (int i = 0; i < pixels.Count; i++) colors[i] = !emission || glowPixels[i] ? pixels[i] : new Color32(0, 0, 0, 255);
            texture.SetPixels32(colors);
            texture.Apply();
            return texture;
        }

        /// <summary>RRGGBB 문자열을 색으로 바꾼다.</summary>
        /// <param name="hex">16진 색</param>
        /// <returns>색</returns>
        private static Color32 ParseHex(string hex)
        {
            int value = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
        }

        /// <summary>좌표를 음이 아닌 해시로 섞는다.</summary>
        /// <param name="x">첫 값</param>
        /// <param name="y">둘째 값</param>
        /// <param name="z">셋째 값</param>
        /// <returns>0 이상 해시</returns>
        private static int Hash(int x, int y, int z)
        {
            unchecked
            {
                int h = x * 73856093 ^ y * 19349663 ^ z * 83492791;
                h ^= h >> 13;
                h *= 1274126177;
                return h & int.MaxValue;
            }
        }
    }
}

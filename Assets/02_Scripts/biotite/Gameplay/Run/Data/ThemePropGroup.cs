using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 테마 소품 한 묶음 (나무·작은 소품 등): 스프라이트 후보, 조각마다 개수, 길에서 떨어진 거리·크기·밝기 범위
    [Serializable]
    public class ThemePropGroup
    {
        [SerializeField] private string name = "소품";
        [SerializeField] private List<Sprite> sprites = new List<Sprite>();
        [SerializeField, Min(0)] private int countPerChunk = 20;                        // 배경 조각 하나에 뿌릴 개수
        [SerializeField] private Vector2 sideRange = new Vector2(6f, 29f);              // 길 가운데에서 좌우로 떨어진 거리 최소·최대 (m)
        [SerializeField] private Vector2 sizeRange = new Vector2(1f, 1.6f);             // 크기 배율 최소·최대
        [SerializeField] private Vector2 brightnessRange = new Vector2(1f, 1f);         // 밝기 최소·최대 (1이면 원래 색)

        public string Name => name;
        public IReadOnlyList<Sprite> Sprites => sprites;
        public int CountPerChunk => countPerChunk;

        /// <summary>소품 하나의 스프라이트·자리·크기·밝기·뒤집기를 무작위로 고른다.</summary>
        /// <param name="random">난수</param>
        /// <param name="chunkLength">배경 조각 길이 (m)</param>
        /// <returns>스프라이트, 조각 안 위치, 크기, 밝기, 좌우 뒤집기</returns>
        public (Sprite sprite, Vector3 position, float size, float brightness, bool flip) Roll(System.Random random, float chunkLength)
        {
            Sprite sprite = sprites.Count > 0 ? sprites[random.Next(sprites.Count)] : null;
            float side = Lerp(random, sideRange) * (random.Next(2) == 0 ? -1f : 1f);
            Vector3 position = new Vector3(side, 0f, (float)random.NextDouble() * chunkLength);
            return (sprite, position, Lerp(random, sizeRange), Lerp(random, brightnessRange), random.Next(2) == 0);
        }

        /// <summary>범위 안의 값을 무작위로 고른다.</summary>
        /// <param name="random">난수</param>
        /// <param name="range">최소·최대</param>
        /// <returns>고른 값</returns>
        private static float Lerp(System.Random random, Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, (float)random.NextDouble());
        }
    }
}

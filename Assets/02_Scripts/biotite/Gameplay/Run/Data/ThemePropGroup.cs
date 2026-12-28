using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 테마 소품 한 묶음 (나무·작은 소품 등): 복셀 메시 후보, 조각마다 개수, 땅 가운데에서 떨어진 거리·크기 범위
    [Serializable]
    public class ThemePropGroup
    {
        private const int TURN_COUNT = 4;         // 돌려 놓을 수 있는 방향 수
        private const float TURN_ANGLE = 90f;     // 한 번 도는 각도 (도), 복셀 결이 어긋나지 않게 직각으로만 돌린다

        [SerializeField] private string name = "소품";
        [SerializeField] private List<Mesh> models = new List<Mesh>();
        [SerializeField, Min(0)] private int countPerChunk = 20;                        // 배경 조각 하나에 뿌릴 개수
        [SerializeField] private Vector2 sideRange = new Vector2(6f, 29f);              // 땅 가운데에서 좌우로 떨어진 거리 최소·최대 (m)
        [SerializeField] private Vector2 sizeRange = new Vector2(1f, 1.6f);             // 크기 배율 최소·최대

        public string Name => name;
        public IReadOnlyList<Mesh> Models => models;
        public int CountPerChunk => countPerChunk;

        /// <summary>소품 하나의 메시·자리·크기·방향을 무작위로 고른다.</summary>
        /// <param name="random">난수</param>
        /// <param name="chunkLength">배경 조각 길이 (m)</param>
        /// <returns>메시, 조각 안 위치, 크기, 방향</returns>
        public (Mesh model, Vector3 position, float size, Quaternion rotation) Roll(System.Random random, float chunkLength)
        {
            Mesh model = models.Count > 0 ? models[random.Next(models.Count)] : null;
            float side = Lerp(random, sideRange) * (random.Next(2) == 0 ? -1f : 1f);
            Vector3 position = new Vector3(side, 0f, (float)random.NextDouble() * chunkLength);
            Quaternion rotation = Quaternion.Euler(0f, random.Next(TURN_COUNT) * TURN_ANGLE, 0f);
            return (model, position, Lerp(random, sizeRange), rotation);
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

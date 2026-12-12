using System.Collections.Generic;
using Enemies;
using Maps;
using UnityEngine;

namespace MapEditor
{
    // 지도 데이터의 적 목록과 생성 설정으로 적 배치 템플릿을 무작위로 만든다
    public static class EnemyTemplateGenerator
    {
        private const int POSITION_TRIES = 30;   // 겹치지 않는 자리를 찾을 때 다시 뽑는 횟수

        /// <summary>템플릿을 설정 개수만큼 만든다. 템플릿마다 적 수를 범위에서 뽑고, 자리마다 적 목록에서 하나를 고른다.</summary>
        /// <param name="data">적 목록과 생성 설정을 가진 지도 데이터</param>
        /// <param name="random">난수</param>
        /// <returns>만든 템플릿 목록, 적 목록이 비었으면 빈 목록</returns>
        public static List<EnemyTemplate> Generate(MapGenerationData data, System.Random random)
        {
            List<EnemyTemplate> templates = new List<EnemyTemplate>();
            foreach (MapGenerationData.WaveTier tier in data.WaveTiers)
            {
                List<EnemyData> pool = new List<EnemyData>();
                foreach (EnemyData enemy in tier.Enemies)
                {
                    if (enemy != null) pool.Add(enemy);
                }
                if (pool.Count == 0) continue;
                for (int i = 0; i < tier.TemplateCount; i++)
                {
                    int count = random.Next(tier.EnemyCount.x, tier.EnemyCount.y + 1);
                    List<EnemyTemplate.Slot> slots = new List<EnemyTemplate.Slot>();
                    foreach (Vector3 position in PickPositions(count, data.Area, data.MinSpacing, random))
                    {
                        slots.Add(new EnemyTemplate.Slot(pool[random.Next(pool.Count)].Id, position));
                    }
                    templates.Add(new EnemyTemplate(tier.MinFloor, tier.MaxFloor, slots));
                }
            }
            return templates;
        }

        /// <summary>폭·깊이 안에서 서로 최소 거리를 두는 자리를 최대 count개 고른다 (자리가 모자라면 덜 고른다).</summary>
        /// <param name="count">고를 자리 수</param>
        /// <param name="area">폭(x, 가운데 기준)·깊이(z, 0부터 앞쪽)</param>
        /// <param name="spacing">자리 사이 최소 거리</param>
        /// <param name="random">난수</param>
        /// <returns>고른 자리 목록</returns>
        private static List<Vector3> PickPositions(int count, Vector2 area, float spacing, System.Random random)
        {
            List<Vector3> positions = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < POSITION_TRIES; attempt++)
                {
                    Vector3 point = new Vector3(((float)random.NextDouble() - 0.5f) * area.x, 0f, (float)random.NextDouble() * area.y);
                    if (!IsFarEnough(point, positions, spacing)) continue;
                    positions.Add(point);
                    break;
                }
            }
            return positions;
        }

        /// <summary>이미 고른 자리 모두와 최소 거리 이상 떨어졌는지 확인한다.</summary>
        /// <param name="point">새 자리</param>
        /// <param name="positions">이미 고른 자리</param>
        /// <param name="spacing">최소 거리</param>
        /// <returns>떨어졌는지</returns>
        private static bool IsFarEnough(Vector3 point, List<Vector3> positions, float spacing)
        {
            foreach (Vector3 other in positions)
            {
                if ((other - point).sqrMagnitude < spacing * spacing) return false;
            }
            return true;
        }
    }
}

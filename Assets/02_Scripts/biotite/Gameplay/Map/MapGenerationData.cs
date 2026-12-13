using System;
using System.Collections.Generic;
using Enemies;
using UnityEngine;
using UnityEngine.Serialization;

namespace Maps
{
    // 지도 한 장의 생성 규칙: 격자 크기, 경로 수, 노드 종류 가중치, 고정 층, 이 지역의 적과 미리 만든 적 배치 템플릿, 보물 상자 보상·매복
    [CreateAssetMenu(fileName = "NewMapGenerationData", menuName = "Map/Map Generation Data")]
    public class MapGenerationData : ScriptableObject
    {
        // 노드 종류 하나의 등장 가중치와 제한
        [Serializable]
        public class NodeTypeWeight
        {
            [SerializeField] private EMapNodeType type;
            [SerializeField, Min(0f)] private float weight;
            [SerializeField, Min(0)] private int minFloor;         // 이 층(0부터)보다 낮은 층에는 나오지 않는다
            [SerializeField] private bool noConsecutive;           // 바로 앞 노드와 같은 종류로 이어지지 않는다

            public EMapNodeType Type => type;
            public float Weight => weight;
            public int MinFloor => minFloor;
            public bool NoConsecutive => noConsecutive;
        }

        // 한 층 전체를 정해진 종류로 채우는 규칙
        [Serializable]
        public class FixedFloor
        {
            [SerializeField, Min(0)] private int floor;
            [SerializeField] private EMapNodeType type;

            public int Floor => floor;
            public EMapNodeType Type => type;
        }

        // 층 구간 하나에서 나올 템플릿의 적 수와 적 종류
        [Serializable]
        public class WaveTier
        {
            [SerializeField, Min(0)] private int minFloor;                               // 이 구간의 첫 층 (0부터)
            [SerializeField, Min(0)] private int maxFloor;                               // 이 구간의 마지막 층
            [SerializeField, Min(1)] private int templateCount = 8;                      // 템플릿 생성 버튼으로 만들 개수
            [SerializeField] private Vector2Int enemyCount = new Vector2Int(3, 4);       // 템플릿 하나의 적 수 최소·최대
            [SerializeField] private List<EnemyData> enemies = new List<EnemyData>();   // 이 구간에 나올 적

            public int MinFloor => minFloor;
            public int MaxFloor => maxFloor;
            public int TemplateCount => templateCount;
            public Vector2Int EnemyCount => enemyCount;
            public IReadOnlyList<EnemyData> Enemies => enemies;
        }

        [SerializeField] private MapThemeData theme;             // 방 겉모습 (벽·바닥·소품·조명)

        [SerializeField, Min(2)] private int floorCount = 10;   // 마지막 층이 보스
        [SerializeField, Min(1)] private int columnCount = 7;
        [SerializeField, Min(1)] private int pathCount = 6;

        [SerializeField] private List<NodeTypeWeight> weights = new List<NodeTypeWeight>();
        [SerializeField] private List<FixedFloor> fixedFloors = new List<FixedFloor>();

        [SerializeField] private List<EnemyData> enemies = new List<EnemyData>();   // 이 지역에 나오는 적
        [SerializeField] private EnemyData boss;                                     // 보스 노드에서 나올 적
        [SerializeField] private FloorScalingData floorScaling;                      // 층마다 적 체력·정수·공격력 배율 표, 비우면 배율 없음

        [SerializeField] private List<WaveTier> waveTiers = new List<WaveTier>();   // 층 구간별 템플릿 생성 규칙 (초반은 적고 약하게)
        [SerializeField] private Vector2 area = new Vector2(6f, 3.5f);               // 적을 흩을 폭·깊이 (m, 스포너 기준 앞쪽)
        [SerializeField, Min(0.1f)] private float minSpacing = 1.2f;                 // 적 사이 최소 거리 (m)
        [SerializeField] private List<EnemyTemplate> templates = new List<EnemyTemplate>();

        [SerializeField] private LootTable treasureLoot = new LootTable();               // 보물 상자에서 나올 전리품
        [SerializeField] private Vector2Int treasureGold = new Vector2Int(10, 30);         // 보물 상자 골드 최소·최대
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("mimicChance")] private float ambushChance = 0.2f;   // 상자를 열 때 그 층 템플릿 무리가 매복해 나올 확률

        public MapThemeData Theme => theme;

        public int FloorCount => floorCount;
        public int ColumnCount => columnCount;
        public int PathCount => pathCount;

        public IReadOnlyList<NodeTypeWeight> Weights => weights;

        public IReadOnlyList<EnemyData> Enemies => enemies;
        public EnemyData Boss => boss;

        public IReadOnlyList<WaveTier> WaveTiers => waveTiers;
        public Vector2 Area => area;
        public float MinSpacing => minSpacing;
        public IReadOnlyList<EnemyTemplate> Templates => templates;

        public LootTable TreasureLoot => treasureLoot;
        public Vector2Int TreasureGold => treasureGold;
        public float AmbushChance => ambushChance;

        /// <summary>floor 층의 적 배율을 구한다. 표가 없으면 배율 없음.</summary>
        /// <param name="floor">층 (0부터)</param>
        /// <returns>그 층의 배율</returns>
        public FloorScale GetFloorScale(int floor)
        {
            return floorScaling != null ? floorScaling.Get(floor) : FloorScale.One;
        }

        /// <summary>floor 층에 고정 종류가 있으면 꺼낸다.</summary>
        /// <param name="floor">층 (0부터)</param>
        /// <param name="type">고정 종류</param>
        /// <returns>고정 층인지</returns>
        public bool TryGetFixedType(int floor, out EMapNodeType type)
        {
            foreach (FixedFloor fixedFloor in fixedFloors)
            {
                if (fixedFloor.Floor != floor) continue;
                type = fixedFloor.Type;
                return true;
            }
            type = EMapNodeType.Battle;
            return false;
        }

        /// <summary>이 지역 적 목록에서 id로 적 데이터를 찾는다.</summary>
        /// <param name="id">적 id</param>
        /// <returns>적 데이터, 없으면 null</returns>
        public EnemyData FindEnemy(string id)
        {
            foreach (EnemyData enemy in enemies)
            {
                if (enemy != null && enemy.Id == id) return enemy;
            }
            return null;
        }

#if UNITY_EDITOR
        /// <summary>템플릿 목록을 바꾼다 (에디터의 템플릿 생성 버튼 전용).</summary>
        /// <param name="created">새 템플릿 목록</param>
        public void SetTemplates(List<EnemyTemplate> created)
        {
            templates = created;
        }
#endif
    }
}

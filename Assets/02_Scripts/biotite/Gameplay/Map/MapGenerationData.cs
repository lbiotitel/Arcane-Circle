using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maps
{
    // 지도 한 장의 생성 규칙: 격자 크기, 경로 수, 노드 종류 가중치, 고정 층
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

        [SerializeField, Min(2)] private int floorCount = 10;   // 마지막 층이 보스
        [SerializeField, Min(1)] private int columnCount = 7;
        [SerializeField, Min(1)] private int pathCount = 6;

        [SerializeField] private List<NodeTypeWeight> weights = new List<NodeTypeWeight>();
        [SerializeField] private List<FixedFloor> fixedFloors = new List<FixedFloor>();

        public int FloorCount => floorCount;
        public int ColumnCount => columnCount;
        public int PathCount => pathCount;

        public IReadOnlyList<NodeTypeWeight> Weights => weights;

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
    }
}

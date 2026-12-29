using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CastleSystem
{
    // 가장 넓은 땅을 두른 성벽 모형: 앞면에 맞을 지점과 충돌 상자를 두고 성문을 여닫는다
    public class RoyalWall
    {
        private const float THICKNESS = CastleGrid.MODEL_SIZE;   // 벽 두께 (m)
        public const float HALF = CastleBoard.LAND_LIMIT * CastleGrid.CELL_SIZE * 0.5f + THICKNESS;   // 가운데에서 벽 바깥 면까지 (m)
        public const float TOP = 0.9f;               // 옆벽과 뒷벽의 높이 (m)

        private const string LEFT_GATE = "Head/GateLeft";     // 모형에서 문짝을 찾는 경로
        private const string RIGHT_GATE = "Head/GateRight";
        private const float GATE_ANGLE = 90f;        // 안쪽으로 열리는 각도 (도)
        private const float GATE_DURATION = 0.6f;    // 여닫는 시간 (초)

        private const float SPOT_GAP = 0.4f;         // 맞을 지점 사이 거리 (m)

        public Transform Model { get; }
        private readonly Transform leftGate;    // 원점이 경첩인 왼쪽 문짝
        private readonly Transform rightGate;
        private readonly List<WallSpot> spots = new List<WallSpot>();
        public IReadOnlyList<WallSpot> Spots => spots;   // 앞면의 맞을 지점

        /// <summary>모형을 세우고 맞을 지점과 충돌 상자를 만든다.</summary>
        /// <param name="prefab">종족 성벽 프리팹 (정문이 -z)</param>
        /// <param name="parent">모형의 부모</param>
        /// <param name="castle">피해를 받을 성</param>
        public RoyalWall(GameObject prefab, Transform parent, Castle castle)
        {
            Model = Object.Instantiate(prefab, parent).transform;
            leftGate = Model.Find(LEFT_GATE);
            rightGate = Model.Find(RIGHT_GATE);
            Model.gameObject.layer = castle.gameObject.layer;
            BoxCollider box = Model.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (TOP * 0.5f);
            box.size = new Vector3(HALF * 2f, TOP, HALF * 2f);
            CreateSpots(castle);
        }

        /// <summary>앞면을 따라 같은 간격으로 맞을 지점을 놓는다.</summary>
        /// <param name="castle">피해를 받을 성</param>
        private void CreateSpots(Castle castle)
        {
            int count = Mathf.FloorToInt(HALF * 2f / SPOT_GAP);
            float start = -(count - 1) * SPOT_GAP * 0.5f;
            for (int i = 0; i < count; i++)
            {
                WallSpot spot = new GameObject("WallSpot").AddComponent<WallSpot>();
                spot.transform.SetParent(Model, false);
                spot.transform.localPosition = new Vector3(start + i * SPOT_GAP, 0f, -HALF);
                spot.Init(castle);
                spots.Add(spot);
            }
        }

        /// <summary>성문을 안쪽으로 연다.</summary>
        public void OpenGate()
        {
            Turn(GATE_ANGLE);
        }

        /// <summary>성문을 닫는다.</summary>
        public void CloseGate()
        {
            Turn(0f);
        }

        /// <summary>두 문짝을 서로 반대쪽으로 돌린다.</summary>
        /// <param name="angle">안쪽으로 연 각도 (도)</param>
        private void Turn(float angle)
        {
            Swing(leftGate, -angle);
            Swing(rightGate, angle);
        }

        /// <summary>문짝 하나를 돌린다.</summary>
        /// <param name="gate">문짝</param>
        /// <param name="yaw">돌릴 각도 (도)</param>
        private static void Swing(Transform gate, float yaw)
        {
            gate.DOKill();
            gate.DOLocalRotate(new Vector3(0f, yaw, 0f), GATE_DURATION).SetLink(gate.gameObject);
        }
    }
}

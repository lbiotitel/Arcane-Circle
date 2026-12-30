using System.Collections.Generic;
using DG.Tweening;
using RunSystem;
using UnityEngine;

namespace CastleSystem
{
    // 가장 넓은 땅을 두른 성벽 모형: 맞을 지점을 두고 성문을 여닫으며, 맞으면 번쩍이고 체력이 줄면 무너진다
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

        private const int SPARK_COUNT = 7;           // 한 번 맞을 때 튀는 불꽃 수
        private const int MAX_SPARKS = 300;          // 여럿이 함께 때릴 때 떠 있을 수 있는 불꽃 수
        private readonly ParticleSystem hitSpark;    // 맞은 자리마다 옮겨 가며 뿜는 불꽃

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float FLASH_BRIGHTNESS = 1.6f;   // 맞은 순간의 밝기 배율
        private const float FLASH_DURATION = 0.12f;    // 원래 밝기로 돌아오는 시간 (초)
        private const float FLASH_REST = 0.3f;         // 다음에 번쩍일 때까지 쉬는 시간 (초)
        private readonly MeshRenderer[] renderers;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private Tween flash;   // 번쩍이고 쉬는 동안 살아 있다

        private static readonly float[] StageRatios = { 0.7f, 0.4f, 0.15f };   // 체력 비율이 이 아래면 한 단계씩 더 무너진다
        private readonly MeshFilter[] filters;                               // 벽·문루·문짝
        private readonly List<Mesh[]> stageMeshes = new List<Mesh[]>();      // 단계마다 filters 순서의 메시, 0은 멀쩡한 모습
        private int stage;                                                   // 지금 보이는 단계

        private const int DUST_SPOTS = 6;            // 무너질 때 앞면에서 먼지가 이는 자리 수
        private const int DUST_COUNT = 6;            // 자리마다 이는 먼지 수
        private readonly ParticleSystem dust;

        private const float SHAKE_DISTANCE = 0.08f;  // 무너질 때 뒤로 밀렸다 돌아오는 거리 (m)
        private const float SHAKE_DURATION = 0.35f;  // 흔들리는 시간 (초)
        private const int SHAKE_VIBRATO = 8;         // 흔들리는 횟수
        private const float SHAKE_ELASTICITY = 0.5f; // 반대쪽으로 넘어가는 정도 (0~1)

        #region 세우기

        /// <summary>모형을 세우고 맞을 지점과 충돌 상자를 만든다.</summary>
        /// <param name="faction">성벽 모형과 무너진 모형을 가진 종족 (정문이 -z)</param>
        /// <param name="parent">모형의 부모</param>
        /// <param name="castle">피해를 받을 성</param>
        /// <param name="visual">불꽃과 먼지를 가진 연출 묶음</param>
        public RoyalWall(FactionData faction, Transform parent, Castle castle, CastleVisualData visual)
        {
            Model = Object.Instantiate(faction.RoyalWall, parent).transform;
            leftGate = Model.Find(LEFT_GATE);
            rightGate = Model.Find(RIGHT_GATE);
            renderers = Model.GetComponentsInChildren<MeshRenderer>();
            filters = Model.GetComponentsInChildren<MeshFilter>();
            stageMeshes.Add(CollectMeshes(Model.gameObject));
            foreach (GameObject damaged in faction.RoyalWallDamages) stageMeshes.Add(CollectMeshes(damaged));
            dust = Object.Instantiate(visual.WallDust, Model);
            hitSpark = Object.Instantiate(visual.WallSpark, Model);
            ParticleSystem.MainModule main = hitSpark.main;
            main.maxParticles = MAX_SPARKS;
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
                spot.OnHit += PlayHit;
                spots.Add(spot);
            }
        }

        /// <summary>모형의 벽·문루·문짝 메시를 순서대로 모은다.</summary>
        /// <param name="model">모형</param>
        /// <returns>메시들</returns>
        private static Mesh[] CollectMeshes(GameObject model)
        {
            MeshFilter[] found = model.GetComponentsInChildren<MeshFilter>();
            return System.Array.ConvertAll(found, filter => filter.sharedMesh);
        }

        #endregion

        #region 무너지기

        /// <summary>남은 체력에 맞는 모습으로 바꾸고, 더 무너졌으면 먼지를 일으키며 한 번 흔든다.</summary>
        /// <param name="hpRatio">남은 성벽 체력 비율</param>
        public void ShowDamage(float hpRatio)
        {
            int next = Mathf.Min(GetStage(hpRatio), stageMeshes.Count - 1);
            if (next == stage) return;
            bool isWorse = next > stage;
            stage = next;
            for (int i = 0; i < filters.Length; i++) filters[i].sharedMesh = stageMeshes[stage][i];
            if (isWorse) PlayCrumble();
        }

        /// <summary>체력 비율로 무너진 단계를 정한다.</summary>
        /// <param name="hpRatio">남은 성벽 체력 비율</param>
        /// <returns>0이면 멀쩡하고 클수록 더 무너진 단계</returns>
        public static int GetStage(float hpRatio)
        {
            int count = 0;
            foreach (float ratio in StageRatios) if (hpRatio <= ratio) count++;
            return count;
        }

        /// <summary>앞면을 따라 먼지를 일으키고 성벽을 뒤로 한 번 흔든다.</summary>
        private void PlayCrumble()
        {
            for (int i = 0; i < DUST_SPOTS; i++)
            {
                WallSpot spot = spots[(spots.Count - 1) * i / (DUST_SPOTS - 1)];
                ParticleSystem.EmitParams puff = new ParticleSystem.EmitParams
                {
                    position = dust.transform.InverseTransformPoint(spot.Position),
                    applyShapeToPosition = true,
                };
                dust.Emit(puff, DUST_COUNT);
            }
            Vector3 back = Model.localRotation * Vector3.forward;   // 모형의 정문이 -z라 뒤는 +z
            Model.DOPunchPosition(back * SHAKE_DISTANCE, SHAKE_DURATION, SHAKE_VIBRATO, SHAKE_ELASTICITY).SetLink(Model.gameObject);
        }

        #endregion

        #region 맞기

        /// <summary>맞은 자리에 불꽃을 튀기고, 쉬는 중이 아니면 성벽을 번쩍인다.</summary>
        /// <param name="position">맞은 자리 (월드)</param>
        private void PlayHit(Vector3 position)
        {
            ParticleSystem.EmitParams spark = new ParticleSystem.EmitParams
            {
                position = hitSpark.transform.InverseTransformPoint(position),
                applyShapeToPosition = true,
            };
            hitSpark.Emit(spark, SPARK_COUNT);
            if (flash.IsActive()) return;
            flash = DOTween.Sequence().SetLink(Model.gameObject)
                .Append(DOVirtual.Float(FLASH_BRIGHTNESS, 1f, FLASH_DURATION, SetBrightness))
                .AppendInterval(FLASH_REST);
        }

        /// <summary>성벽 모형의 밝기를 바꾼다.</summary>
        /// <param name="brightness">밝기 배율, 1이면 원래 색</param>
        private void SetBrightness(float brightness)
        {
            block.SetColor(BaseColorId, Color.white * brightness);
            foreach (MeshRenderer renderer in renderers) renderer.SetPropertyBlock(brightness > 1f ? block : null);
        }

        #endregion

        #region 성문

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

        #endregion
    }
}

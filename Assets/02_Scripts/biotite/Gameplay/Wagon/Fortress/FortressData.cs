using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 이동 요새가 움직이는 방식
    public enum EFortressDrive
    {
        Legs,     // 다리로 걷는다
        Wheels,   // 큰 바퀴로 구른다
        Float,    // 떠 있는 수정으로 떠다닌다
    }

    // 종족 이동 요새 하나의 겉모습: 바닥·몸통·앞뒤 장식과 움직임 모형·값 (바퀴를 넣으면 구르고, 수정을 넣으면 떠다니고, 아니면 다리로 걷는다)
    [CreateAssetMenu(fileName = "NewFortress", menuName = "Wagon/Fortress Data")]
    public class FortressData : ScriptableObject
    {
        [SerializeField] private GameObject deckModel;    // 바닥 한 칸
        [SerializeField] private GameObject railModel;    // 바깥 테두리 난간 (x 방향 한 칸 길이)
        [SerializeField] private GameObject hullModel;    // 기본 차대 아래에 매달린 몸통
        [SerializeField] private GameObject frontModel;   // 바닥 앞 끝에 붙는 장식 (머리·성문), 비워도 됨
        [SerializeField] private GameObject backModel;    // 바닥 뒤 끝에 붙는 장식 (꼬리·휘장), 비워도 됨
        [SerializeField, Min(0.1f)] private float deckTop = 1.5f;   // 바닥 윗면 높이 (m)

        [SerializeField] private GameObject gateModel;       // 옆문 문틀과 어두운 입구 (z 앞쪽이 바깥)
        [SerializeField] private GameObject gateDoorModel;   // 문틀과 같은 격자에 그린 문짝
        [SerializeField] private GameObject gateRampModel;   // 땅으로 내미는 발판 (z 앞쪽이 바깥, 길이를 늘려 쓴다)

        [SerializeField] private GameObject shoulderModel;     // 바닥 옆에 붙어 다리·바퀴를 잡는 어깨
        [SerializeField] private GameObject beamModel;         // 어깨끼리 잇는 들보 (y축 길이를 늘려 쓴다)
        [SerializeField] private GameObject postModel;         // 맨 뒤 어깨에 서는 기둥 (굴뚝·등불·깃발), 비워도 됨
        [SerializeField] private ParticleSystem smokePrefab;   // 기둥 꼭대기 연기, 비워도 됨
        [SerializeField, Range(2, 4)] private int pairs = 2;   // 좌우 다리·바퀴 쌍 수
        [SerializeField] private float shoulderInset = 0.35f;  // 바닥 앞뒤 끝에서 맨 앞뒤 어깨 가운데까지 거리 (m)
        [SerializeField, Min(0.1f)] private float hipHeight = 1.02f;   // 어깨 가운데 높이 (m)

        [SerializeField] private GameObject wheelModel;   // 바퀴 (y축이 축, 원점이 안쪽 면), 넣으면 다리 대신 쓴다

        [SerializeField] private GameObject crystalModel;   // 양옆에 떠 있는 마력 수정, 넣으면 다리 대신 떠다닌다

        [SerializeField] private GameObject thighModel;   // 허벅지 (원점이 엉덩이, 끝이 무릎)
        [SerializeField] private GameObject shinModel;    // 정강이 (원점이 무릎, 끝이 발목)
        [SerializeField] private GameObject footModel;    // 발 (원점이 발바닥)
        [SerializeField] private GameObject gearModel;    // 어깨 바깥에서 도는 톱니 (y축이 축), 비워도 됨
        [SerializeField] private ParticleSystem dustPrefab;   // 발이 닿을 때 흙먼지
        [SerializeField] private Vector3 kneeDirection = new Vector3(0.6f, 1f, 0f);   // 무릎이 굽는 쪽 (x는 바깥, y는 위, z는 앞)
        [SerializeField, Min(0f)] private float footOut = 0.8f;       // 엉덩이에서 발까지 바깥쪽 거리 (m)
        [SerializeField, Min(0f)] private float footSpread = 0.85f;   // 맨 앞뒤 발을 앞뒤로 벌린 거리 (m)

        [SerializeField, FormerlySerializedAs("sidePace")] private bool isSameSideStep;   // 같은 쪽 발끼리 함께 딛는지, 아니면 엇갈려 딛는다
        [SerializeField, Min(0.1f)] private float stride = 2.2f;             // 한 발이 땅에 붙어 밀리는 거리 (m)
        [SerializeField, Range(0.1f, 0.9f)] private float stance = 0.42f;    // 한 걸음 주기에서 발이 땅에 붙어 있는 비율
        [SerializeField, Min(0f)] private float footLift = 0.5f;             // 발을 드는 높이 (m)
        [SerializeField, Min(0f)] private float bodyBounce = 0.08f;          // 갈 때 몸통이 오르내리는 높이 (m)

        public GameObject DeckModel => deckModel;
        public GameObject RailModel => railModel;
        public GameObject HullModel => hullModel;
        public GameObject FrontModel => frontModel;
        public GameObject BackModel => backModel;
        public float DeckTop => deckTop;
        public float DeckBottom => deckTop - HeightOf(deckModel);     // 바닥판 아랫면 높이 (m)
        public float HullBottom => DeckBottom - HeightOf(hullModel);  // 몸통 아랫면 높이 (m)
        public EFortressDrive Drive => wheelModel != null ? EFortressDrive.Wheels : crystalModel != null ? EFortressDrive.Float : EFortressDrive.Legs;   // 넣은 모형으로 정한 움직이는 방식

        public GameObject GateModel => gateModel;
        public GameObject GateDoorModel => gateDoorModel;
        public GameObject GateRampModel => gateRampModel;

        public GameObject ShoulderModel => shoulderModel;
        public GameObject BeamModel => beamModel;
        public GameObject PostModel => postModel;
        public ParticleSystem SmokePrefab => smokePrefab;
        public int Pairs => pairs;
        public float ShoulderInset => shoulderInset;
        public float HipHeight => hipHeight;

        public GameObject WheelModel => wheelModel;

        public GameObject CrystalModel => crystalModel;

        public GameObject ThighModel => thighModel;
        public GameObject ShinModel => shinModel;
        public GameObject FootModel => footModel;
        public GameObject GearModel => gearModel;
        public ParticleSystem DustPrefab => dustPrefab;
        public Vector3 KneeDirection => kneeDirection;
        public float FootOut => footOut;
        public float FootSpread => footSpread;

        public bool IsSameSideStep => isSameSideStep;
        public float Stride => stride;
        public float Stance => stance;
        public float CycleLength => stride / stance;   // 모든 발이 한 번씩 딛는 데 가는 거리 (m)
        public float FootLift => footLift;

        // 바닥 옆 끝에서 다리·바퀴·수정 바깥 끝까지 거리 (m)
        public float LimbSpan => Drive switch
        {
            EFortressDrive.Wheels => BoundsOf(shoulderModel).size.x + HeightOf(wheelModel),
            EFortressDrive.Float => BoundsOf(shoulderModel).size.x + BoundsOf(crystalModel).size.x,
            _ => BoundsOf(shoulderModel).extents.x + footOut + BoundsOf(footModel).extents.x,
        };

        /// <summary>간 거리에서 걸음 주기의 위상을 구한다 (반 주기마다 한 번 딛는다).</summary>
        /// <param name="traveled">지금까지 간 거리 (m)</param>
        /// <returns>위상 (라디안, π마다 한 걸음)</returns>
        public float StepPhase(float traveled)
        {
            return traveled / (CycleLength * 0.5f) * Mathf.PI;
        }

        /// <summary>간 거리에 맞춰 몸통이 오르내린 높이를 구한다.</summary>
        /// <param name="traveled">지금까지 간 거리 (m)</param>
        /// <returns>오른 높이 (m)</returns>
        public float BounceAt(float traveled)
        {
            return Mathf.Abs(Mathf.Sin(StepPhase(traveled))) * bodyBounce;
        }

        /// <summary>앞 장식을 바닥 앞 끝에 붙일 앞뒤 자리를 구한다.</summary>
        /// <param name="deckFront">바닥 앞 끝 (m)</param>
        /// <returns>장식 원점의 앞뒤 자리 (m)</returns>
        public float FrontTrimZ(float deckFront)
        {
            return deckFront - BoundsOf(frontModel).min.z;
        }

        /// <summary>뒤 장식을 바닥 뒤 끝에 붙일 앞뒤 자리를 구한다.</summary>
        /// <param name="deckBack">바닥 뒤 끝 (m)</param>
        /// <returns>장식 원점의 앞뒤 자리 (m)</returns>
        public float BackTrimZ(float deckBack)
        {
            return deckBack - BoundsOf(backModel).max.z;
        }

        /// <summary>복셀 모형의 크기를 구한다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <returns>모형 로컬 경계</returns>
        public static Bounds BoundsOf(GameObject model)
        {
            return model.GetComponent<MeshFilter>().sharedMesh.bounds;
        }

        /// <summary>복셀 모형의 높이를 구한다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <returns>원점에서 꼭대기까지 높이 (m)</returns>
        public static float HeightOf(GameObject model)
        {
            return BoundsOf(model).max.y;
        }
    }
}

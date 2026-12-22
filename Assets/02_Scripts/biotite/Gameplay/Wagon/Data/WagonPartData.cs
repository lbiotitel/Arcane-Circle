using System.Collections.Generic;
using Items;
using RunSystem;
using Stats;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 마차 기물, 출신 종족·종류·태그·격자 모양·스탯·패시브·능력을 가진다 (포탑·막사는 하위 기물이 종류별 값을 더 가진다)
    [CreateAssetMenu(fileName = "NewWagonPart", menuName = "Wagon/Wagon Part")]
    public class WagonPartData : ItemData
    {
        private const int ROTATION_COUNT = 4;

        [SerializeField] private EFaction faction;
        [SerializeField] private Sprite icon;
        [SerializeField] private Sprite blockIcon;   // 바닥이 격자에 맞고 높이가 한 칸 위로 솟는 앞면 그림, 모형이 없으면 빈다
        [SerializeField] private Color color = Color.gray;   // 조립 창 칸 색·임시 모형 색
        [SerializeField] private EWagonPartKind kind;
        [SerializeField] private List<EPieceTag> tags = new List<EPieceTag>();   // 역할 태그
        [SerializeField] private List<Vector2Int> shape = new List<Vector2Int> { Vector2Int.zero };   // 차지하는 칸 (왼쪽 위 기준, y는 뒤쪽)
        private Vector2Int[][] rotatedCells;   // 회전 단계별 칸, 처음 쓸 때 만든다

        [SerializeField, Min(0f)] private float hp = 20f;   // 기물 체력, 마차 체력은 놓인 기물의 합이다 (판자는 쓰지 않음)

        [SerializeField] private List<StatModifier> stats = new List<StatModifier>();             // 마차에 거는 스탯 (포탑은 포탑 자신에, 막사는 병사에)
        [SerializeField, FormerlySerializedAs("rules")] private List<PassiveAbility> passives = new List<PassiveAbility>();   // 늘 걸려 있는 패시브
        [SerializeField] private List<TriggerAbility> abilities = new List<TriggerAbility>();   // 대결 중 조건이 맞으면 발동하는 능력

        [SerializeField, Min(0f)] private float roundGold;   // 놓아 두면 매 판 얻는 골드
        [SerializeField, FormerlySerializedAs("goldNeedsIntact")] private bool isGoldIntactOnly;       // 지난 대결에서 부서지지 않아야 골드를 주는지
        [SerializeField, Min(1)] private int goldEvery = 1;  // 골드를 몇 판마다 주는지

        [SerializeField, FormerlySerializedAs("notSold")] private bool isShopExcluded;   // 상점에 나오지 않는지 (합체·변신·추가 기물)

        [SerializeField] private List<GameObject> levelModels = new List<GameObject>();   // 3D 모형 (첫 칸만 씀, 레벨 시절 이름 유지), 비우면 종류별 임시 도형

        public EFaction Faction => faction;
        public Sprite Icon => icon;
        public Sprite BlockIcon => blockIcon;
        public Color Color => color;
        public EWagonPartKind Kind => kind;
        public bool IsPlank => kind == EWagonPartKind.Plank;   // 바닥을 넓히는 판자인지
        public IReadOnlyList<EPieceTag> Tags => tags;
        public float Hp => hp;
        public IReadOnlyList<StatModifier> Stats => stats;
        public IReadOnlyList<PassiveAbility> Passives => passives;
        public IReadOnlyList<TriggerAbility> Abilities => abilities;
        public TriggerAbility Action => abilities.Find(ability => ability.IsAction);   // 행동력을 내는 본 행동(막사 소환), 없으면 null
        public float RoundGold => roundGold;
        public bool IsGoldIntactOnly => isGoldIntactOnly;
        public int GoldEvery => Mathf.Max(1, goldEvery);
        public bool IsShopExcluded => isShopExcluded;
        public virtual StatBlock BodyStats => new StatBlock();   // 기물 몸의 기본 스탯, 빠진 스탯은 공용 기본값
        public virtual bool IsTower => false;   // 종족이 갖고 시작하는 타워인지

        /// <summary>대결 중 기물이 직접 할 행동을 만든다.</summary>
        /// <param name="body">기물의 몸</param>
        /// <param name="owner">기물을 실은 마차</param>
        /// <returns>행동, 없으면 null</returns>
        public virtual IPartAction CreateAction(PartBody body, WagonController owner)
        {
            return null;
        }

        /// <summary>놓은 뒤 지난 판 수를 세야 하는 기물인지 확인한다 (판마다 쌓이는 효과나 몇 판마다 주는 골드).</summary>
        /// <returns>세야 하는지</returns>
        public bool CountsRounds()
        {
            if (GoldEvery > 1) return true;   // 몇 판마다 골드를 주는지 세어야 한다
            foreach (PassiveAbility passive in Passives) if (passive.IsRoundCounted) return true;
            foreach (TriggerAbility ability in Abilities) foreach (TriggerEffect effect in ability.Effects) if (effect.IsRoundCounted) return true;
            return false;
        }

        /// <summary>그 태그가 있는지 확인한다.</summary>
        /// <param name="tag">역할 태그</param>
        /// <returns>있는지</returns>
        public bool HasTag(EPieceTag tag)
        {
            return tags.Contains(tag);
        }

        public GameObject Model => levelModels.Count > 0 ? levelModels[0] : null;   // 3D 모형 프리팹, 없으면 null

        /// <summary>회전을 반영한 차지 칸을 돌려준다.</summary>
        /// <param name="rotation">시계 방향 90° 단계 (0~3)</param>
        /// <returns>왼쪽 위가 0인 칸 목록</returns>
        public IReadOnlyList<Vector2Int> GetCells(int rotation)
        {
            if (rotatedCells == null) BuildRotations();
            return rotatedCells[((rotation % ROTATION_COUNT) + ROTATION_COUNT) % ROTATION_COUNT];
        }

        /// <summary>회전을 반영한 감싸는 크기를 돌려준다.</summary>
        /// <param name="rotation">시계 방향 90° 단계 (0~3)</param>
        /// <returns>가로·세로 칸 수</returns>
        public Vector2Int GetSize(int rotation)
        {
            Vector2Int size = Vector2Int.zero;
            foreach (Vector2Int cell in GetCells(rotation)) size = Vector2Int.Max(size, cell + Vector2Int.one);
            return size;
        }

        /// <summary>좌우로 뒤집은 모양과 같은 회전 단계를 찾는다 (여럿이면 바라보는 방향까지 뒤집힌 것).</summary>
        /// <param name="rotation">원래 회전 단계</param>
        /// <returns>뒤집은 모양의 회전 단계, 돌려서 만들 수 없는 모양이면 원래 단계</returns>
        public int GetMirroredRotation(int rotation)
        {
            int width = GetSize(rotation).x;
            HashSet<Vector2Int> flipped = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in GetCells(rotation)) flipped.Add(new Vector2Int(width - 1 - cell.x, cell.y));
            int turned = ROTATION_COUNT - rotation;   // 왼쪽과 오른쪽을 맞바꾼 방향
            for (int i = 0; i < ROTATION_COUNT; i++) if (flipped.SetEquals(GetCells(turned + i))) return (turned + i) % ROTATION_COUNT;
            return rotation;
        }

        /// <summary>인스펙터에서 모양을 고치면 회전 캐시를 버린다.</summary>
        private void OnValidate()
        {
            rotatedCells = null;
        }

        /// <summary>겹친 칸을 빼고 왼쪽 위로 붙인 모양에서 네 방향 회전을 만든다 (LootData와 같은 방식).</summary>
        private void BuildRotations()
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            if (shape != null) foreach (Vector2Int cell in shape) if (!cells.Contains(cell)) cells.Add(cell);
            if (cells.Count == 0) cells.Add(Vector2Int.zero);
            rotatedCells = new Vector2Int[ROTATION_COUNT][];
            rotatedCells[0] = Normalize(cells);
            for (int i = 1; i < ROTATION_COUNT; i++)
            {
                int height = 0;
                foreach (Vector2Int cell in rotatedCells[i - 1]) height = Mathf.Max(height, cell.y + 1);
                List<Vector2Int> turned = new List<Vector2Int>();
                foreach (Vector2Int cell in rotatedCells[i - 1]) turned.Add(new Vector2Int(height - 1 - cell.y, cell.x));
                rotatedCells[i] = Normalize(turned);
            }
        }

        /// <summary>가장 왼쪽·위 칸이 0이 되게 옮긴다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <returns>옮긴 칸</returns>
        private static Vector2Int[] Normalize(List<Vector2Int> cells)
        {
            Vector2Int min = cells[0];
            foreach (Vector2Int cell in cells) min = Vector2Int.Min(min, cell);
            Vector2Int[] result = new Vector2Int[cells.Count];
            for (int i = 0; i < cells.Count; i++) result[i] = cells[i] - min;
            return result;
        }
    }
}

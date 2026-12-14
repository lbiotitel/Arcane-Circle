using System.Collections.Generic;
using Items;
using Skills;
using UnityEngine;

namespace Prototype.Runner
{
    // 마차 부품 카드, 거래처·종류·격자 모양·스탯·이웃 보너스와 종류별 값(포탑 평타·성 평타·막사 호위병·마법 대상)을 가진다
    [CreateAssetMenu(fileName = "NewWagonPart", menuName = "Prototype/Wagon Part")]
    public class WagonPartData : ItemData
    {
        private const int ROTATION_COUNT = 4;

        [SerializeField] private EFaction faction;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color color = Color.gray;   // 조립 창 칸 색·임시 모형 색
        [SerializeField] private EWagonPartKind kind;
        [SerializeField] private List<Vector2Int> shape = new List<Vector2Int> { Vector2Int.zero };   // 차지하는 칸 (왼쪽 위 기준, y는 뒤쪽)
        private Vector2Int[][] rotatedCells;   // 회전 단계별 칸, 처음 쓸 때 만든다

        [SerializeField] private List<EquipmentStat> stats = new List<EquipmentStat>();             // 마차에 거는 스탯 (포탑은 포탑 자신에)
        [SerializeField] private List<NeighborBonus> neighborBonuses = new List<NeighborBonus>();
        [SerializeField] private List<PartBranch> branches = new List<PartBranch>();   // 정수로 올리는 강화 갈래, 하나만 고른다

        [SerializeField] private BasicAttackSkillData turretAttack;   // 포탑 평타
        [SerializeField] private CooldownSkillData turretSkill;       // 포탑 평타로 충전되는 스킬, 비워도 됨
        [SerializeField, Min(1f)] private float turretRange = 18f;    // 포탑 사거리 (m)

        [SerializeField] private BasicAttackSkillData castleAttack;   // 성: 플레이어 평타를 이것으로 바꾼다, 비우면 원래 평타

        [SerializeField] private BasicAttackSkillData unitAttack;     // 막사: 호위병 평타
        [SerializeField, Min(1f)] private float unitCooldown = 12f;   // 막사: 호위병을 부르는 간격 (초)
        [SerializeField, Min(1f)] private float unitLifetime = 20f;   // 막사: 호위병이 싸우는 시간 (초)
        [SerializeField, Min(1f)] private float unitRange = 6f;       // 막사: 호위병 공격 거리 (m)

        [SerializeField] private List<EWagonPartKind> spellTargets = new List<EWagonPartKind>();   // 마법: 걸 수 있는 종류, 비우면 판자 말고 전부
        [SerializeField] private double bonusScale;                  // 마법: 대상의 이웃 보너스에 더할 배율 (0.5 = ×1.5)

        [SerializeField] private GameObject modelPrefab;   // 3D 모형, 비우면 종류별 임시 도형

        public EFaction Faction => faction;
        public Sprite Icon => icon;
        public Color Color => color;
        public EWagonPartKind Kind => kind;
        public IReadOnlyList<EquipmentStat> Stats => stats;
        public IReadOnlyList<NeighborBonus> NeighborBonuses => neighborBonuses;
        public IReadOnlyList<PartBranch> Branches => branches;
        public BasicAttackSkillData TurretAttack => turretAttack;
        public CooldownSkillData TurretSkill => turretSkill;
        public float TurretRange => turretRange;
        public BasicAttackSkillData CastleAttack => castleAttack;
        public BasicAttackSkillData UnitAttack => unitAttack;
        public float UnitCooldown => unitCooldown;
        public float UnitLifetime => unitLifetime;
        public float UnitRange => unitRange;
        public IReadOnlyList<EWagonPartKind> SpellTargets => spellTargets;
        public double BonusScale => bonusScale;
        public GameObject ModelPrefab => modelPrefab;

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

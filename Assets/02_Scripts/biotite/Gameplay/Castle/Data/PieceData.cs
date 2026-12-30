using System;
using System.Collections.Generic;
using Items;
using RunSystem;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 성 기물, 출신 종족·종류·태그·격자 모양·스탯·패시브·능력을 가진다 (포탑·막사는 하위 기물이 종류별 값을 더 가진다)
    [CreateAssetMenu(fileName = "NewPiece", menuName = "Castle/Piece")]
    public class PieceData : ItemData
    {
        private const int ROTATION_COUNT = 4;

        [SerializeField, TextArea] private string flavor;   // 카드에 보일 재미있는 소개 한 줄
        [SerializeField] private EFaction faction;
        [SerializeField] private Sprite icon;
        [SerializeField] private Sprite blockIcon;   // 바닥이 격자에 맞고 높이가 한 칸 위로 솟는 앞면 그림, 모형이 없으면 빈다
        [SerializeField] private Color color = Color.gray;   // 조립 창 칸 색·임시 모형 색
        [SerializeField] private EPieceKind kind;
        [SerializeField] private List<EPieceTag> tags = new List<EPieceTag>();   // 역할 태그
        [SerializeField] private List<Vector2Int> shape = new List<Vector2Int> { Vector2Int.zero };   // 차지하는 칸 (왼쪽 위 기준, y는 뒤쪽)
        [SerializeField] private List<Vector2Int> stars = new List<Vector2Int>();   // 별 칸 (모양과 같은 기준, 모양 밖이면 음수도 된다)
        private Vector2Int[][] rotatedCells;    // 회전 단계별 칸, 처음 쓸 때 만든다
        private Vector2Int[][] rotatedStars;    // 회전 단계별 별 칸
        private Vector2Int[][] mirroredStars;   // 좌우로 뒤집어 놓았을 때의 회전 단계별 별 칸

        [SerializeField, Min(0f)] private float hp = 20f;   // 기물 체력, 성 체력은 놓인 기물의 합이다 (판자는 쓰지 않음)

        [SerializeField] private List<StatModifier> stats = new List<StatModifier>();             // 성에 거는 스탯 (포탑은 포탑 자신에, 막사는 UnitData에 적는다)
        [SerializeField] private List<PassiveAbility> passives = new List<PassiveAbility>();   // 늘 걸려 있는 패시브
        [SerializeField] private List<TriggerAbility> abilities = new List<TriggerAbility>();   // 대결 중 조건이 맞으면 발동하는 능력

        [SerializeField, Min(0f)] private float roundGold;   // 놓아 두면 매 판 얻는 골드
        [SerializeField, Min(1)] private int goldEvery = 1;  // 골드를 몇 판마다 주는지
        [SerializeField] private bool isGoldOnWin;   // 이긴 대결에서만 골드를 주는지

        [SerializeField] private bool isShopExcluded;   // 상점에 나오지 않는지 (합체·변신·추가 기물)

        [SerializeField] private List<GameObject> levelModels = new List<GameObject>();   // 3D 모형 (첫 칸만 씀, 레벨 시절 이름 유지), 비우면 종류별 임시 도형

        public string Flavor => flavor;
        public EFaction Faction => faction;
        public Sprite Icon => icon;
        public Sprite BlockIcon => blockIcon;
        public Color Color => color;
        public EPieceKind Kind => kind;
        public bool IsPlank => kind == EPieceKind.Plank;   // 바닥을 넓히는 판자인지
        public IReadOnlyList<EPieceTag> Tags => tags;
        public float Hp => hp;
        public IReadOnlyList<StatModifier> Stats => stats;
        public IReadOnlyList<PassiveAbility> Passives => passives;
        public IReadOnlyList<TriggerAbility> Abilities => abilities;
        public virtual IEnumerable<PassiveAbility> AllPassives => passives;     // 대결에서 쓰는 패시브, 막사는 병사 스킬까지
        public virtual IEnumerable<TriggerAbility> AllAbilities => abilities;   // 대결에서 쓰는 능력, 막사는 병사 스킬까지
        public float RoundGold => roundGold;
        public bool IsGoldOnWin => isGoldOnWin;
        public int GoldEvery => Mathf.Max(1, goldEvery);
        public bool IsShopExcluded => isShopExcluded;
        public virtual StatBlock BodyStats => new StatBlock();   // 기물 몸의 기본 스탯, 빠진 스탯은 공용 기본값
        public virtual bool IsTower => false;   // 종족이 갖고 시작하는 타워인지

        /// <summary>대결 중 기물이 직접 할 행동을 만든다.</summary>
        /// <param name="body">기물의 몸</param>
        /// <param name="owner">기물을 실은 성</param>
        /// <returns>행동, 없으면 null</returns>
        public virtual IPartAction CreateAction(PartBody body, CastleController owner)
        {
            return null;
        }

        /// <summary>놓은 뒤 지난 판 수를 세야 하는 기물인지 확인한다 (판마다 쌓이는 효과나 몇 판마다 주는 골드).</summary>
        /// <returns>세야 하는지</returns>
        public bool CountsRounds()
        {
            if (GoldEvery > 1) return true;   // 몇 판마다 골드를 주는지 세어야 한다
            foreach (PassiveAbility passive in AllPassives) if (passive.IsRoundCounted) return true;
            foreach (TriggerAbility ability in AllAbilities) foreach (TriggerEffect effect in ability.Effects) if (effect.IsRoundCounted) return true;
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
            return rotatedCells[WrapRotation(rotation)];
        }

        /// <summary>회전과 좌우 뒤집기를 반영한 별 칸을 돌려준다.</summary>
        /// <param name="rotation">시계 방향 90° 단계 (0~3)</param>
        /// <param name="isMirrored">좌우로 뒤집어 놓았는지</param>
        /// <returns>차지 칸의 왼쪽 위를 0으로 본 별 칸 목록</returns>
        public IReadOnlyList<Vector2Int> GetStars(int rotation, bool isMirrored)
        {
            if (rotatedCells == null) BuildRotations();
            return (isMirrored ? mirroredStars : rotatedStars)[WrapRotation(rotation)];
        }

        /// <summary>회전 단계를 0~3으로 맞춘다.</summary>
        /// <param name="rotation">회전 단계</param>
        /// <returns>0~3</returns>
        private static int WrapRotation(int rotation)
        {
            return ((rotation % ROTATION_COUNT) + ROTATION_COUNT) % ROTATION_COUNT;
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

        /// <summary>겹친 칸을 빼고 왼쪽 위로 붙인 모양과 그 별 칸에서 네 방향 회전을 만든다.</summary>
        private void BuildRotations()
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            if (shape != null) foreach (Vector2Int cell in shape) if (!cells.Contains(cell)) cells.Add(cell);
            if (cells.Count == 0) cells.Add(Vector2Int.zero);
            rotatedCells = new Vector2Int[ROTATION_COUNT][];
            rotatedCells[0] = MoveBy(cells, -FindCorner(cells));
            rotatedStars = new Vector2Int[ROTATION_COUNT][];
            rotatedStars[0] = MoveBy(stars, -FindCorner(cells));
            for (int i = 1; i < ROTATION_COUNT; i++)
            {
                int height = GetSize(i - 1).y;
                rotatedCells[i] = Array.ConvertAll(rotatedCells[i - 1], cell => new Vector2Int(height - 1 - cell.y, cell.x));
                rotatedStars[i] = Array.ConvertAll(rotatedStars[i - 1], star => new Vector2Int(height - 1 - star.y, star.x));
            }
            mirroredStars = new Vector2Int[ROTATION_COUNT][];
            for (int i = 0; i < ROTATION_COUNT; i++)
            {
                int width = GetSize(i).x;
                mirroredStars[i] = Array.ConvertAll(rotatedStars[GetMirroredRotation(i)], star => new Vector2Int(width - 1 - star.x, star.y));
            }
        }

        /// <summary>칸들을 감싸는 네모의 왼쪽 위 칸을 찾는다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <returns>왼쪽 위 칸</returns>
        private static Vector2Int FindCorner(List<Vector2Int> cells)
        {
            Vector2Int corner = cells[0];
            foreach (Vector2Int cell in cells) corner = Vector2Int.Min(corner, cell);
            return corner;
        }

        /// <summary>칸들을 같은 만큼 옮긴다.</summary>
        /// <param name="cells">칸 목록</param>
        /// <param name="offset">옮길 거리</param>
        /// <returns>옮긴 칸</returns>
        private static Vector2Int[] MoveBy(List<Vector2Int> cells, Vector2Int offset)
        {
            Vector2Int[] moved = new Vector2Int[cells.Count];
            for (int i = 0; i < cells.Count; i++) moved[i] = cells[i] + offset;
            return moved;
        }
    }
}

using System.Collections.Generic;
using Combat;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 마차 겉모습, 조립 모델대로 바닥 타일·부품 모형·포탑을 만들고 새로 놓이거나 바뀐 부품에 설치 연출을 걸며, 바퀴를 바닥 끝에 맞추고 흐른 거리만큼 굴리며 차체를 흔든다
    public class RunnerWagon : MonoBehaviour
    {
        public const float CELL_SIZE = 0.7f;   // 격자 한 칸의 3D 크기 (m)
        private const string MODEL_HEAD = "Head";       // 포탑 모형에서 도는 머리 자식 이름
        private const string MODEL_MUZZLE = "Muzzle";   // 머리 아래 포구 자식 이름

        [SerializeField] private Transform body;                        // 흔들릴 차체, 만든 모형은 여기 아래에 둔다
        [SerializeField, Min(0f)] private float swayAngle = 1.2f;       // 좌우로 기우는 최대 각도 (도)
        [SerializeField, Min(0f)] private float bounceHeight = 0.04f;   // 위아래로 튀는 높이 (m)
        [SerializeField, Min(0.1f)] private float bounceLength = 1.5f;  // 한 번 튀는 데 가는 거리 (m)
        private Vector3 bodyBase;

        [SerializeField] private List<Transform> wheels = new List<Transform>();   // 로컬 X축이 바퀴 축인 피벗 (앞 둘·뒤 둘 순서)
        [SerializeField, Min(0.05f)] private float wheelRadius = 0.45f;
        private const float AXLE_THICKNESS = 0.1f;   // 바퀴 축 굵기 (m)
        private static readonly Color axleColor = new Color32(0x5E, 0x3B, 0x1C, 0xFF);   // 팔레트 wood_dark
        private readonly Transform[] axles = new Transform[2];   // 앞·뒤 바퀴 쌍을 잇는 축

        [SerializeField] private float deckTop = 0.6f;   // 바닥 윗면 높이 (m)
        [SerializeField] private GameObject deckModel;      // 바닥 한 칸 복셀 모형, 비우면 나무 상자
        [SerializeField] private GameObject railModel;      // 바깥 테두리 난간 (x 방향 한 칸 길이)
        [SerializeField] private GameObject lanternModel;   // 맨 앞 줄 양 끝 등불
        private static readonly Vector2Int[] railSides = { Vector2Int.left, Vector2Int.right, Vector2Int.up };   // 난간을 놓을 변 (좌·우·뒤, 앞은 시야를 위해 비움)
        private const float RAIL_INSET = 0.5f - 1f / 12f;   // 칸 가운데에서 난간까지 거리 (칸)
        private const float LANTERN_INSET = 0.3f;           // 칸 가운데에서 등불까지 앞·옆 거리 (칸)

        [SerializeField] private Material woodMaterial;
        [SerializeField] private Material metalMaterial;
        [SerializeField] private Material glowMaterial;
        [SerializeField] private RunnerTurret turretPrefab;   // 대상 레이어가 정해진 빈 포탑 (진영마다 다름)
        [SerializeField] private RunnerEscort escortPrefab;   // 대상 레이어가 정해진 빈 병사 (진영마다 다름)
        private Transform generated;   // 조립 모델로 만든 모형의 부모
        private MaterialPropertyBlock block;

        private PartBuildEffect buildEffect;
        private WagonHitEffect hitEffect;
        private readonly Dictionary<PlacedPart, (Vector2Int position, int rotation, int level, SpellCardData enchant)> built = new Dictionary<PlacedPart, (Vector2Int position, int rotation, int level, SpellCardData enchant)>();   // 직전에 만든 부품 상태, 바뀐 부품을 찾는다

        private RunnerTreadmill treadmill;
        private float rolled;                // 지금까지 구른 거리 (m)
        private readonly List<(RunnerTurret turret, PlacedPart part)> turrets = new List<(RunnerTurret turret, PlacedPart part)>();   // 성 포함
        private readonly List<(RunnerBarracks barracks, PlacedPart part)> barracksList = new List<(RunnerBarracks barracks, PlacedPart part)>();
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();
        private bool firing;

        public float Reach { get; private set; }   // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public Transform Body => body;
        public float DeckTop => deckTop;

        /// <summary>연출을 준비하고 배경이 흐른 만큼 구르게 구독한다.</summary>
        /// <param name="road">흐른 거리를 주는 배경</param>
        public void Init(RunnerTreadmill road)
        {
            treadmill = road;
            bodyBase = body.localPosition;
            block = new MaterialPropertyBlock();
            buildEffect = new PartBuildEffect(woodMaterial);
            hitEffect = new WagonHitEffect(body);
            treadmill.OnScrolled += Roll;
        }

        /// <summary>배경 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= Roll;
        }

        /// <summary>조립 모델대로 바닥 타일·부품 모형·포탑을 다시 만들고, 새로 놓이거나 바뀐 부품에 연출을 걸며 바퀴·몸 둘레·충돌 상자를 맞춘다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원, 막사가 병사를 넣고 뺀다</param>
        /// <param name="playEffects">새 부품에 설치 연출을 걸지 (적 마차는 조립된 채 나타난다)</param>
        public void Rebuild(WagonLayout layout, IReadOnlyList<Entity> hostiles, List<Entity> allies, bool playEffects)
        {
            if (generated != null) Destroy(generated.gameObject);
            generated = new GameObject("Generated").transform;
            generated.SetParent(body, false);
            turrets.Clear();
            barracksList.Clear();
            List<Vector2Int> deck = new List<Vector2Int>(layout.Chassis);
            HashSet<Vector2Int> droppedCells = new HashSet<Vector2Int>();
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank) continue;
                bool moved = IsMoved(part);
                foreach (Vector2Int offset in part.Cells)
                {
                    deck.Add(part.Position + offset);
                    if (moved) droppedCells.Add(part.Position + offset);
                }
            }
            Color wood = woodMaterial.GetColor("_BaseColor");
            List<Transform> droppedTiles = new List<Transform>();
            foreach (Vector2Int cell in deck)
            {
                Transform tile = BuildDeckTile(layout, cell, wood);
                if (droppedCells.Contains(cell)) droppedTiles.Add(tile);
            }
            BuildTrim(layout, deck);
            if (playEffects) buildEffect.PlayDrop(droppedTiles);
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank) continue;
                Transform root = BuildPart(layout, part, hostiles, allies);
                if (playEffects) PlayBuildEffect(part, root);
            }
            built.Clear();
            foreach (PlacedPart part in layout.Placed) built[part] = (part.Position, part.Rotation, part.Level, part.Enchant);
            FitWheels(layout, deck);
            FitBody(layout, deck);
            hitEffect.Track(generated);
            SetFiring(firing);
        }

        /// <summary>직전에 없던 부품이거나 자리·회전이 바뀌었는지 확인한다.</summary>
        /// <param name="part">놓인 부품</param>
        /// <returns>새로 놓이거나 옮겨졌는지</returns>
        private bool IsMoved(PlacedPart part)
        {
            return !built.TryGetValue(part, out var before) || before.position != part.Position || before.rotation != part.Rotation;
        }

        /// <summary>새로 놓이거나 옮긴 부품은 솟아오르게, 레벨이 오르거나 마법이 걸린 부품은 튀게 한다.</summary>
        /// <param name="part">놓인 부품</param>
        /// <param name="root">부품 루트</param>
        private void PlayBuildEffect(PlacedPart part, Transform root)
        {
            if (IsMoved(part)) buildEffect.PlayPlace(root, part.Data.Color);
            else if (part.Level > built[part].level) buildEffect.PlayPop(root, Color.yellow, Defines.Resource.Audio.SFX_BUILD);
            else if (part.Enchant != null && part.Enchant != built[part].enchant) buildEffect.PlayPop(root, part.Enchant.Color, Defines.Resource.Audio.SFX_LOOT_MOVE);
        }

        /// <summary>같은 오브젝트의 마차 전투 개체에 몸 둘레를, 충돌 상자에 바닥 크기를 맞춘다 (범위 공격이 맞히게).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="deck">바닥 칸 전부</param>
        private void FitBody(WagonLayout layout, List<Vector2Int> deck)
        {
            if (TryGetComponent(out Wagon entity)) entity.SetBodyRadius(Reach);
            if (!TryGetComponent(out BoxCollider box) || deck.Count == 0) return;
            Bounds bounds = new Bounds(CellToLocal(layout, deck[0], deckTop), Vector3.zero);
            foreach (Vector2Int cell in deck) bounds.Encapsulate(CellToLocal(layout, cell, deckTop));
            box.center = new Vector3(bounds.center.x, deckTop * 0.5f + 0.5f, bounds.center.z);
            box.size = new Vector3(bounds.size.x + CELL_SIZE, deckTop + 1f, bounds.size.z + CELL_SIZE);
        }

        /// <summary>포탑·성·막사에 카드 스탯(성은 마차로 가서 뺀다)·레벨·마법·받은 이웃 보너스를 걸고, 포탑에는 마차의 피해·치명타 성장분을 더한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagonEntity">성장분을 줄 마차 (병사는 마차 공격력을 쓴다)</param>
        public void ConfigureTurrets(WagonLayout layout, Wagon wagonEntity)
        {
            foreach ((RunnerTurret turret, PlacedPart part) in turrets)
            {
                if (part.Data.Kind == EWagonPartKind.Castle) bonusBuffer.Clear();
                else layout.GetCardStats(part, bonusBuffer);
                layout.AppendBoostStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                turret.Configure(bonusBuffer, wagonEntity);
            }
            double wagonAttack = wagonEntity.Stats.GetValue(Stats.EStatType.Attack);
            foreach ((RunnerBarracks barracks, PlacedPart part) in barracksList)
            {
                layout.GetCardStats(part, bonusBuffer);
                layout.AppendBoostStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                barracks.Configure(wagonAttack, bonusBuffer);
            }
        }

        /// <summary>포탑·성은 실제로 쏘는 스탯을, 막사는 내보낼 병사의 스탯을 돌려준다 (툴팁용).</summary>
        /// <param name="part">놓인 부품</param>
        /// <returns>전투 스탯, 싸우지 않는 부품이면 null</returns>
        public Stats.StatContainer GetCombatStats(PlacedPart part)
        {
            foreach ((RunnerTurret turret, PlacedPart owner) in turrets) if (owner == part) return turret.Stats;
            foreach ((RunnerBarracks barracks, PlacedPart owner) in barracksList) if (owner == part) return barracks.PreviewUnitStats();
            return null;
        }

        /// <summary>맞은 연출(튀기·번쩍임)을 튼다.</summary>
        public void PlayHit()
        {
            hitEffect.Play();
        }

        /// <summary>모든 포탑이 쏠지, 막사가 병사를 부를지 정한다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFiring(bool on)
        {
            firing = on;
            foreach ((RunnerTurret turret, PlacedPart _) in turrets) turret.SetFiring(on);
            foreach ((RunnerBarracks barracks, PlacedPart _) in barracksList) barracks.SetActive(on);
        }

        /// <summary>간 만큼 바퀴를 굴리고, 구른 거리에 맞춰 차체를 튀기고 기울인다.</summary>
        /// <param name="step">이번 프레임에 간 거리 (m)</param>
        private void Roll(float step)
        {
            rolled += step;
            float spin = step / wheelRadius * Mathf.Rad2Deg;
            foreach (Transform wheel in wheels) wheel.Rotate(Vector3.right, spin, Space.Self);
            float phase = rolled / bounceLength * Mathf.PI;
            body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * bounceHeight);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.5f) * swayAngle);
        }

        /// <summary>부품 하나의 모형을 차지 칸 가운데 루트 아래에 감싸는 크기로 만들고, 포탑이면 시전기까지 붙이며, 레벨만큼 빛 표시를 단다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">놓인 부품</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원</param>
        /// <returns>부품 루트 (바닥 높이, 차지 칸 가운데)</returns>
        private Transform BuildPart(WagonLayout layout, PlacedPart part, IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            Vector2Int size = part.Size;
            Vector2 center = part.Position + new Vector2(size.x - 1, size.y - 1) * 0.5f;
            Transform root = new GameObject(part.Data.name).transform;
            root.SetParent(generated, false);
            root.localPosition = CellToLocal(layout, center, deckTop);
            Vector3 footprint = new Vector3(size.x * CELL_SIZE * 0.9f, 0f, size.y * CELL_SIZE * 0.9f);
            Color color = part.Data.Color;
            GameObject model = part.Data.GetModel(part.Level);
            if (part.Enchant != null) Prim(PrimitiveType.Sphere, root, new Vector3(footprint.x * 0.5f - 0.1f, 0.95f, -footprint.z * 0.5f + 0.1f), Vector3.one * 0.14f, glowMaterial, part.Enchant.Color);
            if (model == null) for (int i = 1; i < part.Level; i++) Box(root, new Vector3(-footprint.x * 0.5f + 0.08f + (i - 1) * 0.14f, 0.05f, -footprint.z * 0.5f + 0.08f), Vector3.one * 0.1f, glowMaterial, Color.yellow);
            if (model != null && part.Data.Kind != EWagonPartKind.Turret && part.Data.Kind != EWagonPartKind.Castle)
            {
                SpawnModel(root, part, model);
                if (part.Data.Kind == EWagonPartKind.Barracks) AddBarracks(root, part, hostiles, allies);
                return root;
            }
            switch (part.Data.Kind)
            {
                case EWagonPartKind.Turret:
                    BuildTurret(root, part, Vector3.zero, footprint, color, hostiles, model);
                    break;
                case EWagonPartKind.Armor:
                    Box(root, Vector3.up * 0.35f, new Vector3(footprint.x, 0.7f, footprint.z), metalMaterial, color);
                    break;
                case EWagonPartKind.Engine:
                    Box(root, Vector3.up * 0.25f, new Vector3(footprint.x, 0.5f, footprint.z), metalMaterial, color);
                    Box(root, Vector3.up * 0.55f, new Vector3(footprint.x * 0.5f, 0.12f, footprint.z * 0.5f), glowMaterial, color);
                    break;
                case EWagonPartKind.Support:
                    Prim(PrimitiveType.Cylinder, root, Vector3.up * 0.3f, new Vector3(0.18f, 0.3f, 0.18f), metalMaterial, color);
                    Prim(PrimitiveType.Sphere, root, Vector3.up * 0.72f, Vector3.one * 0.26f, glowMaterial, color);
                    break;
                case EWagonPartKind.Castle:
                    if (model != null)
                    {
                        BuildTurret(root, part, Vector3.zero, footprint * 0.7f, color, hostiles, model);
                        break;
                    }
                    Box(root, Vector3.up * 0.45f, new Vector3(footprint.x * 0.8f, 0.9f, footprint.z * 0.8f), metalMaterial, color);
                    BuildTurret(root, part, Vector3.up * 0.9f, footprint * 0.7f, color, hostiles, null);
                    break;
                case EWagonPartKind.Barracks:
                    BuildBarracks(root, part, footprint, color, hostiles, allies);
                    break;
                case EWagonPartKind.Rune:
                    Box(root, Vector3.up * 0.4f, new Vector3(footprint.x * 0.55f, 0.8f, 0.16f), metalMaterial, color);
                    Box(root, new Vector3(0f, 0.45f, -0.09f), new Vector3(footprint.x * 0.3f, 0.3f, 0.02f), glowMaterial, color);
                    break;
                default:
                    Box(root, Vector3.up * 0.22f, new Vector3(footprint.x, 0.44f, footprint.z), woodMaterial, color);
                    break;
            }
            return root;
        }

        /// <summary>막사 천막 모형을 만들고 병사를 부르는 막사를 붙인다.</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="part">막사 부품</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">부품 색</param>
        /// <param name="hostiles">병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원</param>
        private void BuildBarracks(Transform root, PlacedPart part, Vector3 footprint, Color color, IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            Box(root, Vector3.up * 0.25f, new Vector3(footprint.x, 0.5f, footprint.z), woodMaterial, color);
            Box(root, Vector3.up * 0.6f, new Vector3(footprint.x * 0.7f, 0.25f, footprint.z * 1.02f), metalMaterial, color);
            AddBarracks(root, part, hostiles, allies);
        }

        /// <summary>병사를 내보내는 막사를 부품 루트에 붙인다.</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="part">막사 부품</param>
        /// <param name="hostiles">병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원</param>
        private void AddBarracks(Transform root, PlacedPart part, IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            RunnerBarracks barracks = new GameObject("Barracks").AddComponent<RunnerBarracks>();
            barracks.transform.SetParent(root, false);
            barracks.Init(part, escortPrefab, hostiles, allies);
            barracksList.Add((barracks, part));
        }

        /// <summary>포탑 받침·도는 머리·포신·수정과 포구를 만들고 포탑 시전기를 붙인다 (성은 성 위에 얹는다).</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="part">포탑 부품</param>
        /// <param name="position">부품 루트 기준 위치</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">부품 색</param>
        /// <param name="hostiles">노릴 상대 진영 전투원</param>
        /// <param name="model">레벨 모형, Head·Muzzle 자식이 있으면 그것을 쓰고 없으면 도형 머리를 만든다</param>
        /// <returns>만든 포탑</returns>
        private RunnerTurret BuildTurret(Transform root, PlacedPart part, Vector3 position, Vector3 footprint, Color color, IReadOnlyList<Entity> hostiles, GameObject model)
        {
            RunnerTurret turret = Instantiate(turretPrefab, root);
            turret.transform.localPosition = position;
            Transform head = model != null ? SpawnModel(turret.transform, part, model).Find(MODEL_HEAD) : null;
            Transform muzzle = head != null ? head.Find(MODEL_MUZZLE) : null;
            if (head == null || muzzle == null) (head, muzzle) = BuildTurretHead(turret.transform, footprint, color);
            turret.Init((TurretCardData)part.Data, hostiles, head, muzzle);
            turrets.Add((turret, part));
            return turret;
        }

        /// <summary>모형이 없을 때 쓸 도형 받침·도는 머리·포신·수정과 포구를 만든다.</summary>
        /// <param name="parent">포탑 오브젝트</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">부품 색</param>
        /// <returns>머리와 포구</returns>
        private (Transform head, Transform muzzle) BuildTurretHead(Transform parent, Vector3 footprint, Color color)
        {
            Prim(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.1f, 0f), new Vector3(footprint.x * 0.8f, 0.1f, footprint.z * 0.8f), metalMaterial, color);
            Transform head = new GameObject("Head").transform;
            head.SetParent(parent, false);
            head.localPosition = new Vector3(0f, 0.35f, 0f);
            Box(head, Vector3.zero, new Vector3(0.3f, 0.22f, 0.3f), metalMaterial, color);
            Box(head, new Vector3(0f, 0f, 0.3f), new Vector3(0.08f, 0.08f, 0.4f), metalMaterial, Color.gray);
            Prim(PrimitiveType.Sphere, head, new Vector3(0f, 0.18f, 0f), Vector3.one * 0.16f, glowMaterial, color);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(head, false);
            muzzle.localPosition = new Vector3(0f, 0f, 0.52f);
            return (head, muzzle);
        }

        /// <summary>바닥 한 칸을 복셀 모형으로, 모형이 없으면 나무 상자로 만든다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="cell">바닥 칸</param>
        /// <param name="wood">나무 상자 색</param>
        /// <returns>만든 바닥</returns>
        private Transform BuildDeckTile(WagonLayout layout, Vector2Int cell, Color wood)
        {
            if (deckModel == null) return Box(generated, CellToLocal(layout, cell, deckTop - 0.075f), new Vector3(CELL_SIZE * 0.98f, 0.15f, CELL_SIZE * 0.98f), woodMaterial, wood);
            float height = deckModel.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
            return SpawnTrim(deckModel, CellToLocal(layout, cell, deckTop - height), 0f);
        }

        /// <summary>바닥 바깥 테두리(앞쪽 변 제외)에 난간을, 맨 앞 줄 양 끝에 등불을 놓는다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="deck">바닥 칸 전부</param>
        private void BuildTrim(WagonLayout layout, List<Vector2Int> deck)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>(deck);
            if (cells.Count == 0) return;
            int frontRow = int.MaxValue;
            foreach (Vector2Int cell in cells) frontRow = Mathf.Min(frontRow, cell.y);
            Vector2Int frontLeft = new Vector2Int(int.MaxValue, frontRow);
            Vector2Int frontRight = new Vector2Int(int.MinValue, frontRow);
            foreach (Vector2Int cell in cells)
            {
                if (cell.y == frontRow)
                {
                    frontLeft.x = Mathf.Min(frontLeft.x, cell.x);
                    frontRight.x = Mathf.Max(frontRight.x, cell.x);
                }
                if (railModel == null) continue;
                foreach (Vector2Int side in railSides)
                {
                    if (cells.Contains(cell + side)) continue;
                    SpawnTrim(railModel, CellToLocal(layout, cell + (Vector2)side * RAIL_INSET, deckTop), side.x != 0 ? 90f : 0f);
                }
            }
            if (lanternModel == null) return;
            SpawnTrim(lanternModel, CellToLocal(layout, frontLeft + new Vector2(-LANTERN_INSET, -LANTERN_INSET), deckTop), 0f);
            SpawnTrim(lanternModel, CellToLocal(layout, frontRight + new Vector2(LANTERN_INSET, -LANTERN_INSET), deckTop), 0f);
        }

        /// <summary>장식 모형 하나를 만든 모형 아래에 놓는다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <param name="position">차체 로컬 위치</param>
        /// <param name="yaw">y축 회전 (도)</param>
        /// <returns>만든 모형</returns>
        private Transform SpawnTrim(GameObject model, Vector3 position, float yaw)
        {
            Transform instance = Instantiate(model, generated).transform;
            instance.localPosition = position;
            instance.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return instance;
        }

        /// <summary>레벨 모형을 부품 회전에 맞춰 만든다.</summary>
        /// <param name="parent">부모</param>
        /// <param name="part">놓인 부품</param>
        /// <param name="model">모형 프리팹</param>
        /// <returns>만든 모형</returns>
        private Transform SpawnModel(Transform parent, PlacedPart part, GameObject model)
        {
            Transform instance = Instantiate(model, parent).transform;
            instance.localPosition = Vector3.zero;
            instance.localRotation = Quaternion.Euler(0f, 90f * part.Rotation, 0f);
            return instance;
        }

        /// <summary>앞 바퀴 둘을 바닥 맨 앞, 뒤 바퀴 둘을 맨 뒤, 좌우는 바닥 가장 바깥에 두고 닿는 거리를 구한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="deck">바닥 칸 전부</param>
        private void FitWheels(WagonLayout layout, List<Vector2Int> deck)
        {
            float front = float.MinValue, back = float.MaxValue, side = 0f, reach = 0f;
            foreach (Vector2Int cell in deck)
            {
                Vector3 local = CellToLocal(layout, cell, 0f);
                front = Mathf.Max(front, local.z);
                back = Mathf.Min(back, local.z);
                side = Mathf.Max(side, Mathf.Abs(local.x));
                reach = Mathf.Max(reach, new Vector2(local.x, local.z).magnitude);
            }
            Reach = reach + CELL_SIZE * 0.5f;
            float x = side + CELL_SIZE * 0.5f + 0.08f;
            float[] zs = { front - CELL_SIZE * 0.3f, front - CELL_SIZE * 0.3f, back + CELL_SIZE * 0.3f, back + CELL_SIZE * 0.3f };
            for (int i = 0; i < wheels.Count && i < zs.Length; i++)
            {
                wheels[i].localPosition = new Vector3(i % 2 == 0 ? -x : x, wheelRadius, zs[i]);
            }
            for (int pair = 0; pair < axles.Length && pair * 2 + 1 < wheels.Count; pair++)
                FitAxle(pair, wheels[pair * 2].localPosition, wheels[pair * 2 + 1].localPosition);
        }

        /// <summary>바퀴 한 쌍 사이에 축을 놓는다 (바닥 안은 가려지고 벌어진 곳만 보인다).</summary>
        /// <param name="pair">앞 0, 뒤 1</param>
        /// <param name="left">왼쪽 바퀴 위치</param>
        /// <param name="right">오른쪽 바퀴 위치</param>
        private void FitAxle(int pair, Vector3 left, Vector3 right)
        {
            if (axles[pair] == null) axles[pair] = Box(transform, Vector3.zero, Vector3.one, woodMaterial, axleColor);
            axles[pair].localPosition = (left + right) * 0.5f;
            axles[pair].localScale = new Vector3(right.x - left.x, AXLE_THICKNESS, AXLE_THICKNESS);
        }

        /// <summary>격자 칸(소수 가능)을 마부 자리 기준 차체 로컬 위치로 바꾼다 (y가 작을수록 앞).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="height">높이 (m)</param>
        /// <returns>차체 로컬 위치</returns>
        public static Vector3 CellToLocal(WagonLayout layout, Vector2 cell, float height)
        {
            return new Vector3((cell.x - layout.DriverCell.x) * CELL_SIZE, height, -(cell.y - layout.DriverCell.y) * CELL_SIZE);
        }

        /// <summary>차체 로컬 위치를 격자 칸(소수, 정수가 칸 가운데)으로 바꾼다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="local">차체 로컬 위치</param>
        /// <returns>격자 칸 (소수)</returns>
        public static Vector2 LocalToCell(WagonLayout layout, Vector3 local)
        {
            return new Vector2(local.x / CELL_SIZE + layout.DriverCell.x, -local.z / CELL_SIZE + layout.DriverCell.y);
        }

        /// <summary>충돌체 없는 상자를 만든다.</summary>
        /// <param name="parent">부모</param>
        /// <param name="position">로컬 위치</param>
        /// <param name="scale">크기</param>
        /// <param name="material">재질</param>
        /// <param name="color">칠할 색</param>
        /// <returns>만든 상자</returns>
        private Transform Box(Transform parent, Vector3 position, Vector3 scale, Material material, Color color)
        {
            return Prim(PrimitiveType.Cube, parent, position, scale, material, color);
        }

        /// <summary>충돌체 없는 기본 도형을 만들고 색을 칠한다.</summary>
        /// <param name="type">도형 종류</param>
        /// <param name="parent">부모</param>
        /// <param name="position">로컬 위치</param>
        /// <param name="scale">크기</param>
        /// <param name="material">재질</param>
        /// <param name="color">칠할 색</param>
        /// <returns>만든 도형</returns>
        private Transform Prim(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
            return go.transform;
        }
    }
}

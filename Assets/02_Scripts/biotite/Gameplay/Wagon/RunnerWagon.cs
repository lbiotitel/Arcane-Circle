using System.Collections.Generic;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 마차 겉모습, 조립 모델대로 바닥 타일·부품 모형·포탑을 만들고 새로 놓이거나 바뀐 부품에 설치 연출을 걸며, 바퀴를 바닥 끝에 맞추고 흐른 거리만큼 굴리며 차체를 흔든다
    public class RunnerWagon : MonoBehaviour
    {
        public const float CELL_SIZE = 0.7f;   // 격자 한 칸의 3D 크기 (m)

        [SerializeField] private Transform body;                        // 흔들릴 차체, 만든 모형은 여기 아래에 둔다
        [SerializeField, Min(0f)] private float swayAngle = 1.2f;       // 좌우로 기우는 최대 각도 (도)
        [SerializeField, Min(0f)] private float bounceHeight = 0.04f;   // 위아래로 튀는 높이 (m)
        [SerializeField, Min(0.1f)] private float bounceLength = 1.5f;  // 한 번 튀는 데 가는 거리 (m)
        private Vector3 bodyBase;

        [SerializeField] private List<Transform> wheels = new List<Transform>();   // 로컬 X축이 바퀴 축인 피벗 (앞 둘·뒤 둘 순서)
        [SerializeField, Min(0.05f)] private float wheelRadius = 0.45f;

        [SerializeField] private float deckTop = 0.6f;   // 바닥 윗면 높이 (m)
        [SerializeField] private Material woodMaterial;
        [SerializeField] private Material metalMaterial;
        [SerializeField] private Material glowMaterial;
        [SerializeField] private RunnerTurret turretPrefab;   // 대상 레이어가 정해진 빈 포탑
        [SerializeField] private RunnerEscort escortPrefab;   // 대상 레이어가 정해진 빈 호위병
        private Transform generated;   // 조립 모델로 만든 모형의 부모
        private MaterialPropertyBlock block;

        private PartBuildEffect buildEffect;
        private readonly Dictionary<PlacedPart, (Vector2Int position, int rotation, int level, SpellCardData enchant)> built = new Dictionary<PlacedPart, (Vector2Int position, int rotation, int level, SpellCardData enchant)>();   // 직전에 만든 부품 상태, 바뀐 부품을 찾는다

        private RunnerTreadmill treadmill;
        private readonly List<(RunnerTurret turret, PlacedPart part)> turrets = new List<(RunnerTurret turret, PlacedPart part)>();   // 성 포함
        private RunnerTurret castle;   // 마부 자리 성 포탑, 없으면 null
        private readonly List<(RunnerBarracks barracks, PlacedPart part)> barracksList = new List<(RunnerBarracks barracks, PlacedPart part)>();
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();
        private Transform[] guardPoints;   // 호위병이 지킬 마차 앞 양옆 자리
        private bool firing;

        public float Reach { get; private set; }   // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public Transform Body => body;
        public float DeckTop => deckTop;

        /// <summary>배경을 받아 구독한다.</summary>
        /// <param name="road">흐른 거리를 주는 배경</param>
        public void Init(RunnerTreadmill road)
        {
            treadmill = road;
            bodyBase = body.localPosition;
            block = new MaterialPropertyBlock();
            buildEffect = new PartBuildEffect(woodMaterial);
            treadmill.OnScrolled += HandleScrolled;
        }

        /// <summary>배경 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= HandleScrolled;
        }

        /// <summary>조립 모델대로 바닥 타일·부품 모형·포탑을 다시 만들고, 새로 놓이거나 바뀐 부품에 연출을 걸며 바퀴와 닿는 거리를 맞춘다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="enemies">포탑이 노릴 적 목록</param>
        public void Rebuild(WagonLayout layout, IReadOnlyList<RunnerEnemy> enemies)
        {
            if (generated != null) Destroy(generated.gameObject);
            generated = new GameObject("Generated").transform;
            generated.SetParent(body, false);
            turrets.Clear();
            castle = null;
            barracksList.Clear();
            guardPoints = new[] { new GameObject("GuardLeft").transform, new GameObject("GuardRight").transform };
            foreach (Transform point in guardPoints) point.SetParent(generated, false);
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
                Transform tile = Box(generated, CellToLocal(layout, cell, deckTop - 0.075f), new Vector3(CELL_SIZE * 0.98f, 0.15f, CELL_SIZE * 0.98f), woodMaterial, wood);
                if (droppedCells.Contains(cell)) droppedTiles.Add(tile);
            }
            buildEffect.PlayDrop(droppedTiles);
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank) PlayBuildEffect(part, BuildPart(layout, part, enemies));
            }
            built.Clear();
            foreach (PlacedPart part in layout.Placed) built[part] = (part.Position, part.Rotation, part.Level, part.Enchant);
            FitWheels(layout, deck);
            PlaceGuardPoints();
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
            else if (part.Level > built[part].level) buildEffect.PlayPop(root, Color.yellow);
            else if (part.Enchant != null && part.Enchant != built[part].enchant) buildEffect.PlayPop(root, part.Enchant.Color);
        }

        /// <summary>호위병 자리를 마차 크기에 맞춰 앞 양옆 땅 위에 둔다.</summary>
        private void PlaceGuardPoints()
        {
            float side = Reach * 0.8f + 1.2f;
            float ahead = Reach * 0.5f + 2f;
            guardPoints[0].position = transform.position + transform.rotation * new Vector3(-side, 0f, ahead);
            guardPoints[1].position = transform.position + transform.rotation * new Vector3(side, 0f, ahead);
            foreach (Transform point in guardPoints) point.rotation = transform.rotation;
        }

        /// <summary>포탑·성·막사에 카드 스탯(성은 마차로 가서 뺀다)·레벨·마법·받은 이웃 보너스·부품 강화를 걸고, 포탑에는 마차의 피해·치명타 성장분을 더한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="upgrades">부품 강화</param>
        /// <param name="wagonEntity">성장분을 줄 마차 (호위병은 마차 공격력을 쓴다)</param>
        public void ConfigureTurrets(WagonLayout layout, PartUpgrades upgrades, Wagon wagonEntity)
        {
            foreach ((RunnerTurret turret, PlacedPart part) in turrets)
            {
                if (part.Data.Kind == EWagonPartKind.Castle) bonusBuffer.Clear();
                else layout.GetCardStats(part, bonusBuffer);
                layout.AppendBoostStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                upgrades.AppendStats(part.Data, bonusBuffer);
                turret.Configure(bonusBuffer, wagonEntity);
            }
            double wagonAttack = wagonEntity.Stats.GetValue(Stats.EStatType.Attack);
            foreach ((RunnerBarracks barracks, PlacedPart part) in barracksList)
            {
                layout.GetCardStats(part, bonusBuffer);
                layout.AppendBoostStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                upgrades.AppendStats(part.Data, bonusBuffer);
                barracks.Configure(wagonAttack, bonusBuffer);
            }
        }

        /// <summary>성 조준점을 정한다.</summary>
        /// <param name="point">노릴 곳, null이면 자동</param>
        public void AimCastle(Vector3? point)
        {
            if (castle != null) castle.SetAim(point);
        }

        /// <summary>모든 포탑이 쏠지, 막사가 호위병을 부를지 정한다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFiring(bool on)
        {
            firing = on;
            foreach ((RunnerTurret turret, PlacedPart _) in turrets) turret.SetFiring(on);
            foreach ((RunnerBarracks barracks, PlacedPart _) in barracksList) barracks.SetActive(on);
        }

        /// <summary>흐른 만큼 바퀴를 굴리고, 간 거리에 맞춰 차체를 튀기고 기울인다.</summary>
        /// <param name="step">이번 프레임에 흐른 거리 (m)</param>
        private void HandleScrolled(float step)
        {
            float spin = step / wheelRadius * Mathf.Rad2Deg;
            foreach (Transform wheel in wheels) wheel.Rotate(Vector3.right, spin, Space.Self);
            float phase = treadmill.Distance / bounceLength * Mathf.PI;
            body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * bounceHeight);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.5f) * swayAngle);
        }

        /// <summary>부품 하나의 모형을 차지 칸 가운데 루트 아래에 감싸는 크기로 만들고, 포탑이면 시전기까지 붙이며, 레벨만큼 빛 표시를 단다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">놓인 부품</param>
        /// <param name="enemies">포탑이 노릴 적 목록</param>
        /// <returns>부품 루트 (바닥 높이, 차지 칸 가운데)</returns>
        private Transform BuildPart(WagonLayout layout, PlacedPart part, IReadOnlyList<RunnerEnemy> enemies)
        {
            Vector2Int size = part.Size;
            Vector2 center = part.Position + new Vector2(size.x - 1, size.y - 1) * 0.5f;
            Transform root = new GameObject(part.Data.name).transform;
            root.SetParent(generated, false);
            root.localPosition = CellToLocal(layout, center, deckTop);
            Vector3 footprint = new Vector3(size.x * CELL_SIZE * 0.9f, 0f, size.y * CELL_SIZE * 0.9f);
            Color color = part.Data.Color;
            if (part.Enchant != null) Prim(PrimitiveType.Sphere, root, new Vector3(footprint.x * 0.5f - 0.1f, 0.95f, -footprint.z * 0.5f + 0.1f), Vector3.one * 0.14f, glowMaterial, part.Enchant.Color);
            for (int i = 1; i < part.Level; i++) Box(root, new Vector3(-footprint.x * 0.5f + 0.08f + (i - 1) * 0.14f, 0.05f, -footprint.z * 0.5f + 0.08f), Vector3.one * 0.1f, glowMaterial, Color.yellow);
            if (part.Data.ModelPrefab != null && part.Data.Kind != EWagonPartKind.Turret && part.Data.Kind != EWagonPartKind.Castle)
            {
                Instantiate(part.Data.ModelPrefab, root).transform.localPosition = Vector3.zero;
                return root;
            }
            switch (part.Data.Kind)
            {
                case EWagonPartKind.Turret:
                    BuildTurret(root, part, Vector3.zero, footprint, color, enemies);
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
                    if (part.Data.ModelPrefab != null) Instantiate(part.Data.ModelPrefab, root).transform.localPosition = Vector3.zero;
                    else Box(root, Vector3.up * 0.45f, new Vector3(footprint.x * 0.8f, 0.9f, footprint.z * 0.8f), metalMaterial, color);
                    castle = BuildTurret(root, part, Vector3.up * 0.9f, footprint * 0.7f, color, enemies);
                    break;
                case EWagonPartKind.Barracks:
                    BuildBarracks(root, part, footprint, color, enemies);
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

        /// <summary>막사 천막 모형을 만들고 호위병을 부르는 막사를 붙인다.</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="part">막사 부품</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">부품 색</param>
        /// <param name="enemies">호위병이 노릴 적 목록</param>
        private void BuildBarracks(Transform root, PlacedPart part, Vector3 footprint, Color color, IReadOnlyList<RunnerEnemy> enemies)
        {
            Box(root, Vector3.up * 0.25f, new Vector3(footprint.x, 0.5f, footprint.z), woodMaterial, color);
            Box(root, Vector3.up * 0.6f, new Vector3(footprint.x * 0.7f, 0.25f, footprint.z * 1.02f), metalMaterial, color);
            RunnerBarracks barracks = new GameObject("Barracks").AddComponent<RunnerBarracks>();
            barracks.transform.SetParent(root, false);
            barracks.Init(part, escortPrefab, enemies, guardPoints);
            barracksList.Add((barracks, part));
        }

        /// <summary>포탑 받침·도는 머리·포신·수정과 포구를 만들고 포탑 시전기를 붙인다 (성은 성 위에 얹는다).</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="part">포탑 부품</param>
        /// <param name="position">부품 루트 기준 위치</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">부품 색</param>
        /// <param name="enemies">노릴 적 목록</param>
        /// <returns>만든 포탑</returns>
        private RunnerTurret BuildTurret(Transform root, PlacedPart part, Vector3 position, Vector3 footprint, Color color, IReadOnlyList<RunnerEnemy> enemies)
        {
            RunnerTurret turret = Instantiate(turretPrefab, root);
            turret.transform.localPosition = position;
            Prim(PrimitiveType.Cylinder, turret.transform, new Vector3(0f, 0.1f, 0f), new Vector3(footprint.x * 0.8f, 0.1f, footprint.z * 0.8f), metalMaterial, color);
            Transform head = new GameObject("Head").transform;
            head.SetParent(turret.transform, false);
            head.localPosition = new Vector3(0f, 0.35f, 0f);
            Box(head, Vector3.zero, new Vector3(0.3f, 0.22f, 0.3f), metalMaterial, color);
            Box(head, new Vector3(0f, 0f, 0.3f), new Vector3(0.08f, 0.08f, 0.4f), metalMaterial, Color.gray);
            Prim(PrimitiveType.Sphere, head, new Vector3(0f, 0.18f, 0f), Vector3.one * 0.16f, glowMaterial, color);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(head, false);
            muzzle.localPosition = new Vector3(0f, 0f, 0.52f);
            turret.Init((TurretCardData)part.Data, enemies, head, muzzle);
            turrets.Add((turret, part));
            return turret;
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

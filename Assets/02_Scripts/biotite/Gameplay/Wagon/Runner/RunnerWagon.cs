using System;
using System.Collections.Generic;
using Combat;
using DG.Tweening;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 마차 겉모습, 조립 모델대로 바닥 타일·기물 모형·포탑을 만들고 새로 놓이거나 바뀐 기물에 설치 연출을 걸며, 바퀴나 이동 요새의 다리·큰 바퀴를 바닥 끝에 맞추고 흐른 거리만큼 움직이며 차체를 흔든다
    public class RunnerWagon : MonoBehaviour
    {
        public const float CELL_SIZE = 0.7f;   // 격자 한 칸의 3D 크기 (m)
        private const string MODEL_HEAD = "Head";       // 포탑 모형에서 도는 머리 자식 이름
        private const string MODEL_MUZZLE = "Muzzle";   // 머리 아래 포구 자식 이름
        private const float PIECE_GAP_SCALE = 0.9f;     // 기물 사이에 틈이 보이게 줄이는 모형 배율 (판자는 그대로)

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

        private FortressData fortress;   // 종족의 이동 요새, 없으면 바퀴 마차
        private FortressDrive drive;     // 지금 만든 다리나 큰 바퀴, 바퀴 마차면 null

        private const float SIT_TIME = 0.6f;          // 앉거나 일어서는 시간 (초)
        private const float SIT_CLEARANCE = 0.03f;    // 앉았을 때 몸통과 땅 사이 틈 (m)
        private const float STEADY_TIME = 0.4f;       // 몸통이 흔들리거나 멈추기까지 시간 (초)
        private float sitDepth;    // 앉을 때 내려가는 높이 (m)
        private float seat;        // 앉은 정도 (0~1)
        private bool seated;       // 앉으려는지
        private bool steady;       // 걸어도 몸통을 흔들지 않을지 (배치 중)
        private float sway = 1f;   // 흔들리는 정도 (0~1)
        private FortressGate gate;   // 지상군이 나오는 상대 쪽 옆문
        public bool IsSettled => seated ? seat >= 1f && (gate == null || gate.IsOpen) : seat <= 0f;   // 다 앉아 문을 열었거나 다 일어섰는지

        private const float GATE_WIDTH = 0.8f;        // 문 폭 (m)
        private const float GATE_HEIGHT = 0.8f;       // 문 높이 (m)
        private const float GATE_MIN_WIDTH = 0.45f;   // 어깨 사이가 이보다 좁으면 어깨 밑으로 낸다 (m)
        private const float GATE_RAMP = 0.3f;         // 발판이 어깨·바퀴 바깥으로 더 나오는 길이 (m)
        private const float GATE_POST = 0.1f;         // 문틀 굵기 (m)
        private static readonly Color gateHole = new Color(0.04f, 0.03f, 0.05f);
        private static readonly Color gateIron = new Color(0.35f, 0.36f, 0.42f);

        [SerializeField] private float deckTop = 0.6f;   // 바퀴 마차의 바닥 윗면 높이 (m)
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

        [SerializeField] private GameObject smokePrefab;       // 부서진 기물에서 피어오를 연기
        [SerializeField] private GameObject explosionPrefab;   // 기물이 부서지는 순간 터질 폭발
        private const float SCORCHED = 0.45f;              // 거의 부서진 기물의 밝기
        private const float BROKEN = 0.2f;                 // 부서진 기물의 밝기
        private PartBreakEffect breakEffect;

        [SerializeField] private ParticleSystem hitSparkPrefab;   // 맞은 기물의 겉면에서 튀는 불꽃
        private ParticleSystem hitSpark;

        [SerializeField] private Sprite shieldIcon;   // 보호막·무적인 기물 머리 위에 띄울 그림

        private PartBuildEffect buildEffect;
        private WagonHitEffect hitEffect;
        private readonly Dictionary<PlacedPart, (Vector2Int position, int rotation)> built = new Dictionary<PlacedPart, (Vector2Int position, int rotation)>();   // 직전에 만든 기물 상태, 바뀐 기물을 찾는다

        private readonly List<RunnerPart> bodies = new List<RunnerPart>();   // 판자를 뺀 기물마다 하나, 체력과 판정을 가진다
        private Wagon entity;         // 같은 오브젝트의 전투 개체
        public Wagon WagonEntity => entity;
        private WagonLayout layout;   // 지금 모형의 조립 모델
        public WagonLayout Layout => layout;

        private RunnerTreadmill treadmill;
        private float rolled;                // 지금까지 구른 거리 (m)
        private float bounce;                // 가면서 튀어 오른 높이 (m)
        private float tilt;                  // 가면서 기운 각도 (도)
        private readonly List<(RunnerTurret turret, PlacedPart part)> turrets = new List<(RunnerTurret turret, PlacedPart part)>();
        private readonly List<(RunnerBarracks barracks, PlacedPart part)> barracksList = new List<(RunnerBarracks barracks, PlacedPart part)>();
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();
        private RunnerArmy army;   // 이 마차의 병사 전부
        public RunnerArmy Army => army;
        public IReadOnlyList<RunnerPart> Bodies => bodies;
        private readonly List<Renderer> liftedRenderers = new List<Renderer>();   // 집어 들어 숨긴 기물의 렌더러
        public PartBoosts Boosts { get; } = new PartBoosts();   // 이번 대결에만 마차에 걸린 강화
        private readonly object boostSource = new object();
        private readonly List<EquipmentStat> boostBuffer = new List<EquipmentStat>();
        private bool firing;
        public LayerMask HostileMask => turretPrefab.TargetMask;   // 맞힐 상대 레이어

        private const float TRIGGER_PUNCH = 0.25f;      // 능력이 발동할 때 기물이 튀는 비율
        private const float TRIGGER_DURATION = 0.3f;    // 튀는 시간 (초)

        public event Action<Entity, DamageResult> OnUnitDamaged;          // 이 마차의 병사가 맞음
        public event Action<DuelEvent> OnTriggered;   // 능력이 반응할 사건 (진영은 받는 쪽이 정한다)

        public float Reach { get; private set; }   // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public float ViewReach => Reach + (fortress != null ? fortress.LimbSpan : 0f);   // 다리·큰 바퀴까지 화면에 담을 거리 (m)
        public Transform Body => body;
        public float DeckTop => fortress != null ? fortress.DeckTop : deckTop;   // 바닥 윗면 높이 (m)

        /// <summary>연출을 준비하고 배경이 흐른 거리와 기물이 부서지고 고쳐지는 것을 구독한다.</summary>
        /// <param name="road">흐른 거리를 주는 배경</param>
        public void Init(RunnerTreadmill road)
        {
            treadmill = road;
            bodyBase = body.localPosition;
            block = new MaterialPropertyBlock();
            buildEffect = new PartBuildEffect(woodMaterial);
            hitEffect = new WagonHitEffect(body);
            hitSpark = Instantiate(hitSparkPrefab, transform);
            breakEffect = new PartBreakEffect(smokePrefab, explosionPrefab);
            entity = GetComponent<Wagon>();
            entity.OnPartBroken += HandlePartBroken;
            entity.OnRepaired += HandleRepaired;
            entity.OnDamageShared += HandleDamageShared;
            entity.OnEvaded += HandleEvaded;
            entity.OnDrained += HandleDrained;
            entity.Energy.OnSpent += HandleEnergySpent;
            treadmill.OnScrolled += Roll;
        }

        /// <summary>탈 이동 요새를 정하고 바퀴를 숨기거나 보인다 (다음에 다시 만들 때 모양이 바뀐다).</summary>
        /// <param name="data">종족의 이동 요새, null이면 바퀴 마차</param>
        public void SetFortress(FortressData data)
        {
            fortress = data;
            seated = false;
            seat = 0f;
            foreach (Transform wheel in wheels) wheel.gameObject.SetActive(data == null);
            foreach (Transform axle in axles) if (axle != null) axle.gameObject.SetActive(data == null);
        }

        /// <summary>몸을 내려 문을 열거나, 문을 닫고 일어서기 시작한다.</summary>
        /// <param name="on">앉을지</param>
        public void SetSeated(bool on)
        {
            seated = on;
        }

        /// <summary>걸어도 몸통을 흔들지 않을지 정한다.</summary>
        /// <param name="on">흔들지 않을지</param>
        public void SetSteady(bool on)
        {
            steady = on;
        }

        /// <summary>배경과 전투 개체 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= Roll;
            army?.Clear();
            if (entity == null) return;
            entity.OnPartBroken -= HandlePartBroken;
            entity.OnRepaired -= HandleRepaired;
            entity.OnDamageShared -= HandleDamageShared;
            entity.OnEvaded -= HandleEvaded;
            entity.OnDrained -= HandleDrained;
            entity.Energy.OnSpent -= HandleEnergySpent;
        }

        /// <summary>부서진 기물의 공격·소환을 멈추고 이웃 보너스를 다시 건 뒤 무너뜨리고 알린다.</summary>
        /// <param name="part">부서진 기물</param>
        private void HandlePartBroken(RunnerPart part)
        {
            foreach ((RunnerTurret turret, PlacedPart owner) in turrets) if (owner == part.Part) turret.SetFiring(false);
            foreach ((RunnerBarracks barracks, PlacedPart owner) in barracksList) if (owner == part.Part) barracks.SetActive(false);
            RefreshStats();
            breakEffect.Play(part.transform, part.TargetPoint.position);
            Notify(ETrigger.Broken, part.Part, part.Position, part);
            WagonEntity.MoveStatuses(part);
        }

        /// <summary>무너진 모양과 그을림을 되돌리고 이웃 보너스를 다시 건다.</summary>
        private void HandleRepaired()
        {
            if (layout == null) return;
            breakEffect.Clear();
            RefreshScorch();
            hitEffect.Repaint();
            ConfigureTurrets(layout, entity);
        }

        /// <summary>남은 체력에 맞춰 기물마다 그을린 밝기를 정한다.</summary>
        private void RefreshScorch()
        {
            foreach (RunnerPart part in bodies) hitEffect.SetScorch(part.transform, part.Part.IsBroken ? BROKEN : Mathf.Lerp(SCORCHED, 1f, part.HpRatio));
        }

        /// <summary>조립 모델대로 바닥 타일·기물 모형·포탑을 다시 만들고, 새로 놓이거나 바뀐 기물에 연출을 걸며 바퀴나 다리·몸 둘레·충돌 상자를 맞춘다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원, 막사가 병사를 넣고 뺀다</param>
        /// <param name="playEffects">새 기물에 설치 연출을 걸지 (적 마차는 조립된 채 나타난다)</param>
        public void Rebuild(WagonLayout layout, IReadOnlyList<Entity> hostiles, List<Entity> allies, bool playEffects)
        {
            this.layout = layout;
            breakEffect.Clear();
            if (generated != null) Destroy(generated.gameObject);
            generated = new GameObject("Generated").transform;
            generated.SetParent(body, false);
            turrets.Clear();
            CreateArmy(hostiles, allies);
            barracksList.Clear();
            bodies.Clear();
            List<Vector2Int> deck = new List<Vector2Int>(layout.Chassis);
            Color wood = woodMaterial.GetColor("_BaseColor");
            foreach (Vector2Int cell in layout.Chassis) BuildDeckTile(layout, cell, wood);
            List<Transform> droppedTiles = new List<Transform>();
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank) continue;
                List<Transform> dropped = IsMoved(part) ? droppedTiles : null;
                foreach (Vector2Int offset in part.Cells) deck.Add(part.Position + offset);
                BuildPlank(layout, part, wood, dropped);
            }
            BuildTrim(layout, deck);
            if (playEffects) buildEffect.PlayDrop(droppedTiles);
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank) continue;
                Transform root = BuildPart(layout, part, hostiles);
                RunnerPart partBody = root.gameObject.AddComponent<RunnerPart>();
                partBody.Init(part, entity);
                partBody.OnHpChanged += HandlePartHealed;
                partBody.OnShielded += HandleShielded;
                bodies.Add(partBody);
                PartStatusIcons.Create(partBody, shieldIcon);
                PartStatusVfx.Create(partBody);
                if (playEffects) PlayBuildEffect(part, root);
            }
            built.Clear();
            foreach (PlacedPart part in layout.Placed) built[part] = (part.Position, part.Rotation);
            FitToDeck(layout, deck);
            FitBody(layout, deck);
            entity.SetParts(bodies);
            hitEffect.Track(generated, bodies);
            SetFiring(firing);
        }

        /// <summary>직전에 없던 기물이거나 자리·회전이 바뀌었는지 확인한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>새로 놓이거나 옮겨졌는지</returns>
        private bool IsMoved(PlacedPart part)
        {
            return !built.TryGetValue(part, out var before) || before.position != part.Position || before.rotation != part.Rotation;
        }

        /// <summary>새로 놓이거나 옮긴 기물을 솟아오르게 한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="root">기물 루트</param>
        private void PlayBuildEffect(PlacedPart part, Transform root)
        {
            if (IsMoved(part)) buildEffect.PlayPlace(root, part.Data.Color);
        }

        /// <summary>같은 오브젝트의 마차 전투 개체에 몸 둘레를, 충돌 상자에 바닥 크기를 맞춘다 (차체만 남았을 때 맞는다).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="deck">바닥 칸 전부</param>
        private void FitBody(WagonLayout layout, List<Vector2Int> deck)
        {
            entity.SetBody(Reach, DeckTop);
            if (!TryGetComponent(out BoxCollider box) || deck.Count == 0) return;
            Bounds bounds = new Bounds(CellToLocal(layout, deck[0], DeckTop), Vector3.zero);
            foreach (Vector2Int cell in deck) bounds.Encapsulate(CellToLocal(layout, cell, DeckTop));
            box.center = new Vector3(bounds.center.x, DeckTop * 0.5f + 0.5f, bounds.center.z);
            box.size = new Vector3(bounds.size.x + CELL_SIZE, DeckTop + 1f, bounds.size.z + CELL_SIZE);
        }

        /// <summary>포탑과 나가 있는 병사에 기물 스탯(타워는 마차로 가서 뺀다)·받은 이웃 보너스를 걸고, 포탑에는 마차의 피해·치명타 성장분을 더한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagonEntity">성장분을 줄 마차</param>
        public void ConfigureTurrets(WagonLayout layout, Wagon wagonEntity)
        {
            foreach ((RunnerTurret turret, PlacedPart part) in turrets)
            {
                if (part.Data.IsTower) bonusBuffer.Clear();
                else layout.GetPieceStats(part, bonusBuffer);
                layout.AppendBoostStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                bonusBuffer.RemoveAll(stat => WagonLayout.IsPartStat(stat.Type));
                turret.Configure(bonusBuffer, wagonEntity);
            }
            army?.RefreshStats();
        }

        /// <summary>포탑은 실제로 쏘는 스탯을, 막사는 내보낼 병사의 스탯을 돌려준다 (툴팁용).</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>전투 스탯, 싸우지 않는 기물이면 null</returns>
        public Stats.StatContainer GetCombatStats(PlacedPart part)
        {
            foreach ((RunnerTurret turret, PlacedPart owner) in turrets) if (owner == part) return turret.Stats;
            return part.Data.Kind == EWagonPartKind.Barracks ? army?.PreviewStats(part) : null;
        }

        /// <summary>깎인 기물을 그을리고, 기물이 맞았으면 그 기물만, 아니면 요새만 맞은 연출을 튼다.</summary>
        /// <param name="struck">맞은 기물, 요새가 맞았으면 null</param>
        /// <param name="result">피해 결과</param>
        public void PlayHit(RunnerPart struck, DamageResult result)
        {
            RefreshScorch();
            if (struck == null)
            {
                hitEffect.PlayBody();
                return;
            }
            hitEffect.PlayPart(struck.transform, !result.IsStatus && !struck.Part.IsBroken);
            if (result.IsStatus) return;
            hitSpark.transform.position = result.Attacker is Component striker ? struck.GetHitPoint(striker.transform.position) : struck.TargetPoint.position;
            hitSpark.Play();
        }

        /// <summary>모든 포탑이 쏠지, 막사가 병사를 부를지 정하고 멈추면 병사와 날아가던 투사체를 치운다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFiring(bool on)
        {
            firing = on;
            foreach ((RunnerTurret turret, PlacedPart _) in turrets) turret.SetFiring(on);
            foreach ((RunnerBarracks barracks, PlacedPart _) in barracksList) barracks.SetActive(on);
            if (on) return;
            army?.Clear();
            foreach ((RunnerTurret turret, PlacedPart _) in turrets) turret.Caster?.Stop();
        }

        /// <summary>포탑과 막사가 1초에 쓰는 행동력을 모두 더한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            double use = 0d;
            foreach ((RunnerTurret turret, PlacedPart _) in turrets) use += turret.GetEnergyUse();
            foreach ((RunnerBarracks barracks, PlacedPart _) in barracksList) use += barracks.GetEnergyUse();
            return use;
        }

        public double EnergyRegen => entity.Stats.GetValue(Stats.EStatType.EnergyRegen);   // 요새의 초당 행동력 회복

        /// <summary>강화나 규칙이 바뀐 뒤 기물 체력과 마차·포탑·병사의 스탯을 다시 건다.</summary>
        public void RefreshStats()
        {
            layout.RefreshRules();
            entity.RefreshPartHp();
            entity.Stats.RemoveModifier(boostSource);
            boostBuffer.Clear();
            Boosts.AppendTo(boostBuffer);
            foreach (EquipmentStat stat in boostBuffer) entity.Stats.AddModifier(stat.Type, new Stats.StatModifier(stat.Value, stat.ModType, boostSource));
            entity.Energy.SetMax(entity.Stats.GetValue(Stats.EStatType.MaxEnergy));
            ConfigureTurrets(layout, entity);
        }

        /// <summary>능력이 발동한 기물을 튀긴다 (부서진 기물은 무너진 채 둔다).</summary>
        /// <param name="part">능력을 가진 기물</param>
        public void PlayTrigger(PlacedPart part)
        {
            if (part.IsBroken) return;
            Transform root = FindBody(part).transform;
            root.DOKill(true);
            root.DOPunchScale(Vector3.one * TRIGGER_PUNCH, TRIGGER_DURATION, 6, 0.6f).SetLink(root.gameObject);
        }

        /// <summary>부서진 기물을 되살려 모양을 되돌리고 다시 싸우게 한다.</summary>
        /// <param name="part">되살릴 기물</param>
        /// <param name="ratio">되살아날 체력 비율</param>
        public void Revive(PlacedPart part, double ratio)
        {
            if (!entity.TryRevivePart(part, ratio)) return;
            breakEffect.Restore(FindBody(part).transform);
            RefreshScorch();
            hitEffect.Repaint();
            foreach ((RunnerTurret turret, PlacedPart owner) in turrets) if (owner == part) turret.SetFiring(firing);
            foreach ((RunnerBarracks barracks, PlacedPart owner) in barracksList) if (owner == part) barracks.SetActive(firing);
            RefreshStats();
            PlayTrigger(part);
            Notify(ETrigger.Revived, part, FindBody(part).Position);
        }

        /// <summary>끄느라 집어 든 기물의 모형을 자리에서 숨기고, 먼저 숨긴 것은 되돌린다.</summary>
        /// <param name="part">집어 든 기물, null이면 되돌리기만 한다</param>
        public void SetLifted(PlacedPart part)
        {
            foreach (Renderer hidden in liftedRenderers) if (hidden != null) hidden.enabled = true;
            liftedRenderers.Clear();
            RunnerPart found = part != null ? FindBody(part) : null;
            if (found == null) return;
            foreach (Renderer shown in found.GetComponentsInChildren<Renderer>())
            {
                if (!shown.enabled) continue;
                shown.enabled = false;
                liftedRenderers.Add(shown);
            }
        }

        /// <summary>기물의 몸을 찾는다.</summary>
        /// <param name="part">놓인 기물 (판자 제외)</param>
        /// <returns>기물 몸</returns>
        public RunnerPart FindBody(PlacedPart part)
        {
            return bodies.Find(body => body.Part == part);
        }

        /// <summary>지난 병사를 치우고 새 조립을 따르는 부대를 만든다.</summary>
        /// <param name="hostiles">병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">병사를 넣고 뺄 우리 진영 전투원</param>
        private void CreateArmy(IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            army?.Clear();
            army = new RunnerArmy(escortPrefab, layout, entity, hostiles, allies);
            army.OnUnitDamaged += HandleUnitDamaged;
            army.OnUnitDied += HandleUnitDied;
            army.OnUnitAttacked += HandleFired;
            army.OnUnitSpawned += HandleUnitSpawned;
        }

        /// <summary>일어난 일을 능력이 반응할 사건으로 알린다.</summary>
        /// <param name="trigger">사건 종류</param>
        /// <param name="part">일으킨 기물, 없으면 null</param>
        /// <param name="point">일어난 자리</param>
        /// <param name="target">관련된 병사</param>
        /// <param name="amount">양으로 세는 값</param>
        private void Notify(ETrigger trigger, PlacedPart part, Vector3 point, IStatusTarget target = null, double amount = 1d)
        {
            OnTriggered?.Invoke(new DuelEvent(trigger, default, part, point, target, amount));
        }

        /// <summary>회복한 기물의 그을린 정도를 맞추고 회복한 양을 알린다.</summary>
        /// <param name="part">회복한 기물</param>
        /// <param name="amount">회복한 양</param>
        private void HandlePartHealed(RunnerPart part, double amount)
        {
            RefreshScorch();
            if (amount > 0d) Notify(ETrigger.Restored, part.Part, part.Position, null, amount);
        }

        /// <summary>기물이 효과로 잃은 체력을 알린다.</summary>
        /// <param name="part">잃은 기물</param>
        /// <param name="amount">잃은 양</param>
        private void HandleDrained(RunnerPart part, double amount)
        {
            Notify(ETrigger.Drained, part.Part, part.Position, null, amount);
        }

        /// <summary>기물이 공격을 피했음을 알린다.</summary>
        /// <param name="part">피한 기물</param>
        private void HandleEvaded(RunnerPart part)
        {
            Notify(ETrigger.Evaded, part.Part, part.Position);
        }

        /// <summary>기물이 보호막을 얻었음을 알린다.</summary>
        /// <param name="part">얻은 기물</param>
        /// <param name="amount">얻은 양</param>
        private void HandleShielded(RunnerPart part, double amount)
        {
            Notify(ETrigger.Shielded, part.Part, part.Position, null, amount);
        }

        /// <summary>기물이 피해를 대신 받았음을 알린다.</summary>
        /// <param name="part">대신 받은 기물</param>
        /// <param name="amount">받은 양</param>
        private void HandleDamageShared(RunnerPart part, double amount)
        {
            Notify(ETrigger.DamageShared, part.Part, part.Position, null, amount);
        }

        /// <summary>행동력을 썼음을 알린다.</summary>
        /// <param name="amount">쓴 양</param>
        private void HandleEnergySpent(double amount)
        {
            Notify(ETrigger.EnergySpent, null, entity.Position, null, amount);
        }

        /// <summary>막사가 부대를 불렀음을 알린다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="point">막사 자리</param>
        private void HandleSquadCalled(PlacedPart part, Vector3 point)
        {
            Notify(ETrigger.SquadOut, part, point);
        }

        /// <summary>병사가 나왔음을 알린다.</summary>
        /// <param name="escort">나온 병사</param>
        private void HandleUnitSpawned(RunnerEscort escort)
        {
            Notify(ETrigger.UnitSpawned, escort.Part, escort.Position, escort);
        }

        /// <summary>병사가 쓰러졌음을 알린다.</summary>
        /// <param name="escort">쓰러진 병사</param>
        private void HandleUnitDied(RunnerEscort escort)
        {
            Notify(ETrigger.UnitDied, escort.Part, escort.Position, escort);
        }

        /// <summary>기물이 쏘거나 막사의 병사가 공격했음을 알린다.</summary>
        /// <param name="part">공격한 기물</param>
        /// <param name="point">노린 자리</param>
        private void HandleFired(PlacedPart part, Vector3 point)
        {
            Notify(ETrigger.Fired, part, point);
        }

        /// <summary>간 만큼 바퀴나 이동 요새를 움직이고, 간 거리에 맞춰 차체를 튀기고 기울인다.</summary>
        /// <param name="step">이번 프레임에 간 거리 (m)</param>
        private void Roll(float step)
        {
            rolled += step;
            float spin = step / wheelRadius * Mathf.Rad2Deg;
            foreach (Transform wheel in wheels) wheel.Rotate(Vector3.right, spin, Space.Self);
            if (drive != null) drive.Advance(step);
            float length = fortress != null ? fortress.CycleLength * 0.5f : bounceLength;
            float height = fortress != null ? fortress.BodyBounce : bounceHeight;
            float phase = rolled / length * Mathf.PI;
            bounce = Mathf.Abs(Mathf.Sin(phase)) * height;
            tilt = Mathf.Sin(phase * 0.5f) * swayAngle;
        }

        /// <summary>병사를 정리하고, 앉거나 일어서며 문을 여닫고, 차체를 흔들림과 앉은 높이에 맞춘다.</summary>
        private void Update()
        {
            army?.Tick();
            if (gate != null) gate.SetOpen(seated && seat >= 1f);
            if (seated || gate == null || gate.IsClosed) seat = Mathf.MoveTowards(seat, seated ? 1f : 0f, Time.deltaTime / SIT_TIME);
            sway = Mathf.MoveTowards(sway, steady || seated ? 0f : 1f, Time.deltaTime / STEADY_TIME);
            body.localPosition = bodyBase + Vector3.up * ((bounce + (drive != null ? drive.Lift : 0f)) * sway - sitDepth * Mathf.SmoothStep(0f, 1f, seat));
            body.localRotation = Quaternion.Euler(0f, 0f, tilt * sway);
        }

        /// <summary>기물 하나의 모형을 차지 칸 가운데 루트 아래에 감싸는 크기로 만들고, 포탑이면 시전기까지 붙인다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="hostiles">포탑이 노릴 상대 진영 전투원</param>
        /// <returns>기물 루트 (바닥 높이, 차지 칸 가운데)</returns>
        private Transform BuildPart(WagonLayout layout, PlacedPart part, IReadOnlyList<Entity> hostiles)
        {
            Vector2Int size = part.Size;
            Vector2 center = part.Position + new Vector2(size.x - 1, size.y - 1) * 0.5f;
            Transform root = new GameObject(part.Data.name).transform;
            root.SetParent(generated, false);
            root.localPosition = CellToLocal(layout, center, DeckTop);
            Vector3 footprint = new Vector3(size.x * CELL_SIZE * 0.9f, 0f, size.y * CELL_SIZE * 0.9f);
            Color color = part.Data.Color;
            GameObject model = part.Data.Model;
            if (model != null && part.Data.Kind != EWagonPartKind.Turret)
            {
                SpawnModel(root, part, model);
                if (part.Data.Kind == EWagonPartKind.Barracks) AddBarracks(root, part);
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
                case EWagonPartKind.Barracks:
                    BuildBarracks(root, part, footprint, color);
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
        /// <param name="root">기물 루트</param>
        /// <param name="part">막사 기물</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">기물 색</param>
        private void BuildBarracks(Transform root, PlacedPart part, Vector3 footprint, Color color)
        {
            Box(root, Vector3.up * 0.25f, new Vector3(footprint.x, 0.5f, footprint.z), woodMaterial, color);
            Box(root, Vector3.up * 0.6f, new Vector3(footprint.x * 0.7f, 0.25f, footprint.z * 1.02f), metalMaterial, color);
            AddBarracks(root, part);
        }

        /// <summary>병사를 내보내는 막사를 기물 루트에 붙인다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="part">막사 기물</param>
        private void AddBarracks(Transform root, PlacedPart part)
        {
            RunnerBarracks barracks = new GameObject("Barracks").AddComponent<RunnerBarracks>();
            barracks.transform.SetParent(root, false);
            barracks.Init(part, army, entity);
            barracks.OnSquadCalled += HandleSquadCalled;
            barracksList.Add((barracks, part));
        }

        /// <summary>막사의 병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleUnitDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        /// <summary>포탑 받침·도는 머리·포신·수정과 포구를 만들고 포탑 시전기를 붙인다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="part">포탑 기물</param>
        /// <param name="position">기물 루트 기준 위치</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">기물 색</param>
        /// <param name="hostiles">노릴 상대 진영 전투원</param>
        /// <param name="model">기물 모형, Head·Muzzle 자식이 있으면 그것을 쓰고 없으면 도형 머리를 만든다</param>
        /// <returns>만든 포탑</returns>
        private RunnerTurret BuildTurret(Transform root, PlacedPart part, Vector3 position, Vector3 footprint, Color color, IReadOnlyList<Entity> hostiles, GameObject model)
        {
            RunnerTurret turret = Instantiate(turretPrefab, root);
            turret.transform.localPosition = position;
            Transform head = model != null ? SpawnModel(turret.transform, part, model).Find(MODEL_HEAD) : null;
            Transform muzzle = head != null ? head.Find(MODEL_MUZZLE) : null;
            if (head == null || muzzle == null) (head, muzzle) = BuildTurretHead(turret.transform, footprint, color);
            turret.Init(part, hostiles, head, muzzle);
            turret.OnFired += HandleFired;
            turrets.Add((turret, part));
            return turret;
        }

        /// <summary>모형이 없을 때 쓸 도형 받침·도는 머리·포신·수정과 포구를 만든다.</summary>
        /// <param name="parent">포탑 오브젝트</param>
        /// <param name="footprint">감싸는 크기</param>
        /// <param name="color">기물 색</param>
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
            GameObject model = fortress != null ? fortress.DeckModel : deckModel;
            if (model == null) return Box(generated, CellToLocal(layout, cell, DeckTop - 0.075f), new Vector3(CELL_SIZE * 0.98f, 0.15f, CELL_SIZE * 0.98f), woodMaterial, wood);
            return SpawnTrim(model, CellToLocal(layout, cell, DeckTop - FortressData.HeightOf(model)), 0f);
        }

        /// <summary>판자 모형을 차지 칸 가운데에 회전에 맞춰 깔고, 모형이 없으면 칸마다 기본 바닥을 깐다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">놓인 판자</param>
        /// <param name="wood">기본 바닥 나무 색</param>
        /// <param name="dropped">떨어지는 연출을 걸 목록, 움직이지 않은 판자면 null</param>
        private void BuildPlank(WagonLayout layout, PlacedPart part, Color wood, List<Transform> dropped)
        {
            GameObject model = part.Data.Model;
            if (model == null)
            {
                foreach (Vector2Int offset in part.Cells)
                {
                    Transform tile = BuildDeckTile(layout, part.Position + offset, wood);
                    dropped?.Add(tile);
                }
                return;
            }
            Vector2 center = part.Position + new Vector2(part.Size.x - 1, part.Size.y - 1) * 0.5f;
            Transform plank = SpawnTrim(model, CellToLocal(layout, center, DeckTop - FortressData.HeightOf(model)), 90f * part.Rotation);
            dropped?.Add(plank);
        }

        /// <summary>바닥 바깥 테두리(앞쪽 변 제외)에 난간을, 바퀴 마차면 맨 앞 줄 양 끝에 등불을 놓는다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="deck">바닥 칸 전부</param>
        private void BuildTrim(WagonLayout layout, List<Vector2Int> deck)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>(deck);
            if (cells.Count == 0) return;
            GameObject rail = fortress != null ? fortress.RailModel : railModel;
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
                if (rail == null) continue;
                foreach (Vector2Int side in railSides)
                {
                    if (cells.Contains(cell + side)) continue;
                    SpawnTrim(rail, CellToLocal(layout, cell + (Vector2)side * RAIL_INSET, DeckTop), side.x != 0 ? 90f : 0f);
                }
            }
            if (fortress != null || lanternModel == null) return;
            SpawnTrim(lanternModel, CellToLocal(layout, frontLeft + new Vector2(-LANTERN_INSET, -LANTERN_INSET), DeckTop), 0f);
            SpawnTrim(lanternModel, CellToLocal(layout, frontRight + new Vector2(LANTERN_INSET, -LANTERN_INSET), DeckTop), 0f);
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

        /// <summary>기물 모형을 기물 회전에 맞춰 만든다.</summary>
        /// <param name="parent">부모</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="model">모형 프리팹</param>
        /// <returns>만든 모형</returns>
        private Transform SpawnModel(Transform parent, PlacedPart part, GameObject model)
        {
            Transform instance = Instantiate(model, parent).transform;
            instance.localPosition = Vector3.zero;
            instance.localRotation = Quaternion.Euler(0f, 90f * part.Rotation, 0f);
            if (part.Data.Kind != EWagonPartKind.Plank) instance.localScale *= PIECE_GAP_SCALE;
            return instance;
        }

        /// <summary>바닥 둘레와 닿는 거리를 구해 이동 요새면 몸통과 다리·큰 바퀴를 만들고 아니면 바퀴를 맞춘다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="deck">바닥 칸 전부</param>
        private void FitToDeck(WagonLayout layout, List<Vector2Int> deck)
        {
            float front = float.MinValue, back = float.MaxValue, left = float.MaxValue, right = float.MinValue, reach = 0f;
            foreach (Vector2Int cell in deck)
            {
                Vector3 local = CellToLocal(layout, cell, 0f);
                front = Mathf.Max(front, local.z);
                back = Mathf.Min(back, local.z);
                left = Mathf.Min(left, local.x);
                right = Mathf.Max(right, local.x);
                reach = Mathf.Max(reach, new Vector2(local.x, local.z).magnitude);
            }
            float half = CELL_SIZE * 0.5f;
            Reach = reach + half;
            drive = null;
            gate = null;
            sitDepth = 0f;
            if (fortress != null) BuildFortress(Rect.MinMaxRect(left - half, back - half, right + half, front + half));
            else FitWheels(front, back, Mathf.Max(-left, right));
        }

        /// <summary>기본 차대 아래에 몸통을, 바닥 앞뒤 끝에 장식을, 양옆에 다리나 큰 바퀴를 단다.</summary>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, m)</param>
        private void BuildFortress(Rect deck)
        {
            float bottom = DeckTop - FortressData.HeightOf(fortress.DeckModel) - FortressData.HeightOf(fortress.HullModel);
            SpawnTrim(fortress.HullModel, Vector3.up * bottom, 0f);
            if (fortress.FrontModel != null) SpawnTrim(fortress.FrontModel, new Vector3(deck.center.x, bottom, deck.yMax - FortressData.BoundsOf(fortress.FrontModel).min.z), 0f);
            if (fortress.BackModel != null) SpawnTrim(fortress.BackModel, new Vector3(deck.center.x, bottom, deck.yMin - FortressData.BoundsOf(fortress.BackModel).max.z), 0f);
            GameObject root = new GameObject("Drive");
            root.transform.SetParent(generated, false);
            drive = FortressDrive.Attach(root, fortress);
            drive.Init(fortress, transform, deck, rolled);
            entity.SetGround(Rect.MinMaxRect(deck.xMin - fortress.LimbSpan, deck.yMin, deck.xMax + fortress.LimbSpan, deck.yMax));
            sitDepth = bottom - SIT_CLEARANCE;
            BuildGate(deck, bottom);
            army.Gate = gate;
        }

        /// <summary>상대 쪽 옆면 밑, 어깨 사이 가장 넓은 틈에 문틀·어두운 입구·문짝과 다리 바깥까지 뻗는 발판을 만든다.</summary>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, m)</param>
        /// <param name="bottom">몸통 아래 높이 (m)</param>
        private void BuildGate(Rect deck, float bottom)
        {
            Bounds shoulder = FortressData.BoundsOf(fortress.ShoulderModel);
            float spacing = (deck.height - fortress.ShoulderInset * 2f) / (fortress.Pairs - 1);
            float gap = spacing - shoulder.size.z - GATE_POST * 2f;
            bool under = gap < GATE_MIN_WIDTH;   // 어깨 사이가 좁으면 어깨 밑으로 낮게 낸다
            float width = under ? GATE_WIDTH : Mathf.Min(GATE_WIDTH, gap);
            float height = under ? Mathf.Min(GATE_HEIGHT, fortress.HipHeight - shoulder.extents.y - bottom) : GATE_HEIGHT;
            float side = entity.FrontSide;
            float wall = side * FortressData.BoundsOf(fortress.HullModel).extents.x;
            float edge = side < 0f ? deck.xMin : deck.xMax;
            float z = deck.center.y + (fortress.Pairs % 2 == 0 ? 0f : spacing * 0.5f);
            float length = Mathf.Abs(edge - wall) + (fortress.ThighModel != null ? shoulder.size.x : fortress.LimbSpan) + GATE_RAMP;

            gate = new GameObject("Gate").AddComponent<FortressGate>();
            gate.transform.SetParent(generated, false);
            gate.transform.localPosition = new Vector3(wall, bottom, z);
            gate.transform.localRotation = Quaternion.Euler(0f, 90f * side, 0f);
            Color wood = woodMaterial.GetColor("_BaseColor");
            Box(gate.transform, new Vector3(0f, height * 0.5f, 0.02f), new Vector3(width, height, 0.04f), woodMaterial, gateHole);
            Box(gate.transform, new Vector3(0f, height + GATE_POST * 0.5f, 0.06f), new Vector3(width + GATE_POST * 2f, GATE_POST, 0.14f), metalMaterial, gateIron);
            foreach (float post in new[] { -0.5f, 0.5f }) Box(gate.transform, new Vector3(post * (width + GATE_POST), height * 0.5f, 0.06f), new Vector3(GATE_POST, height, 0.14f), metalMaterial, gateIron);
            Transform door = AddPivot("Door", new Vector3(0f, height, 0.07f));
            Box(door, Vector3.down * (height * 0.5f), new Vector3(width * 0.96f, height, 0.05f), woodMaterial, wood);
            foreach (float strap in new[] { 0.25f, 0.75f }) Box(door, Vector3.down * (height * strap), new Vector3(width * 0.97f, 0.08f, 0.07f), metalMaterial, gateIron);
            Transform ramp = AddPivot("Ramp", Vector3.up * 0.02f);
            Box(ramp, Vector3.forward * (length * 0.5f), new Vector3(width * 0.9f, 0.05f, length), woodMaterial, wood);
            foreach (float strap in new[] { 0.4f, 0.65f, 0.9f }) Box(ramp, Vector3.forward * (length * strap), new Vector3(width * 0.92f, 0.07f, 0.08f), metalMaterial, gateIron);
            gate.Init(door, ramp, length);
        }

        /// <summary>문에서 움직일 부분의 축을 만든다.</summary>
        /// <param name="pivotName">이름</param>
        /// <param name="position">문 기준 위치</param>
        /// <returns>축</returns>
        private Transform AddPivot(string pivotName, Vector3 position)
        {
            Transform pivot = new GameObject(pivotName).transform;
            pivot.SetParent(gate.transform, false);
            pivot.localPosition = position;
            return pivot;
        }

        /// <summary>앞 바퀴 둘을 바닥 맨 앞, 뒤 바퀴 둘을 맨 뒤, 좌우는 바닥 가장 바깥에 둔다.</summary>
        /// <param name="front">맨 앞 칸 위치 (m)</param>
        /// <param name="back">맨 뒤 칸 위치 (m)</param>
        /// <param name="side">가운데에서 가장 먼 옆 칸까지 거리 (m)</param>
        private void FitWheels(float front, float back, float side)
        {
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

        /// <summary>광선이 바닥 평면에 닿는 격자 좌표를 구한다 (내림하면 칸 번호).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="ray">화면에서 쏜 광선</param>
        /// <param name="point">격자 좌표 (소수)</param>
        /// <returns>격자 위인지</returns>
        public bool TryGetCellPoint(WagonLayout layout, Ray ray, out Vector2 point)
        {
            point = default;
            Plane deck = new Plane(body.up, body.TransformPoint(new Vector3(0f, DeckTop, 0f)));
            if (!deck.Raycast(ray, out float enter)) return false;
            point = LocalToCell(layout, body.InverseTransformPoint(ray.GetPoint(enter))) + Vector2.one * 0.5f;
            return point.x >= 0f && point.y >= 0f && point.x < layout.GridSize.x && point.y < layout.GridSize.y;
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

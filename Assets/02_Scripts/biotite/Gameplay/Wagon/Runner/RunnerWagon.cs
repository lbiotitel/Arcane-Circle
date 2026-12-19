using System;
using System.Collections.Generic;
using Combat;
using DG.Tweening;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 마차 겉모습, 조립 모델대로 이동 요새와 기물을 세우고 새로 놓이거나 바뀐 기물에 설치 연출을 걸며, 흐른 거리만큼 움직이며 차체를 흔든다
    public class RunnerWagon : MonoBehaviour
    {
        public const float CELL_SIZE = 0.7f;   // 격자 한 칸의 3D 크기 (m)

        [SerializeField] private Transform body;                        // 흔들릴 차체, 만든 모형은 여기 아래에 둔다
        [SerializeField, Min(0f)] private float swayAngle = 1.2f;       // 좌우로 기우는 최대 각도 (도)
        private Vector3 bodyBase;

        private FortressData fortress;             // 종족의 이동 요새
        private FortressBuilder fortressBuilder;
        private FortressFrame frame;               // 지금 세운 요새, 아직 안 세웠으면 null

        private const float SIT_TIME = 0.6f;          // 앉거나 일어서는 시간 (초)
        private const float STEADY_TIME = 0.4f;       // 몸통이 흔들리거나 멈추기까지 시간 (초)
        private float seat;        // 앉은 정도 (0~1)
        private bool seated;       // 앉으려는지
        private bool steady;       // 걸어도 몸통을 흔들지 않을지 (배치 중)
        private float sway = 1f;   // 흔들리는 정도 (0~1)
        public bool IsSettled => seated ? seat >= 1f && frame.Gate.IsOpen : seat <= 0f;   // 다 앉아 문을 열었거나 다 일어섰는지

        private WagonVisualData visual;   // 요새가 함께 쓰는 연출·병사 프리팹
        private Transform generated;   // 조립 모델로 만든 모형의 부모

        private const float SCORCHED = 0.45f;              // 거의 부서진 기물의 밝기
        private const float BROKEN = 0.2f;                 // 부서진 기물의 밝기
        private PartBreakEffect breakEffect;

        private ParticleSystem hitSpark;   // 맞은 기물의 겉면에서 튀는 불꽃

        private PartFactory partFactory;

        private PartBuildEffect buildEffect;
        private WagonHitEffect hitEffect;
        private readonly Dictionary<PlacedPart, (Vector2Int position, int rotation)> built = new Dictionary<PlacedPart, (Vector2Int position, int rotation)>();   // 직전에 만든 기물 상태, 바뀐 기물을 찾는다

        private readonly List<RunnerPart> bodies = new List<RunnerPart>();   // 판자를 뺀 기물마다 하나, 체력과 판정을 가진다
        private Wagon entity;         // 같은 오브젝트의 전투 개체
        public Wagon WagonEntity => entity;
        private WagonLayout layout;   // 지금 모형의 조립 모델
        public IReadOnlyList<Entity> Hostiles { get; private set; }   // 포탑이 노릴 상대 진영 전투원
        public WagonLayout Layout => layout;

        private RunnerTreadmill treadmill;
        private float rolled;                // 지금까지 구른 거리 (m)
        private float bounce;                // 가면서 튀어 오른 높이 (m)
        private float tilt;                  // 가면서 기운 각도 (도)
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();
        private RunnerArmy army;   // 이 마차의 병사 전부
        public RunnerArmy Army => army;
        public IReadOnlyList<RunnerPart> Bodies => bodies;
        private readonly List<Renderer> liftedRenderers = new List<Renderer>();   // 집어 들어 숨긴 기물의 렌더러
        public PartBoosts Boosts { get; } = new PartBoosts();   // 이번 대결에만 마차에 걸린 강화
        private readonly object boostSource = new object();
        private readonly List<EquipmentStat> boostBuffer = new List<EquipmentStat>();
        private bool firing;
        public LayerMask HostileMask => entity.TargetMask;   // 맞힐 상대 레이어

        private const float TRIGGER_PUNCH = 0.25f;      // 능력이 발동할 때 기물이 튀는 비율
        private const float TRIGGER_DURATION = 0.3f;    // 튀는 시간 (초)

        public event Action<Entity, DamageResult> OnUnitDamaged;          // 이 마차의 병사가 맞음
        public event Action<DuelEvent> OnTriggered;   // 능력이 반응할 사건 (진영은 받는 쪽이 정한다)

        public float Reach => frame.Reach;   // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public float ViewReach => Reach + fortress.LimbSpan;   // 다리·큰 바퀴까지 화면에 담을 거리 (m)
        public Transform Body => body;
        public float DeckTop => fortress.DeckTop;   // 바닥 윗면 높이 (m)

        /// <summary>연출을 준비하고 배경이 흐른 거리와 기물이 부서지고 고쳐지는 것을 구독한다.</summary>
        /// <param name="road">흐른 거리를 주는 배경</param>
        public void Init(RunnerTreadmill road)
        {
            treadmill = road;
            bodyBase = body.localPosition;
            fortressBuilder = new FortressBuilder();
            visual = Managers.Resource.Get<WagonVisualData>(Defines.Resource.Data.WAGON_VISUAL);
            buildEffect = new PartBuildEffect(visual.BuildMaterial);
            hitEffect = new WagonHitEffect(body);
            hitSpark = Instantiate(visual.HitSparkPrefab, transform);
            breakEffect = new PartBreakEffect(visual.SmokePrefab, visual.ExplosionPrefab);
            entity = GetComponent<Wagon>();
            partFactory = new PartFactory(this);
            entity.OnPartBroken += HandlePartBroken;
            entity.OnRepaired += HandleRepaired;
            entity.OnDamageShared += HandleDamageShared;
            entity.OnEvaded += HandleEvaded;
            entity.OnDrained += HandleDrained;
            entity.Energy.OnSpent += HandleEnergySpent;
            treadmill.OnScrolled += Roll;
        }

        /// <summary>탈 이동 요새를 정하고 일어선 자세로 되돌린다 (다음에 다시 만들 때 모양이 바뀐다).</summary>
        /// <param name="data">종족의 이동 요새</param>
        public void SetFortress(FortressData data)
        {
            fortress = data;
            seated = false;
            seat = 0f;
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
            part.Action?.SetActive(false);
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
            ConfigureTurrets(layout);
        }

        /// <summary>남은 체력에 맞춰 기물마다 그을린 밝기를 정한다.</summary>
        private void RefreshScorch()
        {
            foreach (RunnerPart part in bodies) hitEffect.SetScorch(part.transform, part.Part.IsBroken ? BROKEN : Mathf.Lerp(SCORCHED, 1f, part.HpRatio));
        }

        /// <summary>조립 모델대로 이동 요새와 기물을 다시 만들고, 새로 놓이거나 바뀐 기물에 연출을 걸며 몸 둘레·충돌 상자를 맞춘다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원, 막사가 병사를 넣고 뺀다</param>
        /// <param name="playEffects">새 기물에 설치 연출을 걸지 (적 마차는 조립된 채 나타난다)</param>
        public void Rebuild(WagonLayout layout, IReadOnlyList<Entity> hostiles, List<Entity> allies, bool playEffects)
        {
            this.layout = layout;
            Hostiles = hostiles;
            breakEffect.Clear();
            if (generated != null) Destroy(generated.gameObject);
            generated = new GameObject("Generated").transform;
            generated.SetParent(body, false);
            CreateArmy(hostiles, allies);
            bodies.Clear();
            frame = fortressBuilder.Build(fortress, layout, generated, transform, entity.FrontSide, rolled);
            army.Gate = frame.Gate;
            if (playEffects) PlayDrop();
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank) continue;
                Vector2 center = part.Position + new Vector2(part.Size.x - 1, part.Size.y - 1) * 0.5f;
                RunnerPart partBody = partFactory.Create(part, generated, CellToLocal(layout, center, DeckTop));
                partBody.OnHpChanged += HandlePartHealed;
                partBody.OnShielded += HandleShielded;
                if (partBody.Action != null) partBody.Action.OnActed += HandleActed;
                bodies.Add(partBody);
                if (playEffects) PlayBuildEffect(part, partBody.transform);
            }
            built.Clear();
            foreach (PlacedPart part in layout.Placed) built[part] = (part.Position, part.Rotation);
            FitBody();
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

        /// <summary>새로 놓이거나 옮긴 판자를 떨어뜨린다.</summary>
        private void PlayDrop()
        {
            List<Transform> dropped = new List<Transform>();
            foreach ((PlacedPart part, Transform model) in frame.Planks) if (IsMoved(part)) dropped.Add(model);
            buildEffect.PlayDrop(dropped);
        }

        /// <summary>새로 놓이거나 옮긴 기물을 솟아오르게 한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="root">기물 루트</param>
        private void PlayBuildEffect(PlacedPart part, Transform root)
        {
            if (IsMoved(part)) buildEffect.PlayPlace(root, part.Data.Color);
        }

        /// <summary>같은 오브젝트의 마차 전투 개체에 몸 둘레와 지상군이 다가올 자리를, 충돌 상자에 바닥 크기를 맞춘다 (차체만 남았을 때 맞는다).</summary>
        private void FitBody()
        {
            Rect deck = frame.Deck;
            entity.SetBody(Reach, DeckTop);
            entity.SetGround(Rect.MinMaxRect(deck.xMin - fortress.LimbSpan, deck.yMin, deck.xMax + fortress.LimbSpan, deck.yMax));
            if (!TryGetComponent(out BoxCollider box)) return;
            box.center = new Vector3(deck.center.x, DeckTop * 0.5f + 0.5f, deck.center.y);
            box.size = new Vector3(deck.width, DeckTop + 1f, deck.height);
        }

        /// <summary>포탑과 나가 있는 병사에 기물 스탯(타워는 마차로 가서 뺀다)·받은 이웃 보너스를 걸고, 포탑에는 마차의 피해·치명타 성장분을 더한다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        public void ConfigureTurrets(WagonLayout layout)
        {
            foreach (RunnerPart body in bodies)
            {
                if (!(body.Action is Turret turret)) continue;
                PlacedPart part = body.Part;
                if (part.Data.IsTower) bonusBuffer.Clear();
                else layout.GetPieceStats(part, bonusBuffer);
                layout.AppendBoostStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                bonusBuffer.RemoveAll(stat => WagonLayout.IsPartStat(stat.Type));
                turret.Configure(bonusBuffer);
            }
            army?.RefreshStats();
        }

        /// <summary>포탑은 실제로 쏘는 스탯을, 막사는 내보낼 병사의 스탯을 돌려준다 (툴팁용).</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>전투 스탯, 싸우지 않는 기물이면 null</returns>
        public Stats.StatContainer GetCombatStats(PlacedPart part)
        {
            if (FindBody(part)?.Action is Turret turret) return turret.Stats;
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
            hitSpark.transform.position = result.Attacker is ISkillUser striker ? struck.GetHitPoint(striker.Position) : struck.TargetPoint.position;
            hitSpark.Play();
        }

        /// <summary>모든 포탑이 쏠지, 막사가 병사를 부를지 정하고 멈추면 병사와 날아가던 투사체를 치운다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFiring(bool on)
        {
            firing = on;
            foreach (RunnerPart part in bodies) part.Action?.SetActive(on);
            if (on) return;
            army?.Clear();
            foreach (RunnerPart part in bodies) if (part.Action is Turret turret) turret.Caster.Stop();
        }

        /// <summary>포탑과 막사가 1초에 쓰는 행동력을 모두 더한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            double use = 0d;
            foreach (RunnerPart part in bodies) use += part.Action?.GetEnergyUse() ?? 0d;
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
            ConfigureTurrets(layout);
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
            RunnerPart revived = FindBody(part);
            breakEffect.Restore(revived.transform);
            RefreshScorch();
            hitEffect.Repaint();
            revived.Action?.SetActive(firing);
            RefreshStats();
            PlayTrigger(part);
            Notify(ETrigger.Revived, part, revived.Position);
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
            army = new RunnerArmy(visual.EscortPrefab, layout, entity, hostiles, allies);
            army.OnUnitDamaged += HandleUnitDamaged;
            army.OnUnitDied += HandleUnitDied;
            army.OnUnitAttacked += HandleUnitAttacked;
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

        /// <summary>포탑이 쏘거나 막사가 부대를 불렀음을 알린다.</summary>
        /// <param name="trigger">능력이 반응할 사건</param>
        /// <param name="part">행동한 기물</param>
        /// <param name="point">노린 곳이나 기물 자리</param>
        private void HandleActed(ETrigger trigger, PlacedPart part, Vector3 point)
        {
            Notify(trigger, part, point);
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

        /// <summary>막사의 병사가 공격했음을 알린다.</summary>
        /// <param name="part">공격한 기물</param>
        /// <param name="point">노린 자리</param>
        private void HandleUnitAttacked(PlacedPart part, Vector3 point)
        {
            Notify(ETrigger.Fired, part, point);
        }

        /// <summary>간 만큼 이동 요새를 움직이고, 간 거리에 맞춰 차체를 튀기고 기울인다.</summary>
        /// <param name="step">이번 프레임에 간 거리 (m)</param>
        private void Roll(float step)
        {
            rolled += step;
            if (frame == null) return;
            frame.Drive.Advance(step);
            float phase = rolled / (fortress.CycleLength * 0.5f) * Mathf.PI;
            bounce = Mathf.Abs(Mathf.Sin(phase)) * fortress.BodyBounce;
            tilt = Mathf.Sin(phase * 0.5f) * swayAngle;
        }

        /// <summary>병사를 정리하고, 앉거나 일어서며 문을 여닫고, 차체를 흔들림과 앉은 높이에 맞춘다.</summary>
        private void Update()
        {
            army?.Tick();
            if (frame == null) return;
            frame.Gate.SetOpen(seated && seat >= 1f);
            if (seated || frame.Gate.IsClosed) seat = Mathf.MoveTowards(seat, seated ? 1f : 0f, Time.deltaTime / SIT_TIME);
            sway = Mathf.MoveTowards(sway, steady || seated ? 0f : 1f, Time.deltaTime / STEADY_TIME);
            body.localPosition = bodyBase + Vector3.up * ((bounce + frame.Drive.Lift) * sway - frame.SitDepth * Mathf.SmoothStep(0f, 1f, seat));
            body.localRotation = Quaternion.Euler(0f, 0f, tilt * sway);
        }

        /// <summary>막사의 병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleUnitDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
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
    }
}

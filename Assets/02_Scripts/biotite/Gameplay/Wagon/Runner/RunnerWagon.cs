using System;
using System.Collections.Generic;
using Combat;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 마차 겉모습, 조립 모델대로 이동 요새와 기물을 세워 싸우게 하고 일어난 일을 알린다 (움직임과 연출은 WagonAnimationController가 맡는다)
    public class RunnerWagon : MonoBehaviour
    {
        [SerializeField] private Transform body;   // 흔들릴 차체, 만든 모형은 여기 아래에 둔다
        public Transform Body => body;
        private RunnerTreadmill treadmill;         // 흐른 거리를 주는 배경
        private WagonVisualData visual;            // 요새가 함께 쓰는 연출·병사 프리팹
        public WagonAnimationController Animation { get; private set; }   // 차체 움직임과 기물 연출

        private FortressData fortress;             // 종족의 이동 요새
        private FortressBuilder fortressBuilder;
        private FortressFrame frame;               // 지금 세운 요새, 아직 안 세웠으면 null
        public float DeckTop => fortress.DeckTop;  // 바닥 윗면 높이 (m)
        public float Reach => frame.Reach;         // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public float ViewReach => Reach + fortress.LimbSpan;   // 다리·큰 바퀴까지 화면에 담을 거리 (m)

        private WagonLayout layout;                // 지금 모형의 조립 모델
        public WagonLayout Layout => layout;
        private Transform generated;               // 조립 모델로 만든 모형의 부모
        private PartFactory partFactory;
        private readonly List<RunnerPart> bodies = new List<RunnerPart>();   // 판자를 뺀 기물마다 하나, 체력과 판정을 가진다
        public IReadOnlyList<RunnerPart> Bodies => bodies;

        private Wagon entity;                      // 같은 오브젝트의 전투 개체
        public Wagon WagonEntity => entity;
        public WagonCombatStats WagonStats { get; private set; }   // 강화와 포탑·병사 스탯 계산
        public double EnergyRegen => entity.Stats.GetValue(Stats.EStatType.EnergyRegen);   // 요새의 초당 행동력 회복

        private RunnerArmy army;                   // 이 마차의 병사 전부
        public RunnerArmy Army => army;
        public IReadOnlyList<Entity> Hostiles { get; private set; }   // 포탑이 노릴 상대 진영 전투원
        public LayerMask HostileMask => entity.TargetMask;            // 맞힐 상대 레이어
        private bool firing;                       // 싸우는 중인지

        public event Action<Entity, DamageResult> OnUnitDamaged;   // 이 마차의 병사가 맞음
        public event Action<DuelEvent> OnTriggered;                // 능력이 반응할 사건 (진영은 받는 쪽이 정한다)

        /// <summary>연출을 준비하고 배경이 흐른 거리와 기물이 부서지고 고쳐지는 것을 구독한다.</summary>
        /// <param name="road">흐른 거리를 주는 배경</param>
        public void Init(RunnerTreadmill road)
        {
            treadmill = road;
            fortressBuilder = new FortressBuilder();
            visual = Managers.Resource.Get<WagonVisualData>(Defines.Resource.Data.WAGON_VISUAL);
            Animation = new WagonAnimationController(body, transform, visual);
            entity = GetComponent<Wagon>();
            WagonStats = new WagonCombatStats(entity, bodies);
            partFactory = new PartFactory(this);
            entity.OnPartBroken += HandlePartBroken;
            entity.OnRepaired += HandleRepaired;
            entity.OnDamageShared += HandleDamageShared;
            entity.OnEvaded += HandleEvaded;
            entity.OnDrained += HandleDrained;
            entity.Energy.OnSpent += HandleEnergySpent;
            treadmill.OnScrolled += Animation.Roll;
        }

        /// <summary>탈 이동 요새를 정하고 일어선 자세로 되돌린다 (다음에 다시 만들 때 모양이 바뀐다).</summary>
        /// <param name="data">종족의 이동 요새</param>
        public void SetFortress(FortressData data)
        {
            fortress = data;
            Animation.ResetPose(data);
        }

        /// <summary>배경과 전투 개체 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= Animation.Roll;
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
            WagonStats.Refresh();
            Animation.PlayBreak(part);
            Notify(ETrigger.Broken, part.Part, part.Position, part);
            WagonEntity.MoveStatuses(part);
        }

        /// <summary>무너진 모양과 그을림을 되돌리고 이웃 보너스를 다시 건다.</summary>
        private void HandleRepaired()
        {
            if (layout == null) return;
            Animation.RestoreAll();
            WagonStats.RefreshActions();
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
            Animation.ClearBroken();
            if (generated != null) Destroy(generated.gameObject);
            generated = new GameObject("Generated").transform;
            generated.SetParent(body, false);
            CreateArmy(hostiles, allies);
            WagonStats.Bind(layout, army);
            bodies.Clear();
            frame = fortressBuilder.Build(fortress, layout, generated, transform, entity.FrontSide, Animation.Rolled);
            army.Gate = frame.Gate;
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank) continue;
                Vector2 center = part.Position + new Vector2(part.Size.x - 1, part.Size.y - 1) * 0.5f;
                RunnerPart partBody = partFactory.Create(part, generated, WagonGrid.CellToLocal(layout, center, DeckTop));
                partBody.OnHpChanged += HandlePartHealed;
                partBody.OnShielded += HandleShielded;
                if (partBody.Action != null) partBody.Action.OnActed += HandleActed;
                bodies.Add(partBody);
            }
            FitBody();
            entity.SetParts(bodies);
            Animation.Bind(layout, frame, generated, bodies, playEffects);
            SetFiring(firing);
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

        /// <summary>모든 포탑이 쏠지, 막사가 병사를 부를지 정하고 멈추면 병사와 날아가던 투사체를 치운다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFiring(bool on)
        {
            firing = on;
            foreach (RunnerPart part in bodies) part.Action?.SetActive(on);
            if (on) return;
            army?.Clear();
            foreach (RunnerPart part in bodies) part.Action?.Cancel();
        }

        /// <summary>포탑과 막사가 1초에 쓰는 행동력을 모두 더한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            double use = 0d;
            foreach (RunnerPart part in bodies) use += part.Action?.GetEnergyUse() ?? 0d;
            return use;
        }

        /// <summary>부서진 기물을 되살려 모양을 되돌리고 다시 싸우게 한다.</summary>
        /// <param name="part">되살릴 기물</param>
        /// <param name="ratio">되살아날 체력 비율</param>
        public void Revive(PlacedPart part, double ratio)
        {
            if (!entity.TryRevivePart(part, ratio)) return;
            RunnerPart revived = FindBody(part);
            Animation.Restore(revived);
            revived.Action?.SetActive(firing);
            WagonStats.Refresh();
            Animation.PlayTrigger(revived);
            Notify(ETrigger.Revived, part, revived.Position);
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
            Animation.RefreshScorch();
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

        /// <summary>병사를 정리하고 차체 움직임을 진행한다.</summary>
        private void Update()
        {
            army?.Tick();
            Animation?.Tick(Time.deltaTime);
        }

        /// <summary>막사의 병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleUnitDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }
    }
}

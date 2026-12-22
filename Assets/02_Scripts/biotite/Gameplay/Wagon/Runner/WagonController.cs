using System;
using System.Collections.Generic;
using Combat;
using RunSystem;
using Stats;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 마차 겉모습, 조립 모델대로 이동 요새와 기물을 세워 싸우게 하고 일어난 일을 알린다 (움직임과 연출은 WagonAnimationController가 맡는다)
    public class WagonController : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("body")] private Transform modelRoot;   // 흔들릴 차체, 만든 모형은 여기 아래에 둔다
        public Transform ModelRoot => modelRoot;
        public WagonAnimationController Animation { get; private set; }   // 차체 움직임과 기물 연출
        private RunnerTreadmill treadmill;         // 흐른 거리를 주는 배경
        private WagonVisualData visual;            // 요새가 함께 쓰는 연출·병사 프리팹

        private FortressData fortress;             // 종족의 이동 요새
        private FortressBuilder fortressBuilder;
        private FortressFrame frame;               // 지금 세운 요새, 아직 안 세웠으면 null
        public float DeckTop => fortress.DeckTop;  // 바닥 윗면 높이 (m)
        public float Reach => frame.Reach;         // 마부 자리에서 바닥 끝까지 가장 먼 거리 (m)
        public float ViewReach => Reach + fortress.LimbSpan;   // 다리·큰 바퀴까지 화면에 담을 거리 (m)

        public WagonLayout Layout { get; private set; }   // 지금 모형의 조립 모델
        private Transform generated;               // 조립 모델로 만든 모형의 부모
        private PartFactory partFactory;
        public IReadOnlyList<PartBody> Bodies => Wagon.Lineup.All;   // 판자를 뺀 기물의 몸 (전투 개체의 줄이 갖고 있다)

        public Wagon Wagon { get; private set; }                    // 체력·맞기·행동력을 맡는 같은 오브젝트의 전투 개체
        public WagonCombatStats CombatStats { get; private set; }   // 강화와 포탑·병사 스탯 계산
        public double EnergyRegen => Wagon.Stats.GetValue(EStatType.EnergyRegen);   // 요새의 초당 행동력 회복

        public UnitArmy Army { get; private set; }                    // 이 마차의 병사 전부
        public IReadOnlyList<Entity> Hostiles { get; private set; }   // 포탑이 노릴 상대 진영 전투원
        public LayerMask HostileMask => Wagon.TargetMask;            // 맞힐 상대 레이어
        private bool isFiring;                                        // 싸우는 중인지

        public DuelEventQueue DuelEventQueue { get; private set; }             // 이 마차의 기물과 병사가 사건을 넣을 줄
        public event Action<Entity, DamageResult> OnUnitDamaged;   // 이 마차의 병사가 맞음

        #region 준비와 정리

        /// <summary>같은 오브젝트의 전투 개체를 찾아 둔다 (기물 몸은 그 줄에 있다).</summary>
        private void Awake()
        {
            Wagon = GetComponent<Wagon>();
        }

        /// <summary>연출을 준비하고 배경이 흐른 거리와 기물이 부서지고 되살아나고 고쳐지는 것을 구독한다.</summary>
        /// <param name="road">흐른 거리를 주는 배경</param>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        /// <param name="side">대결에서 맡은 진영</param>
        public void Init(RunnerTreadmill road, DuelEventQueue duelEventQueue, EDuelSide side)
        {
            treadmill = road;
            DuelEventQueue = duelEventQueue;
            visual = Managers.Resource.Get<WagonVisualData>(Defines.Resource.Data.WAGON_VISUAL);
            Animation = new WagonAnimationController(modelRoot, transform, visual);
            fortressBuilder = new FortressBuilder();
            Wagon.JoinDuel(duelEventQueue, side);
            CombatStats = new WagonCombatStats(Wagon);
            partFactory = new PartFactory(this);
            Wagon.OnPartBroken += HandlePartBroken;
            Wagon.OnPartRevived += HandlePartRevived;
            Wagon.OnRepaired += HandleRepaired;
            Wagon.Energy.OnSpent += HandleEnergySpent;
            treadmill.OnScrolled += Animation.Roll;
        }

        /// <summary>배경과 전투 개체 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= Animation.Roll;
            Army?.Clear();
            if (Wagon == null) return;
            Wagon.OnPartBroken -= HandlePartBroken;
            Wagon.OnPartRevived -= HandlePartRevived;
            Wagon.OnRepaired -= HandleRepaired;
            Wagon.Energy.OnSpent -= HandleEnergySpent;
        }

        #endregion

        #region 마차 조립

        /// <summary>탈 이동 요새를 정하고 일어선 자세로 되돌린다 (다음에 다시 만들 때 모양이 바뀐다).</summary>
        /// <param name="data">종족의 이동 요새</param>
        public void SetFortress(FortressData data)
        {
            fortress = data;
            Animation.ResetPose(data);
        }

        /// <summary>조립 모델대로 이동 요새와 기물을 다시 만들고, 새로 놓이거나 바뀐 기물에 연출을 걸며 몸 둘레·충돌 상자를 맞춘다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원, 막사가 병사를 넣고 뺀다</param>
        /// <param name="isPlayingEffects">새 기물에 설치 연출을 걸지 (적 마차는 조립된 채 나타난다)</param>
        public void Rebuild(WagonLayout layout, IReadOnlyList<Entity> hostiles, List<Entity> allies, bool isPlayingEffects)
        {
            Layout = layout;
            Hostiles = hostiles;
            Animation.ClearBroken();
            ResetGenerated();
            CreateArmy(hostiles, allies);
            CombatStats.Bind(layout, Army);
            frame = fortressBuilder.Build(fortress, layout, generated, transform, Wagon.FrontSide, Animation.Rolled);
            Army.Gate = frame.Gate;
            Wagon.SetParts(CreateBodies());
            FitBody();
            Animation.Bind(layout, frame, generated, Bodies, isPlayingEffects);
            SetFiring(isFiring);
        }

        /// <summary>지난 모형을 지우고 새 모형을 둘 빈 부모를 만든다.</summary>
        private void ResetGenerated()
        {
            if (generated != null) Destroy(generated.gameObject);
            generated = new GameObject("Generated").transform;
            generated.SetParent(modelRoot, false);
        }

        /// <summary>지난 병사를 치우고 새 조립을 따르는 부대를 만든다.</summary>
        /// <param name="hostiles">병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">병사를 넣고 뺄 우리 진영 전투원</param>
        private void CreateArmy(IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            Army?.Clear();
            Army = new UnitArmy(visual.UnitPrefab, Wagon, hostiles, allies, Layout.EffectBank, DuelEventQueue);
            Army.OnUnitDamaged += HandleUnitDamaged;
        }

        /// <summary>판자를 뺀 기물마다 칸 가운데에 몸을 세운다.</summary>
        /// <returns>새로 세운 기물의 몸</returns>
        private List<PartBody> CreateBodies()
        {
            List<PartBody> bodies = new List<PartBody>();
            foreach (PlacedPart part in Layout.Placed)
            {
                if (part.Data.IsPlank) continue;
                Vector2 center = part.Position + new Vector2(part.Size.x - 1, part.Size.y - 1) * 0.5f;
                PartBody body = partFactory.Create(part, generated, WagonGrid.CellToLocal(Layout, center, DeckTop));
                body.OnHpChanged += HandlePartHealed;
                bodies.Add(body);
            }
            return bodies;
        }

        /// <summary>같은 오브젝트의 마차 전투 개체에 몸 둘레와 지상군이 다가올 자리를, 충돌 상자에 바닥 크기를 맞춘다 (차체만 남았을 때 맞는다).</summary>
        private void FitBody()
        {
            Rect deck = frame.Deck;
            Wagon.SetBody(Reach, DeckTop, Rect.MinMaxRect(deck.xMin - fortress.LimbSpan, deck.yMin, deck.xMax + fortress.LimbSpan, deck.yMax));
            if (!TryGetComponent(out BoxCollider box)) return;
            box.center = new Vector3(deck.center.x, DeckTop * 0.5f + 0.5f, deck.center.y);
            box.size = new Vector3(deck.width, DeckTop + 1f, deck.height);
        }

        #endregion

        #region 싸움

        /// <summary>병사를 정리하고 차체 움직임을 진행한다.</summary>
        private void Update()
        {
            Army?.Tick();
            Animation?.Tick(Time.deltaTime);
        }

        /// <summary>모든 포탑이 쏠지, 막사가 병사를 부를지 정하고 멈추면 병사와 날아가던 투사체를 치운다.</summary>
        /// <param name="isOn">싸울지</param>
        public void SetFiring(bool isOn)
        {
            isFiring = isOn;
            foreach (PartBody body in Bodies) body.PartAction?.SetActive(isOn);
            if (isOn) return;
            Army?.Clear();
            foreach (PartBody body in Bodies) body.PartAction?.Cancel();
        }

        /// <summary>부서져 멈췄던 기물의 패시브를 되살리고 마차를 고쳐 체력을 가득 채운다.</summary>
        public void Refill()
        {
            if (Layout != null)
            {
                Layout.MendAll();
                Layout.EffectBank.RefreshPassives(Layout.Board);
            }
            Wagon.Refill();
        }

        /// <summary>포탑과 막사가 1초에 쓰는 행동력을 모두 더한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            double use = 0d;
            foreach (PartBody body in Bodies) use += body.PartAction?.GetEnergyUse() ?? 0d;
            return use;
        }

        /// <summary>기물의 몸을 찾는다.</summary>
        /// <param name="part">놓인 기물 (판자 제외)</param>
        /// <returns>기물 몸, 없으면 null</returns>
        public PartBody FindBody(PlacedPart part)
        {
            return Wagon.Lineup.Find(part);
        }

        #endregion

        #region 마차에서 온 알림

        /// <summary>부서진 기물의 공격·소환을 멈추고 이웃 보너스를 다시 건 뒤 무너뜨리고 알린다.</summary>
        /// <param name="body">부서진 기물</param>
        private void HandlePartBroken(PartBody body)
        {
            body.PartAction?.SetActive(false);
            CombatStats.Refresh();
            Animation.PlayBreak(body);
            DuelEventQueue.Raise(new DuelEvent(ETrigger.Broken, Wagon.Side, body.Part, body.Position, body));
            MoveStatuses(body);
        }

        /// <summary>부서진 기물에 걸려 있던 옮겨 가는 상태이상을 기준으로 고른 다음 기물에 다시 건다.</summary>
        /// <param name="broken">부서진 기물</param>
        private void MoveStatuses(PartBody broken)
        {
            foreach ((StatusData data, object source, int _) in broken.Status.LastCleared)
            {
                if (!data.IsMovingOnBreak) continue;
                PartBody next = Wagon.Lineup.Pick(data.MovePick);
                if (next != null) next.Status.TryAdd(data.Type, 0d, source);
            }
        }

        /// <summary>되살아난 기물의 모양을 되돌려 다시 싸우게 하고 이웃 보너스를 다시 건 뒤 알린다.</summary>
        /// <param name="revived">되살아난 기물</param>
        private void HandlePartRevived(PartBody revived)
        {
            Animation.Restore(revived);
            revived.PartAction?.SetActive(isFiring);
            CombatStats.Refresh();
            Animation.PlayTrigger(revived);
            DuelEventQueue.Raise(new DuelEvent(ETrigger.Revived, Wagon.Side, revived.Part, revived.Position));
        }

        /// <summary>무너진 모양과 그을림을 되돌리고 이웃 보너스를 다시 건다.</summary>
        private void HandleRepaired()
        {
            if (Layout == null) return;
            Animation.RestoreAll();
            CombatStats.RefreshActions();
        }

        /// <summary>회복한 기물의 그을린 정도를 맞춘다.</summary>
        /// <param name="body">회복한 기물</param>
        private void HandlePartHealed(PartBody body)
        {
            Animation.RefreshScorch();
        }

        /// <summary>행동력을 썼음을 알린다.</summary>
        /// <param name="amount">쓴 양</param>
        private void HandleEnergySpent(double amount)
        {
            DuelEventQueue.Raise(new DuelEvent(ETrigger.EnergySpent, Wagon.Side, null, Wagon.Position, null, amount));
        }

        /// <summary>막사의 병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleUnitDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        #endregion
    }
}

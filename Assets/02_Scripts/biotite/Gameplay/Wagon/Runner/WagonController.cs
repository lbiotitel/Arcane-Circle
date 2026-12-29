using System;
using System.Collections.Generic;
using Combat;
using RunSystem;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 성 겉모습, 조립 모델대로 땅과 기물을 세워 싸우게 하고 일어난 일을 알린다 (연출은 WagonAnimationController가 맡는다)
    public class WagonController : MonoBehaviour
    {
        [SerializeField] private Transform modelRoot;   // 만든 모형을 둘 부모
        public Transform ModelRoot => modelRoot;
        public CastleAnimationController Animation { get; private set; }   // 기물 연출
        private CastleVisualData visual;            // 두 성이 함께 쓰는 연출·병사 프리팹

        private FactionData faction;               // 성을 지을 종족, 땅과 왕성을 정한다
        private GroundBuilder ground;              // 지금 깐 땅, 아직 안 깔았으면 null
        public float Reach => ground.Reach;        // 가운데에서 땅 끝까지 가장 먼 거리 (m)
        private Transform royalCastle;             // 땅 옆에 세운 왕성, 왕성이 없는 종족이면 null

        public WagonLayout Layout { get; private set; }   // 지금 모형의 조립 모델
        private Transform generated;               // 조립 모델로 만든 모형의 부모
        private PartFactory partFactory;
        public IReadOnlyList<PartBody> Bodies => Castle.Lineup.All;   // 판자를 뺀 기물의 몸 (전투 개체의 줄이 갖고 있다)

        public Castle Castle { get; private set; }                    // 체력·방어를 맡는 같은 오브젝트의 전투 개체
        public CastleCombatStats CombatStats { get; private set; }   // 강화와 포탑·병사 스탯 계산

        public UnitArmy Army { get; private set; }                    // 이 성의 병사 전부
        public IReadOnlyList<Entity> Hostiles { get; private set; }   // 포탑이 노릴 상대 진영 전투원
        public LayerMask HostileMask => Castle.TargetMask;            // 맞힐 상대 레이어
        private bool isFiring;                                        // 싸우는 중인지

        public DuelEventQueue DuelEventQueue { get; private set; }             // 이 성의 기물과 병사가 사건을 넣을 줄
        public event Action<Entity, DamageResult> OnUnitDamaged;   // 이 성의 병사가 맞음

        #region 준비와 정리

        /// <summary>같은 오브젝트의 전투 개체를 찾아 둔다 (기물 몸은 그 줄에 있다).</summary>
        private void Awake()
        {
            Castle = GetComponent<Castle>();
        }

        /// <summary>연출을 준비하고 성의 체력이 바뀌는 것을 구독한다.</summary>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        /// <param name="side">대결에서 맡은 진영</param>
        public void Init(DuelEventQueue duelEventQueue, EDuelSide side)
        {
            DuelEventQueue = duelEventQueue;
            visual = Managers.Resource.Get<CastleVisualData>(Defines.Resource.Data.WAGON_VISUAL);
            Animation = new CastleAnimationController(visual);
            Castle.JoinDuel(duelEventQueue, side);
            CombatStats = new CastleCombatStats(Castle);
            partFactory = new PartFactory(this);
            Castle.OnRefilled += HandleRefilled;
            Castle.OnHpChanged += HandleHpChanged;
        }

        /// <summary>전투 개체 구독을 푼다.</summary>
        private void OnDestroy()
        {
            Army?.Clear();
            if (Castle == null) return;
            Castle.OnRefilled -= HandleRefilled;
            Castle.OnHpChanged -= HandleHpChanged;
        }

        #endregion

        #region 성 조립

        /// <summary>성을 지을 종족을 정하고 그 왕성을 세운다 (땅과 왕성 자리는 다음에 다시 만들 때 맞춘다).</summary>
        /// <param name="next">종족</param>
        public void SetFaction(FactionData next)
        {
            faction = next;
            if (royalCastle != null) Destroy(royalCastle.gameObject);
            royalCastle = faction.RoyalCastle != null ? Instantiate(faction.RoyalCastle, modelRoot).transform : null;
        }

        /// <summary>왕성을 땅의 바깥쪽 옆에 붙이고 정문이 상대를 보게 돌린다.</summary>
        private void PlaceRoyalCastle()
        {
            MeshFilter meshFilter = royalCastle.GetComponent<MeshFilter>();
            float halfDepth = meshFilter.sharedMesh.bounds.extents.z;
            bool isFacingRight = Castle.Forward.x > 0f;
            float x = isFacingRight ? ground.Area.xMin - halfDepth : ground.Area.xMax + halfDepth;
            royalCastle.localPosition = new Vector3(x, CastleGrid.GROUND_TOP, ground.Area.center.y);
            royalCastle.localRotation = Quaternion.LookRotation(-Castle.Forward);   // 모형의 정문이 뒤(-z)를 보고 있다
        }

        /// <summary>왕성을 보이거나 숨긴다 (판자를 끄는 동안 가려진 빈 칸을 보여 준다).</summary>
        /// <param name="isVisible">보일지</param>
        public void SetRoyalCastleVisible(bool isVisible)
        {
            if (royalCastle != null) royalCastle.gameObject.SetActive(isVisible);
        }

        /// <summary>기물과 왕성을 땅에서 솟아오르게 한다.</summary>
        public void PlayRise()
        {
            Animation.PlayRise();
            if (royalCastle != null) Animation.PlayRoyalRise(royalCastle);
        }

        /// <summary>조립 모델대로 땅과 기물을 다시 만들고, 새로 놓이거나 바뀐 기물에 연출을 걸며 몸 둘레·충돌 상자를 맞춘다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원, 막사가 병사를 넣고 뺀다</param>
        /// <param name="isPlayingEffects">새 기물에 설치 연출을 걸지 (적 성은 대결을 시작할 때 솟는다)</param>
        public void Rebuild(WagonLayout layout, List<Entity> hostiles, List<Entity> allies, bool isPlayingEffects)
        {
            Layout = layout;
            Hostiles = hostiles;
            ResetGenerated();
            CreateArmy(hostiles, allies);
            CombatStats.Bind(layout, Army);
            ground = GroundBuilder.Build(faction.Ground, layout, generated);
            Castle.SetParts(CreateBodies());
            FitBody();
            bool isBuilt = Animation.Bind(layout, ground.Planks, Bodies, isPlayingEffects);
            if (royalCastle != null)
            {
                PlaceRoyalCastle();
                if (isBuilt) Animation.PlayRoyalPunch(royalCastle);
            }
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
        private void CreateArmy(List<Entity> hostiles, List<Entity> allies)
        {
            Army?.Clear();
            Army = new UnitArmy(visual.UnitPrefab, Castle, hostiles, allies, Layout.EffectBank, DuelEventQueue);
            Army.OnUnitDamaged += HandleUnitDamaged;
            Castle.SetArmy(Army);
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
                PartBody body = partFactory.Create(part, generated, CastleGrid.CellToLocal(Layout, center, CastleGrid.GROUND_TOP));
                bodies.Add(body);
            }
            return bodies;
        }

        /// <summary>성이 차지한 바닥을 땅에 맞춘다.</summary>
        private void FitBody()
        {
            Castle.SetBody(Reach, ground.Area);
        }

        #endregion

        #region 싸움

        /// <summary>줄 설 병사를 내보내고 쓰러진 병사를 치운다.</summary>
        private void Update()
        {
            Army?.Tick();
        }

        /// <summary>모든 막사의 부대를 성 앞에 줄 세운다.</summary>
        public void Muster()
        {
            foreach (PartBody body in Bodies) if (body.PartAction is Barracks barracks) barracks.Muster();
            Army.Muster();
        }

        /// <summary>줄 선 부대를 돌격시키고 포탑을 쏘게 한다.</summary>
        public void Charge()
        {
            SetFiring(true);
            Army.Charge();
            Castle.Begin();
        }

        /// <summary>모든 포탑이 쏠지 정하고 멈추면 병사와 날아가던 투사체를 치운다.</summary>
        /// <param name="isOn">싸울지</param>
        public void SetFiring(bool isOn)
        {
            isFiring = isOn;
            foreach (PartBody body in Bodies) body.PartAction?.SetActive(isOn);
            if (isOn) return;
            Army?.Clear();
            foreach (PartBody body in Bodies) body.PartAction?.Cancel();
        }

        /// <summary>패시브를 다시 걸고 체력을 가득 채운다.</summary>
        public void Refill()
        {
            if (Layout != null) Layout.EffectBank.RefreshPassives(Layout.Board);
            Castle.Refill(ExpectHp());
        }

        /// <summary>대결을 시작하면 부대가 가질 체력을 셈한다, 막사가 없으면 0이다.</summary>
        /// <returns>병사들의 체력과 기물이 더하는 체력의 합</returns>
        private double ExpectHp()
        {
            double sum = 0d;
            foreach (PartBody body in Bodies)
                if (body.PartAction is Barracks barracks) sum += barracks.GetCombatStats().GetValue(EStatType.MaxHp) * Barracks.CountSquad(body.EffectAccount.UnitPiece, body.EffectAccount);
            return sum > 0d ? (sum + Castle.SumPieceHp()) * Castle.HpScale : 0d;
        }

        /// <summary>기물의 몸을 찾는다.</summary>
        /// <param name="part">놓인 기물 (판자 제외)</param>
        /// <returns>기물 몸, 없으면 null</returns>
        public PartBody FindBody(PlacedPart part)
        {
            return Castle.Lineup.Find(part);
        }

        #endregion

        #region 성에서 온 알림

        /// <summary>체력을 가득 채우면 포탑과 병사의 스탯을 다시 건다.</summary>
        private void HandleRefilled()
        {
            if (Layout != null) CombatStats.RefreshActions();
        }

        /// <summary>전체 체력이 바뀌면 기물이 그을린 정도를 맞춘다.</summary>
        private void HandleHpChanged()
        {
            if (Layout != null && Castle.MaxHp > 0d) Animation.SetScorch((float)(Castle.Hp / Castle.MaxHp));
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

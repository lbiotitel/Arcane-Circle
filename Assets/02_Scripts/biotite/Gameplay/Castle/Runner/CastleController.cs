using System;
using System.Collections.Generic;
using Combat;
using RunSystem;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 성 겉모습, 조립 모델대로 땅과 기물을 세워 싸우게 하고 일어난 일을 알린다 (연출은 CastleAnimationController가 맡는다)
    public class CastleController : MonoBehaviour
    {
        [SerializeField] private Transform modelRoot;   // 만든 모형을 둘 부모
        public Transform ModelRoot => modelRoot;
        public CastleAnimationController Animation { get; private set; }   // 기물 연출
        private CastleVisualData visual;            // 두 성이 함께 쓰는 연출·병사 프리팹

        private FactionData faction;               // 성을 지을 종족, 땅과 왕성을 정한다
        private Transform royalCastle;             // 성벽 뒤에 세운 왕성, 왕성이 없는 종족이면 null
        private RoyalWall royalWall;               // 땅을 두른 성벽

        public CastleLayout Layout { get; private set; }   // 지금 모형의 조립 모델
        private Transform generated;               // 조립 모델로 만든 모형의 부모
        private PartFactory partFactory;
        public PartLineup Lineup { get; } = new PartLineup();          // 성에 놓인 기물의 몸 모음
        public IReadOnlyList<PartBody> Bodies => Lineup.All;

        public Castle Castle { get; private set; }                    // 성벽의 체력과 자리를 맡는 같은 오브젝트의 전투 개체
        public CastleCombatStats CombatStats { get; private set; }   // 강화와 포탑·병사 스탯 계산

        public UnitArmy Army { get; private set; }                    // 이 성의 병사 전부
        public double UnitHpScale { get; set; } = 1d;                 // 병사의 최대 체력에 곱할 판 배율
        public IReadOnlyList<Entity> Hostiles { get; private set; }   // 포탑이 노릴 상대 진영 전투원
        public LayerMask HostileMask => Castle.TargetMask;            // 맞힐 상대 레이어
        private bool isFiring;                                        // 싸우는 중인지

        private const float COUNTER_RANGE = 5f;   // 반격할 때 밀어낼 적이 있는 곳, 성문 앞에서 떨어진 거리 (m)
        private const float COUNTER_PUSH = 4f;    // 반격할 때 밀어내는 거리 (m)
        private bool isCounterReady;              // 성벽이 절반이 되어 이번 프레임에 반격할지

        public TriggerEventQueue TriggerEventQueue { get; private set; }             // 이 성의 기물과 병사가 사건을 넣을 줄
        public event Action<Entity, DamageResult> OnUnitDamaged;   // 이 성의 병사가 맞음

        private const float BLAST_LIFETIME = 2f;                  // 폭발 VFX를 치울 때까지 시간 (초)
        public event Action<GameObject, float, Vector3> OnBlasted;   // 능력의 폭발이 터짐 (프리팹, 크기, 자리)

        #region 준비와 정리

        /// <summary>같은 오브젝트의 전투 개체를 찾아 둔다.</summary>
        private void Awake()
        {
            Castle = GetComponent<Castle>();
        }

        /// <summary>연출을 준비하고 성의 체력이 바뀌는 것을 구독한다.</summary>
        /// <param name="triggerEventQueue">대결의 사건 줄</param>
        /// <param name="side">대결에서 맡은 진영</param>
        public void Init(TriggerEventQueue triggerEventQueue, EDuelSide side)
        {
            TriggerEventQueue = triggerEventQueue;
            visual = Managers.Resource.Get<CastleVisualData>(Defines.Resource.Data.CASTLE_VISUAL);
            Animation = new CastleAnimationController(visual);
            Castle.JoinDuel(triggerEventQueue, side);
            CombatStats = new CastleCombatStats(Lineup);
            partFactory = new PartFactory(this);
            Castle.OnRefilled += HandleRefilled;
            Castle.OnHpChanged += HandleHpChanged;
            Castle.OnHalved += HandleHalved;
        }

        /// <summary>전투 개체 구독을 푼다.</summary>
        private void OnDestroy()
        {
            Army?.Clear();
            if (Castle == null) return;
            Castle.OnRefilled -= HandleRefilled;
            Castle.OnHpChanged -= HandleHpChanged;
            Castle.OnHalved -= HandleHalved;
        }

        #endregion

        #region 성 조립

        /// <summary>성을 지을 종족을 정하고 그 왕성과 성벽을 세운다 (땅과 왕성 자리는 다음에 다시 만들 때 맞춘다).</summary>
        /// <param name="next">종족</param>
        public void SetFaction(FactionData next)
        {
            faction = next;
            if (royalCastle != null) Destroy(royalCastle.gameObject);
            royalCastle = faction.RoyalCastle != null ? Instantiate(faction.RoyalCastle, modelRoot).transform : null;
            if (royalWall != null) Destroy(royalWall.Model.gameObject);
            royalWall = new RoyalWall(faction, modelRoot, Castle, visual);
            Castle.SetWall(royalWall.Spots);
        }

        /// <summary>성벽으로 땅을 두르고 성문이 상대를 보게 돌린다.</summary>
        private void PlaceRoyalWall()
        {
            royalWall.Model.localPosition = Vector3.up * CastleGrid.GROUND_TOP;
            royalWall.Model.localRotation = Quaternion.LookRotation(-Castle.Forward);   // 모형의 성문이 뒤(-z)를 보고 있다
        }

        /// <summary>왕성을 성벽 뒷면에 붙이고 정문이 상대를 보게 돌린다.</summary>
        private void PlaceRoyalCastle()
        {
            MeshFilter meshFilter = royalCastle.GetComponent<MeshFilter>();
            float halfDepth = meshFilter.sharedMesh.bounds.extents.z;
            royalCastle.localPosition = Vector3.up * CastleGrid.GROUND_TOP - Castle.Forward * (RoyalWall.HALF + halfDepth);
            royalCastle.localRotation = Quaternion.LookRotation(-Castle.Forward);   // 모형의 정문이 뒤(-z)를 보고 있다
        }

        /// <summary>기물과 성벽, 왕성을 땅에서 솟아오르게 한다.</summary>
        public void PlayRise()
        {
            Animation.PlayRise();
            Animation.PlayRoyalRise(royalWall.Model);
            if (royalCastle != null) Animation.PlayRoyalRise(royalCastle);
        }

        /// <summary>조립 모델대로 땅과 기물을 다시 만들고, 새로 놓이거나 바뀐 기물에 연출을 걸며 성벽과 왕성을 제자리에 둔다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="hostiles">포탑·병사가 노릴 상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원, 막사가 병사를 넣고 뺀다</param>
        /// <param name="isPlayingEffects">새 기물에 설치 연출을 걸지 (적 성은 대결을 시작할 때 솟는다)</param>
        public void Rebuild(CastleLayout layout, List<Entity> hostiles, List<Entity> allies, bool isPlayingEffects)
        {
            Layout = layout;
            Hostiles = hostiles;
            ResetGenerated();
            CreateArmy(hostiles, allies);
            CombatStats.Bind(layout, Army);
            GroundBuilder.Build(faction.Ground, layout, generated);
            Lineup.Set(CreateBodies());
            PlaceRoyalWall();
            bool isBuilt = Animation.Bind(layout, Bodies, isPlayingEffects);
            if (royalCastle != null)
            {
                PlaceRoyalCastle();
                if (isBuilt) Animation.PlayRoyalPunch(royalCastle);
            }
            SetFiring(isFiring);
        }

        /// <summary>기물을 모두 비우고 성벽을 가득 채운다.</summary>
        public void ClearParts()
        {
            Lineup.Set(Array.Empty<PartBody>());
            Castle.Refill();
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
            Army = new UnitArmy(visual.UnitPrefab, Castle, Lineup, hostiles, allies, Layout.EffectBank, TriggerEventQueue) { HpScale = UnitHpScale };
            Army.OnUnitDamaged += HandleUnitDamaged;
        }

        /// <summary>기물마다 칸 가운데에 몸을 세운다.</summary>
        /// <returns>새로 세운 기물의 몸</returns>
        private List<PartBody> CreateBodies()
        {
            List<PartBody> bodies = new List<PartBody>();
            foreach (PlacedPart part in Layout.Placed)
            {
                Vector2 center = part.Position + new Vector2(part.Size.x - 1, part.Size.y - 1) * 0.5f;
                PartBody body = partFactory.Create(part, generated, CastleGrid.CellToLocal(Layout, center, CastleGrid.GROUND_TOP));
                bodies.Add(body);
            }
            return bodies;
        }

        #endregion

        #region 싸움

        /// <summary>줄 설 병사를 내보내고 쓰러진 병사를 치우며, 성벽이 절반이 되었으면 반격한다.</summary>
        private void Update()
        {
            Army?.Tick();
            if (!isCounterReady) return;
            isCounterReady = false;
            if (isFiring) CounterAttack();
        }

        /// <summary>성문 앞의 적 병사를 밀어내고 모든 막사가 지원군을 바로 내보낸다.</summary>
        private void CounterAttack()
        {
            foreach (Entity hostile in Hostiles)
                if (hostile is Unit unit && UnitArmy.IsFighting(unit) && Mathf.Abs(unit.Position.x - Castle.FrontEdge.x) <= COUNTER_RANGE) unit.Push(COUNTER_PUSH);
            foreach (PartBody body in Bodies) if (body.PartAction is Barracks barracks) barracks.SendReinforcements();
        }

        /// <summary>능력의 폭발 VFX를 틀고 잠시 뒤 치운다.</summary>
        /// <param name="prefab">폭발 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <param name="point">터질 자리</param>
        public void PlayBlast(GameObject prefab, float scale, Vector3 point)
        {
            GameObject vfx = Instantiate(prefab, point, Quaternion.identity);
            vfx.transform.localScale *= scale;
            ParticleSystem particle = vfx.GetComponentInChildren<ParticleSystem>();
            if (particle != null) particle.Play(true);
            Destroy(vfx, BLAST_LIFETIME);
            OnBlasted?.Invoke(prefab, scale, point);
        }

        /// <summary>성문을 연다.</summary>
        public void OpenGate()
        {
            royalWall.OpenGate();
        }

        /// <summary>성문을 열고 모든 막사의 부대를 성 앞에 줄 세운다.</summary>
        public void Muster()
        {
            OpenGate();
            foreach (PartBody body in Bodies) if (body.PartAction is Barracks barracks) barracks.Muster();
            Army.Muster();
        }

        /// <summary>줄 선 부대를 돌격시키고 포탑을 쏘게 한다.</summary>
        public void Charge()
        {
            SetFiring(true);
            Army.Charge();
        }

        /// <summary>모든 기물이 싸울지 정하고, 멈추면 성문을 닫고 병사와 날아가던 투사체를 치운다.</summary>
        /// <param name="isOn">싸울지</param>
        public void SetFiring(bool isOn)
        {
            isFiring = isOn;
            foreach (PartBody body in Bodies) body.PartAction?.SetActive(isOn);
            if (isOn) return;
            royalWall?.CloseGate();
            Army?.Clear();
            foreach (PartBody body in Bodies) body.PartAction?.Cancel();
        }

        /// <summary>패시브를 다시 걸고 부대와 성벽을 대결 전으로 되돌린다.</summary>
        public void Refill()
        {
            if (Layout != null) Layout.EffectBank.RefreshPassives(Layout.Board);
            Army?.Refill(ExpectHp());
            Castle.Refill();
        }

        /// <summary>대결을 시작하면 부대가 가질 체력을 셈한다, 막사가 없으면 0이다.</summary>
        /// <returns>병사들의 체력 합</returns>
        private double ExpectHp()
        {
            double sum = 0d;
            foreach (PartBody body in Bodies)
                if (body.PartAction is Barracks barracks) sum += barracks.GetCombatStats().GetValue(EStatType.MaxHp) * Barracks.CountSquad(body.EffectAccount.UnitPiece, body.EffectAccount);
            return sum * UnitHpScale;
        }

        /// <summary>기물의 몸을 찾는다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>기물 몸, 없으면 null</returns>
        public PartBody FindBody(PlacedPart part)
        {
            return Lineup.Find(part);
        }

        #endregion

        #region 성에서 온 알림

        /// <summary>체력을 가득 채우면 포탑과 병사의 스탯을 다시 건다.</summary>
        private void HandleRefilled()
        {
            if (Layout != null) CombatStats.RefreshActions();
        }

        /// <summary>성벽 체력이 바뀌면 기물이 그을린 정도를 맞춘다.</summary>
        private void HandleHpChanged()
        {
            if (Layout == null || Castle.MaxHp <= 0d) return;
            float hpRatio = (float)(Castle.Hp / Castle.MaxHp);
            Animation.SetScorch(hpRatio);
            royalWall.ShowDamage(hpRatio);
        }

        /// <summary>성벽이 처음 절반이 되면 다음 갱신 때 반격하게 한다 (피해를 나누는 도중에 병사를 늘리지 않는다).</summary>
        private void HandleHalved()
        {
            isCounterReady = true;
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

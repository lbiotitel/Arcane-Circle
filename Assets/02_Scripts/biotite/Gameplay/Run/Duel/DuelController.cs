using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Combat;
using Currencies;
using DG.Tweening;
using Stats;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 마차 대결 한 판: 두 진영의 전투원 목록을 들고, 매칭된 적 마차를 오른쪽에 세워 나란히 달리게 하고, 싸움을 켜고 끄며 맞은 연출을 띄우고 준 피해를 모은다
    public class DuelController : MonoBehaviour
    {
        [SerializeField] private WagonController enemyWagonController;    // 적 마차 모형·포탑·막사
        [SerializeField] private Wagon enemyWagon;         // 적 마차 전투 개체
        public WagonController EnemyWagonController => enemyWagonController;
        public Wagon EnemyWagon => enemyWagon;

        [SerializeField, Min(1f)] private float prepDistance = 16f;   // 적 마차가 나타나는 오른쪽 화면 밖 거리 (m)
        [SerializeField, Min(1f)] private float closeSpeed = 3f;       // 출발 뒤 옆 자리로 옮겨 가는 속도 (m/초)
        private Vector3 lane;   // 적 마차가 싸울 때 달리는 옆 자리
        public FactionData EnemyFaction => enemyFaction;   // 이번 적 종족, 세우기 전이면 null
        public WagonLayout EnemyLayout { get; private set; }   // 이번 적 마차 조립 모델

        [SerializeField] private DamageTextSpawner damageText;   // 요새·기물·병사가 받은 피해 숫자
        [SerializeField] private DuelStormView storm;            // 두 요새가 닳을 때 덮치는 토네이도

        private const float WRECK_BEHIND = 35f;       // 부서진 마차가 뒤로 처지는 거리 (m)
        private const float WRECK_DURATION = 1.6f;    // 부서진 마차가 뒤로 처지는 시간 (초)

        private WagonController playerWagonController;
        private bool sharing;   // 이어진 상대 기물에 피해를 나눠 주는 중인지
        private Wagon playerWagon;
        private FactionData playerFaction;   // 종족 특성
        private FactionData enemyFaction;
        private WagonData wagonData;   // 두 마차가 같이 쓰는 초기 스탯
        private RunMapData map;        // 옆 자리 간격·체력 배율
        private readonly object hpSource = new object();

        private readonly List<Entity> playerSide = new List<Entity>();
        private readonly List<Entity> enemySide = new List<Entity>();
        public List<Entity> PlayerSide => playerSide;   // 플레이어 마차와 살아 있는 병사
        public List<Entity> EnemySide => enemySide;     // 적 마차와 살아 있는 병사, 적이 없으면 빔

        public Vector3 Center => playerWagonController.transform.position + Vector3.right * (map.LaneGap * 0.5f);   // 두 마차 가운데
        public float Width => map.LaneGap + playerWagonController.ViewReach + enemyWagonController.ViewReach;                 // 두 마차를 다리·바퀴까지 감싸는 폭 (m)

        private readonly DuelTally tally = new DuelTally();
        public DuelTally Tally => tally;   // 이번(준비 중이면 지난) 대결에서 우리 기물이 준 피해

        private DuelEventQueue duelEventQueue;         // 두 마차와 명중이 사건을 넣는 줄
        private TriggerRunner triggerRunner;   // 두 마차의 기물 능력과 종족 특성를 발동한다
        private DuelTeam playerTeam;
        private DuelTeam enemyTeam;
        private CurrencyContainer wallet;   // 능력이 골드를 얻거나 쓸 플레이어 지갑

        private const float GROWTH_START = 10f;       // 이 시간부터 양쪽이 받는 피해가 커진다 (초)
        private const double GROWTH_RATE = 0.05d;     // 그 뒤 1초마다 커지는 비율
        private const float WEAR_START = 45f;         // 이 시간부터 1초마다 두 요새가 함께 닳는다 (초)
        private const double WEAR_STEP = 0.02d;       // 닳을 때마다 더 커지는 비율 (최대 체력 기준)
        private int worn;        // 이번 대결에서 닳은 횟수
        private bool fighting;
        public bool IsFighting => fighting;
        public bool IsSeated => playerWagonController.Animation.IsSettled && enemyWagonController.Animation.IsSettled;   // 앉히기 시작한 뒤 둘 다 앉아 문을 열었는지
        public float Clock => triggerRunner.Clock;   // 싸우기 시작하고 지난 시간 (초)

        public event Action OnEnemyWrecked;   // 적 마차 체력이 0이 됨
        public event Action<PlacedPart, TriggerAbility> OnPartActed;   // 우리 기물의 능력이 발동함 (기물, 능력)

        #region 준비와 정리

        /// <summary>플레이어 마차와 공용 스탯·맵 규칙을 받아 진영을 만들고 적 마차를 치워 둔다.</summary>
        /// <param name="wagonController">플레이어 마차 모형</param>
        /// <param name="wagon">플레이어 마차 전투 개체</param>
        /// <param name="faction">플레이어 종족</param>
        /// <param name="data">마차 초기 스탯</param>
        /// <param name="map">판 규칙 (옆 자리 간격·체력 배율)</param>
        /// <param name="road">적 마차 바퀴도 굴릴 배경</param>
        /// <param name="purse">플레이어 지갑</param>
        /// <param name="duelEventQueue">플레이어 마차와 함께 쓸 사건 줄</param>
        public void Init(WagonController wagonController, Wagon wagon, FactionData faction, WagonData data, RunMapData map, RunnerTreadmill road, CurrencyContainer purse, DuelEventQueue duelEventQueue)
        {
            this.duelEventQueue = duelEventQueue;
            triggerRunner = new TriggerRunner(duelEventQueue);
            wallet = purse;
            playerWagonController = wagonController;
            playerWagon = wagon;
            playerFaction = faction;
            wagonData = data;
            this.map = map;
            playerSide.Add(playerWagon);
            ScaleHp(playerWagon);
            playerWagon.OnStruck += HandlePlayerStruck;
            playerWagon.OnReflected += HandleReflected;
            enemyWagon.OnReflected += HandleReflected;
            enemyWagon.OnStruck += HandleEnemyStruck;
            enemyWagon.OnDied += HandleEnemyDied;
            enemyWagonController.OnUnitDamaged += HandleEnemyUnitDamaged;
            playerWagonController.OnUnitDamaged += HandlePlayerUnitDamaged;
            triggerRunner.OnFired += HandleAbilityFired;
            playerWagon.Lineup.FrontSide = 1f;
            enemyWagon.Lineup.FrontSide = -1f;
            enemyWagonController.Init(road, duelEventQueue, EDuelSide.Enemy);
            playerWagon.OnPartBroken += HandlePlayerPartChanged;   // 그 마차가 자기 보너스를 다시 건 다음에 불리게 Init 뒤에 구독한다
            playerWagon.OnPartRevived += HandlePlayerPartChanged;
            enemyWagon.OnPartBroken += HandleEnemyPartChanged;
            enemyWagon.OnPartRevived += HandleEnemyPartChanged;
            Clear();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (playerWagon != null)
            {
                playerWagon.OnStruck -= HandlePlayerStruck;
                playerWagon.OnReflected -= HandleReflected;
                playerWagon.OnPartBroken -= HandlePlayerPartChanged;
                playerWagon.OnPartRevived -= HandlePlayerPartChanged;
            }
            if (playerWagonController != null)
            {
                playerWagonController.OnUnitDamaged -= HandlePlayerUnitDamaged;
            }
            if (enemyWagonController != null)
            {
                enemyWagonController.OnUnitDamaged -= HandleEnemyUnitDamaged;
            }
            if (enemyWagon == null) return;
            enemyWagon.OnStruck -= HandleEnemyStruck;
            enemyWagon.OnReflected -= HandleReflected;
            enemyWagon.OnPartBroken -= HandleEnemyPartChanged;
            enemyWagon.OnPartRevived -= HandleEnemyPartChanged;
            enemyWagon.OnDied -= HandleEnemyDied;
        }

        /// <summary>적 마차를 치운다 (병사는 싸움을 끌 때 막사가 치운다).</summary>
        public void Clear()
        {
            enemyWagonController.gameObject.SetActive(false);
            enemySide.Clear();
            if (storm != null) storm.Stop();
        }

        /// <summary>마차 최대 체력에 대결 체력 배율을 건다.</summary>
        /// <param name="wagon">마차</param>
        private void ScaleHp(Wagon wagon)
        {
            wagon.Stats.AddModifier(new StatModifier(EStatType.MaxHp, EStatModType.PercentMult, map.HpScale - 1d), hpSource);
        }

        #endregion

        #region 대결 진행

        /// <summary>싸우는 중이면 기물 능력을 돌리고, 시간이 갈수록 피해를 키우며, 오래 끌면 두 요새를 함께 닳게 한다 (같이 부서지면 우리가 이긴다).</summary>
        private void Update()
        {
            if (!fighting) return;
            triggerRunner.Tick(Time.deltaTime);
            double rate = GetDamageScale(triggerRunner.Clock);
            playerWagon.DamageScale = rate;
            enemyWagon.DamageScale = rate;
            if (!fighting || worn >= GetWearCount(triggerRunner.Clock)) return;
            worn++;
            if (worn == 1 && storm != null) storm.Begin(playerWagon, enemyWagon);
            enemyWagon.Wear(GetWearRatio(worn));
            if (fighting) playerWagon.Wear(GetWearRatio(worn));
        }

        /// <summary>두 마차의 포탑·막사·체력 재생·기물 능력을 켜거나 끈다. 켤 때 준 피해를 새로 센다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFighting(bool on)
        {
            if (on) tally.Clear();
            fighting = on;
            worn = 0;
            playerWagon.DamageScale = 1d;   // 지난 대결에서 커진 배율을 되돌린다
            enemyWagon.DamageScale = 1d;
            playerWagonController.SetFiring(on);
            enemyWagonController.SetFiring(on);
            playerWagon.SetRegenerating(on);
            enemyWagon.SetRegenerating(on);
            if (!on)
            {
                triggerRunner.End();
                if (storm != null) storm.Stop();
                return;
            }
            playerTeam = new DuelTeam(EDuelSide.Player, playerWagonController.Layout, playerWagonController, new List<PartBody>(playerWagonController.Bodies), playerFaction.Traits, wallet);
            enemyTeam = new DuelTeam(EDuelSide.Enemy, enemyWagonController.Layout, enemyWagonController, new List<PartBody>(enemyWagonController.Bodies), enemyFaction.Traits);
            triggerRunner.Begin(playerTeam, enemyTeam);
        }

        /// <summary>대결 시간에 따라 받는 피해에 곱할 배율을 구한다.</summary>
        /// <param name="clock">대결이 시작되고 지난 시간 (초)</param>
        /// <returns>배율 (1부터)</returns>
        public static double GetDamageScale(float clock)
        {
            return 1d + Math.Max(0d, clock - GROWTH_START) * GROWTH_RATE;
        }

        /// <summary>그 시간까지 요새가 닳아야 하는 횟수를 구한다.</summary>
        /// <param name="clock">대결이 시작되고 지난 시간 (초)</param>
        /// <returns>횟수</returns>
        public static int GetWearCount(float clock)
        {
            return Mathf.Max(0, Mathf.FloorToInt(clock - WEAR_START));
        }

        /// <summary>몇 번째로 닳는지에 따라 잃을 최대 체력 비율을 구한다.</summary>
        /// <param name="count">이번 대결에서 닳은 횟수 (1부터)</param>
        /// <returns>최대 체력 비율</returns>
        public static double GetWearRatio(int count)
        {
            return count * WEAR_STEP;
        }

        #endregion

        #region 적 마차 세우고 치우기

        /// <summary>조립 모델대로 적 마차를 플레이어 마차 오른쪽에 같은 방향으로 세운다 (이미 서 있으면 바꾼다).</summary>
        /// <param name="layout">적 마차 조립 모델</param>
        /// <param name="faction">적 종족 (이동 요새·특성)</param>
        public void Raise(WagonLayout layout, FactionData faction)
        {
            enemySide.Clear();
            WagonLayout previous = EnemyLayout;
            EnemyLayout = layout;
            enemyFaction = faction;
            lane = playerWagonController.transform.position + Vector3.right * map.LaneGap;
            enemyWagonController.transform.SetPositionAndRotation(playerWagonController.transform.position + Vector3.right * prepDistance, Quaternion.identity);
            enemyWagonController.gameObject.SetActive(true);
            enemyWagon.Init(wagonData);
            ScaleHp(enemyWagon);
            enemyWagonController.SetFortress(faction.Fortress);
            enemyWagonController.Rebuild(layout, playerSide, enemySide, false);
            new WagonStatApplier(enemyWagon.Stats).Apply(layout);
            enemyWagonController.CombatStats.RefreshActions();
            enemyWagonController.Refill();
            enemySide.Add(enemyWagon);
            if (previous != null) previous.EffectBank.Close(previous.Board);   // 지난 적의 효과는 은행에서 지운다
        }

        /// <summary>적 마차를 옆 자리로 옮긴다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        /// <returns>옆 자리에 닿았는지</returns>
        public bool Approach(float deltaTime)
        {
            enemyWagonController.transform.position = Vector3.MoveTowards(enemyWagonController.transform.position, lane, closeSpeed * deltaTime);
            return enemyWagonController.transform.position == lane;
        }

        /// <summary>두 요새를 앉히기 시작한다.</summary>
        public void SitDown()
        {
            playerWagonController.Animation.SetSeated(true);
            enemyWagonController.Animation.SetSeated(true);
        }

        /// <summary>부서진 적 마차를 그 자리에서 기울인다.</summary>
        public void Collapse()
        {
            enemyWagonController.transform.DORotate(new Vector3(0f, -12f, 14f), WRECK_DURATION * 0.4f).SetEase(Ease.OutBounce).SetLink(gameObject);
        }

        /// <summary>부서진 적 마차를 뒤에 남겨 두고, 다 멀어지면 치운다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        public async UniTask PlayWreckAsync(CancellationToken token)
        {
            Tween wreck = enemyWagonController.transform.DOMoveZ(-WRECK_BEHIND, WRECK_DURATION).SetRelative().SetEase(Ease.InQuad).SetLink(gameObject);
            await UniTask.WaitWhile(() => wreck.IsActive(), cancellationToken: token);
            Clear();
        }

        /// <summary>적 마차가 부서졌음을 알린다.</summary>
        /// <param name="entity">부서진 적 마차</param>
        private void HandleEnemyDied(Entity entity)
        {
            OnEnemyWrecked?.Invoke();
        }

        #endregion

        #region 마차와 병사가 맞았을 때

        /// <summary>플레이어 마차가 맞은 연출을 띄운다.</summary>
        /// <param name="body">맞은 기물, 차체면 null</param>
        /// <param name="result">받은 피해</param>
        /// <param name="broke">그 기물이 부서졌는지</param>
        private void HandlePlayerStruck(PartBody body, DamageResult result, bool broke)
        {
            RaiseHit(EDuelSide.Enemy, body, result, broke);
            PlayHit(playerWagonController, body, result);
        }

        /// <summary>적 마차가 맞은 피해를 모으고 맞은 연출을 띄운다.</summary>
        /// <param name="body">맞은 기물, 차체면 null</param>
        /// <param name="result">받은 피해</param>
        /// <param name="broke">그 기물이 부서졌는지</param>
        private void HandleEnemyStruck(PartBody body, DamageResult result, bool broke)
        {
            Record(result, false);
            RaiseHit(EDuelSide.Player, body, result, broke);
            PlayHit(enemyWagonController, body, result);
        }

        /// <summary>적 병사가 맞은 피해를 모은다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleEnemyUnitDamaged(Entity unit, DamageResult result)
        {
            Record(result, true);
            RaiseHit(EDuelSide.Player, unit as IStatusTarget, result, unit.IsDead);
            if (result.Amount > 0d) damageText.Show(unit.TargetPoint.position, result, small: true);
        }

        /// <summary>우리 병사가 맞으면 적의 명중으로 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">피해 결과</param>
        private void HandlePlayerUnitDamaged(Entity unit, DamageResult result)
        {
            RaiseHit(EDuelSide.Enemy, unit as IStatusTarget, result, unit.IsDead);
            if (result.Amount > 0d) damageText.Show(unit.TargetPoint.position, result, true, true);
        }

        /// <summary>우리 기물이 준 피해면 그 기물 몫으로 더한다.</summary>
        /// <param name="result">적이 받은 피해</param>
        /// <param name="toUnit">적 병사가 받은 피해인지</param>
        private void Record(DamageResult result, bool toUnit)
        {
            if (result.Attacker is IPartAttacker attacker && Owns(playerWagonController, attacker.Part)) tally.Add(attacker.Part, result.Amount, toUnit);
        }

        /// <summary>맞은 기물이나 요새에 맞은 연출을 틀고 맞는 소리를 낸다.</summary>
        /// <param name="wagonController">맞은 마차 모형</param>
        /// <param name="body">맞은 기물, 차체면 null</param>
        /// <param name="result">피해 결과</param>
        private void PlayHit(WagonController wagonController, PartBody body, DamageResult result)
        {
            wagonController.Animation.PlayHit(body, result);
            if (result.Amount > 0d) damageText.Show((body != null ? body.TargetPoint : wagonController.Wagon.TargetPoint).position, result, wagonController == playerWagonController);
            if (result.HitWeight > 0) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_HIT);
        }

        #endregion

        #region 맞은 일을 사건으로 알리기

        /// <summary>맞은 쪽과 때린 쪽의 사건을 알리고 병사 흡혈을 처리하며, 직접 맞은 것이면 가시 피해를 돌려준다 (능력으로 부른 병사의 명중과 빔이 이어 때린 것은 세지 않는다).</summary>
        /// <param name="side">맞힌 편</param>
        /// <param name="target">맞은 병사나 기물, 차체면 null</param>
        /// <param name="result">피해 결과</param>
        /// <param name="killed">이 피해로 쓰러지거나 부서졌는지</param>
        private void RaiseHit(EDuelSide side, IStatusTarget target, DamageResult result, bool killed)
        {
            if (target == null) return;
            EDuelSide hurtSide = side == EDuelSide.Player ? EDuelSide.Enemy : EDuelSide.Player;
            PartBody body = target as PartBody;
            IPartAttacker attacker = result.Attacker as IPartAttacker;
            IStatusTarget striker = attacker?.Striker;
            bool counted = result.HitWeight > 0;
            double dealt = result.Amount * result.HitWeight;   // 빔은 첫 타격에서 한 번 뿜는 피해를 모두 센다
            if (body != null && dealt > 0d) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Hurt, hurtSide, body.Part, body.Position, striker, dealt));
            if (body != null && dealt > 0d) ShareToLink(hurtSide, dealt);
            if (result.IsStatus || attacker == null || !Owns(side == EDuelSide.Player ? playerWagonController : enemyWagonController, attacker.Part)) return;
            Unit dealer = attacker as Unit;
            if (dealer != null) dealer.Leech(result.Amount);
            if (killed) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Killed, side, attacker.Part, target.Position, target, unit: dealer));
            if (killed && target is Unit flyer && flyer.IsAirborne) duelEventQueue.Enqueue(new DuelEvent(ETrigger.AirKilled, side, attacker.Part, target.Position, target, unit: dealer));
            if (counted && body != null) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Struck, hurtSide, body.Part, body.Position, striker));
            if (dealer == null || dealer.Piece == dealer.EffectAccount.UnitPiece)
            {
                if (counted) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Hit, side, attacker.Part, target.Position, target, dealt, unit: dealer));
                if (counted && result.IsCritical) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Critical, side, attacker.Part, target.Position, target, unit: dealer));
                if (killed && body != null) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Destroyed, side, attacker.Part, target.Position, target, unit: dealer));
            }
            if (counted) DealThorns(hurtSide, target, striker);
        }

        /// <summary>그 마차에 놓인 기물인지 확인한다 (매혹된 병사가 같은 편과 싸운 것을 가려낸다).</summary>
        /// <param name="wagonController">마차 모형</param>
        /// <param name="part">때린 기물</param>
        /// <returns>놓여 있는지</returns>
        private static bool Owns(WagonController wagonController, PlacedPart part)
        {
            return wagonController.Layout.Placed.Contains(part);
        }

        /// <summary>맞은 편이 받은 피해 일부를 나눠 받는 상태이상이 걸린 상대 기물에게 준다 (나눈 피해는 다시 나누지 않는다).</summary>
        /// <param name="side">피해를 받은 편</param>
        /// <param name="amount">받은 피해</param>
        private void ShareToLink(EDuelSide side, double amount)
        {
            if (sharing) return;
            Wagon other = (side == EDuelSide.Player ? enemyWagonController : playerWagonController).Wagon;
            sharing = true;
            foreach (PartBody linked in other.Lineup.All)
            {
                double ratio = linked.Stats.GetValue(EStatType.DamageShare);
                if (linked.Hp > 0d && ratio > 0d) linked.TakeDamage(DamageContext.Fixed(amount * ratio, null));
            }
            sharing = false;
        }

        /// <summary>맞은 기물의 가시로 공격자에게 피해를 준다 (가시 피해는 다시 반사되지 않는다).</summary>
        /// <param name="side">맞은 편</param>
        /// <param name="target">맞은 병사나 기물</param>
        /// <param name="striker">공격자의 몸, 폭발이면 null</param>
        private void DealThorns(EDuelSide side, IStatusTarget target, IStatusTarget striker)
        {
            if (!(target is PartBody body)) return;
            PlacedPart owner = body.Part;
            double thorns = body.EffectAccount.Thorns;
            if (body.Shield > 0d) thorns += body.EffectAccount.Get(EStatType.ShieldThorns);
            if (thorns <= 0d || !(striker is IDamageable victim) || !striker.IsTargetable) return;
            victim.TakeDamage(DamageContext.Fixed(thorns, owner));
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.ThornsDealt, side, owner, target.Position, striker, thorns));
        }

        /// <summary>막은 공격의 피해를 공격자에게 돌려준다.</summary>
        /// <param name="body">막은 기물</param>
        /// <param name="context">막은 공격</param>
        private void HandleReflected(PartBody body, DamageContext context)
        {
            IDamageable striker = (context.Attacker as IPartAttacker)?.Striker as IDamageable;
            if (striker == null) return;
            striker.TakeDamage(new DamageContext(context.Attack, context.SkillMultiplier, context.Grade, context.DamageRate, context.Multiplier, context.CritChance, context.CritDamage, 0d, body.Part, true));
        }

        #endregion

        #region 기물과 능력 알림

        /// <summary>우리 기물이 부서지거나 되살아나면 상대 기물을 보는 적 마차의 패시브를 다시 계산한다.</summary>
        /// <param name="body">부서지거나 되살아난 기물</param>
        private void HandlePlayerPartChanged(PartBody body)
        {
            if (HasRival(enemyWagonController)) enemyWagonController.CombatStats.Refresh();
        }

        /// <summary>적 기물이 부서지거나 되살아나면 상대 기물을 보는 우리 마차의 패시브를 다시 계산한다.</summary>
        /// <param name="body">부서지거나 되살아난 기물</param>
        private void HandleEnemyPartChanged(PartBody body)
        {
            if (HasRival(playerWagonController)) playerWagonController.CombatStats.Refresh();
        }

        /// <summary>그 마차가 상대를 보며 대결하는 중인지 확인한다.</summary>
        /// <param name="wagonController">볼 마차</param>
        /// <returns>대결 중인지</returns>
        private static bool HasRival(WagonController wagonController)
        {
            return wagonController.Layout.EffectBank.RivalOf(wagonController.Layout.Board) != null;
        }

        /// <summary>우리 기물의 능력이 발동했으면 알린다.</summary>
        /// <param name="side">발동한 진영</param>
        /// <param name="part">발동한 기물</param>
        /// <param name="ability">발동한 능력</param>
        private void HandleAbilityFired(EDuelSide side, PlacedPart part, TriggerAbility ability)
        {
            if (side == EDuelSide.Player) OnPartActed?.Invoke(part, ability);
        }

        #endregion
    }
}

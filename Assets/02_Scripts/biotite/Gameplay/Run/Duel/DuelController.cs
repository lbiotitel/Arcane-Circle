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
    // 성 대결 한 판: 두 진영의 전투원 목록을 들고, 매칭된 적 성을 맞은편에 세우고, 부대를 줄 세워 돌격시키며 맞은 연출을 띄우고 준 피해를 모은다
    public class DuelController : MonoBehaviour
    {
        [SerializeField] private WagonController enemyWagonController;    // 적 성 모형·포탑·막사
        [SerializeField] private Castle enemyCastle;         // 적 성 전투 개체
        public WagonController EnemyWagonController => enemyWagonController;
        public Castle EnemyWagon => enemyCastle;

        public FactionData EnemyFaction => enemyFaction;   // 이번 적 종족, 세우기 전이면 null
        public WagonLayout EnemyLayout { get; private set; }   // 이번 적 성 조립 모델

        [SerializeField] private DuelStormView storm;            // 두 성이 닳을 때 덮치는 토네이도

        private const float LINE_UP_LIMIT = 12f;     // 줄을 다 못 서도 돌격할 때까지 기다리는 한도 (초)
        private const float HOLD_TIME = 1f;          // 줄을 다 서고 돌격할 때까지 (초)
        private const float COLLAPSE_DEPTH = 4f;     // 무너진 성이 땅으로 가라앉는 깊이 (m)
        private const float COLLAPSE_DURATION = 1.6f;   // 무너진 성이 가라앉는 시간 (초)

        private WagonController playerWagonController;
        private bool sharing;   // 이어진 상대 병사에 피해를 나눠 주는 중인지
        private Castle playerCastle;
        private FactionData playerFaction;   // 종족 특성
        private FactionData enemyFaction;
        private WagonData wagonData;   // 두 성이 같이 쓰는 초기 스탯
        private RunMapData map;        // 두 성 간격·체력 배율

        private readonly List<Entity> playerSide = new List<Entity>();
        private readonly List<Entity> enemySide = new List<Entity>();
        public List<Entity> PlayerSide => playerSide;   // 플레이어 성과 살아 있는 병사
        public List<Entity> EnemySide => enemySide;     // 적 성과 살아 있는 병사, 적이 없으면 빔

        public Vector3 Center => playerWagonController.transform.position + Vector3.right * (map.LaneGap * 0.5f);   // 두 성 가운데
        public float Width => map.LaneGap + playerWagonController.Reach + enemyWagonController.Reach;   // 두 성을 땅 끝까지 감싸는 폭 (m)

        private readonly DuelTally tally = new DuelTally();
        public DuelTally Tally => tally;   // 이번(준비 중이면 지난) 대결에서 우리 기물이 준 피해

        private DuelEventQueue duelEventQueue;         // 두 성과 명중이 사건을 넣는 줄
        private TriggerRunner triggerRunner;   // 두 성의 기물 능력과 종족 특성을 발동한다
        private DuelTeam playerTeam;
        private DuelTeam enemyTeam;
        private CurrencyContainer wallet;   // 능력이 골드를 얻거나 쓸 플레이어 지갑

        private const float GROWTH_START = 10f;       // 이 시간부터 양쪽이 받는 피해가 커진다 (초)
        private const double GROWTH_RATE = 0.05d;     // 그 뒤 1초마다 커지는 비율
        private const float WEAR_START = 45f;         // 이 시간부터 1초마다 두 부대가 함께 닳는다 (초)
        private const double WEAR_STEP = 0.02d;       // 닳을 때마다 더 커지는 비율 (최대 체력 기준)
        private int worn;        // 이번 대결에서 닳은 횟수
        private const float SUMMON_END = 40f;         // 이 시간부터 능력으로 병사가 새로 나오지 않는다 (초)
        private const float JUDGE_DELAY = 0.6f;       // 전멸한 뒤 되살아날 틈 (초)
        private float fallenTime;   // 한쪽이 전멸한 채 지난 시간 (초)
        private bool isMustering;   // 줄 서는 중인지
        private bool isFighting;    // 돌격해 싸우는 중인지
        public bool IsFighting => isFighting;
        public bool IsLinedUp => playerWagonController.Army.IsLinedUp && enemyWagonController.Army.IsLinedUp;   // 두 성의 병사가 모두 줄을 섰는지
        public bool IsSeated => IsLinedUp;   // hoon의 SimRunner가 읽어 남겨 둔 이름
        public float Clock => triggerRunner.Clock;   // 돌격하고 지난 시간 (초)

        public event Action<EDuelOutcome> OnDecided;   // 한쪽 부대가 전멸해 승패가 정해짐
        public event Action<PlacedPart, TriggerAbility> OnPartActed;   // 우리 기물의 능력이 발동함 (기물, 능력)

        #region 준비와 정리

        /// <summary>플레이어 성과 공용 스탯·맵 규칙을 받아 진영을 만들고 적 성을 치워 둔다.</summary>
        /// <param name="wagonController">플레이어 성 모형</param>
        /// <param name="castle">플레이어 성 전투 개체</param>
        /// <param name="faction">플레이어 종족</param>
        /// <param name="data">성 초기 스탯</param>
        /// <param name="map">판 규칙 (두 성 간격·체력 배율)</param>
        /// <param name="purse">플레이어 지갑</param>
        /// <param name="duelEventQueue">플레이어 성과 함께 쓸 사건 줄</param>
        public void Init(WagonController wagonController, Castle castle, FactionData faction, WagonData data, RunMapData map, CurrencyContainer purse, DuelEventQueue duelEventQueue)
        {
            this.duelEventQueue = duelEventQueue;
            triggerRunner = new TriggerRunner(duelEventQueue);
            wallet = purse;
            playerWagonController = wagonController;
            playerCastle = castle;
            playerFaction = faction;
            wagonData = data;
            this.map = map;
            playerSide.Add(playerCastle);
            playerCastle.HpScale = map.HpScale;
            enemyWagonController.OnUnitDamaged += HandleEnemyUnitDamaged;
            playerWagonController.OnUnitDamaged += HandlePlayerUnitDamaged;
            triggerRunner.OnFired += HandleAbilityFired;
            playerCastle.Lineup.FrontSide = 1f;
            enemyCastle.Lineup.FrontSide = -1f;
            enemyWagonController.Init(duelEventQueue, EDuelSide.Enemy);
            Clear();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (playerWagonController != null)
            {
                playerWagonController.OnUnitDamaged -= HandlePlayerUnitDamaged;
            }
            if (enemyWagonController != null)
            {
                enemyWagonController.OnUnitDamaged -= HandleEnemyUnitDamaged;
            }
        }

        /// <summary>적 성을 치운다 (병사는 싸움을 끌 때 막사가 치운다).</summary>
        public void Clear()
        {
            enemyWagonController.gameObject.SetActive(false);
            enemySide.Clear();
            if (storm != null) storm.Stop();
        }

        #endregion

        #region 대결 진행

        /// <summary>줄 서는 동안은 사건만 처리하고, 싸우는 중이면 능력을 돌리며 시간이 갈수록 피해를 키우고 승패를 본다.</summary>
        private void Update()
        {
            if (isMustering) triggerRunner.TickWaiting(Time.deltaTime);
            if (!isFighting) return;
            triggerRunner.Tick(Time.deltaTime);
            TickPressure(triggerRunner.Clock);
            Judge(Time.deltaTime);
        }

        /// <summary>오래 끌수록 병사가 받는 피해를 키우고, 정해진 시간부터 새 병사를 막고 두 부대를 함께 닳게 한다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        private void TickPressure(float clock)
        {
            double rate = GetDamageScale(clock);
            playerCastle.DamageScale = rate;
            enemyCastle.DamageScale = rate;
            if (clock >= SUMMON_END)
            {
                playerWagonController.Army.CloseSummons();
                enemyWagonController.Army.CloseSummons();
            }
            if (worn >= GetWearCount(clock)) return;
            worn++;
            if (worn == 1 && storm != null) storm.Begin(playerCastle, enemyCastle);
            enemyWagonController.Army.Wear(GetWearRatio(worn));
            playerWagonController.Army.Wear(GetWearRatio(worn));
        }

        /// <summary>한쪽이라도 싸울 병사가 없으면 되살아날 틈을 준 뒤 결과를 알린다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        private void Judge(float deltaTime)
        {
            bool isPlayerStanding = playerWagonController.Army.IsStanding;
            bool isEnemyStanding = enemyWagonController.Army.IsStanding;
            fallenTime = isPlayerStanding && isEnemyStanding ? 0f : fallenTime + deltaTime;
            if (fallenTime < JUDGE_DELAY) return;
            EDuelOutcome outcome = isPlayerStanding ? EDuelOutcome.Win : isEnemyStanding ? EDuelOutcome.Lose : EDuelOutcome.Draw;
            OnDecided?.Invoke(outcome);
        }


        /// <summary>대결 시작 능력을 내고 두 성의 부대를 줄 세운 뒤, 다 서면 잠시 멈췄다가 돌격시킨다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        public async UniTask MusterAsync(CancellationToken token)
        {
            tally.Clear();
            playerTeam = new DuelTeam(EDuelSide.Player, playerWagonController.Layout, playerWagonController, new List<PartBody>(playerWagonController.Bodies), playerFaction.Traits, wallet);
            enemyTeam = new DuelTeam(EDuelSide.Enemy, enemyWagonController.Layout, enemyWagonController, new List<PartBody>(enemyWagonController.Bodies), enemyFaction.Traits);
            isMustering = true;
            triggerRunner.Begin(playerTeam, enemyTeam);
            triggerRunner.TickWaiting(DuelEventQueue.CHAIN_DELAY);   // 병사 수를 바꾸는 시작 능력이 부대보다 먼저 나온다
            playerWagonController.Muster();
            enemyWagonController.Muster();
            for (float waited = 0f; !IsLinedUp && waited < LINE_UP_LIMIT; waited += Time.deltaTime) await UniTask.Yield(token);
            if (!isMustering) return;   // 줄 서는 동안 한쪽이 무너졌다
            triggerRunner.Announce(ETrigger.LinedUp);
            await UniTask.Delay(TimeSpan.FromSeconds(HOLD_TIME), cancellationToken: token);
            if (isMustering) Charge();
        }

        /// <summary>두 성의 부대를 돌격시키고 포탑과 체력 재생을 켠다.</summary>
        private void Charge()
        {
            isMustering = false;
            isFighting = true;
            playerCastle.SetRegenerating(true);
            enemyCastle.SetRegenerating(true);
            playerWagonController.Charge();
            enemyWagonController.Charge();
            triggerRunner.Announce(ETrigger.Charged);
        }

        /// <summary>싸움을 멈추고 병사·투사체·폭풍을 치우며 커진 피해 배율을 되돌린다.</summary>
        public void StopFighting()
        {
            if (isFighting) triggerRunner.Finish();
            isMustering = false;
            isFighting = false;
            worn = 0;
            fallenTime = 0f;
            playerCastle.DamageScale = 1d;
            enemyCastle.DamageScale = 1d;
            playerWagonController.SetFiring(false);
            enemyWagonController.SetFiring(false);
            playerCastle.SetRegenerating(false);
            enemyCastle.SetRegenerating(false);
            triggerRunner.End();
            if (storm != null) storm.Stop();
        }

        /// <summary>대결 시간에 따라 받는 피해에 곱할 배율을 구한다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        /// <returns>배율 (1부터)</returns>
        public static double GetDamageScale(float clock)
        {
            return 1d + Math.Max(0d, clock - GROWTH_START) * GROWTH_RATE;
        }

        /// <summary>그 시간까지 부대가 닳아야 하는 횟수를 구한다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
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

        #region 적 성 세우고 치우기

        /// <summary>조립 모델대로 적 성을 플레이어 성 맞은편에 세운다 (이미 서 있으면 바꾼다).</summary>
        /// <param name="layout">적 성 조립 모델</param>
        /// <param name="faction">적 종족 (땅·특성)</param>
        public void Raise(WagonLayout layout, FactionData faction)
        {
            enemySide.Clear();
            WagonLayout previous = EnemyLayout;
            EnemyLayout = layout;
            enemyFaction = faction;
            enemyWagonController.transform.SetPositionAndRotation(playerWagonController.transform.position + Vector3.right * map.LaneGap, Quaternion.identity);
            enemyWagonController.gameObject.SetActive(true);
            enemyCastle.Init(wagonData);
            enemyCastle.HpScale = map.HpScale;
            enemyWagonController.SetFaction(faction);
            enemyWagonController.Rebuild(layout, playerSide, enemySide, false);
            new CastleStatApplier(enemyCastle.Stats).Apply(layout);
            enemyWagonController.CombatStats.RefreshActions();
            enemyWagonController.Refill();
            enemySide.Add(enemyCastle);
            if (previous != null) previous.EffectBank.Close(previous.Board);   // 지난 적의 효과는 은행에서 지운다
        }

        /// <summary>적 성의 기물과 왕성을 땅에서 솟아오르게 한다.</summary>
        public void PlayEnemyRise()
        {
            enemyWagonController.Animation.PlayRise();
            enemyWagonController.RaiseRoyalCastle();
        }

        /// <summary>무너진 적 성을 땅으로 가라앉히고 치운다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        public async UniTask PlayCollapseAsync(CancellationToken token)
        {
            Transform fallen = enemyWagonController.transform;
            Tween collapse = fallen.DOMoveY(-COLLAPSE_DEPTH, COLLAPSE_DURATION).SetRelative().SetEase(Ease.InQuad).SetLink(gameObject);
            await UniTask.WaitWhile(() => collapse.IsActive(), cancellationToken: token);
            Clear();
        }

        #endregion

        #region 병사가 맞았을 때

        /// <summary>적 병사가 맞은 피해를 모은다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleEnemyUnitDamaged(Entity unit, DamageResult result)
        {
            Unit victim = (Unit)unit;
            Record(result);
            RaiseUnitHurt(EDuelSide.Enemy, victim, result);
            RaiseHit(EDuelSide.Player, victim, result);
            PlayHitSound(result);
        }

        /// <summary>우리 병사가 맞으면 적의 명중으로 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">피해 결과</param>
        private void HandlePlayerUnitDamaged(Entity unit, DamageResult result)
        {
            Unit victim = (Unit)unit;
            RaiseUnitHurt(EDuelSide.Player, victim, result);
            RaiseHit(EDuelSide.Enemy, victim, result);
            PlayHitSound(result);
        }

        /// <summary>병사가 받은 피해를 알린다.</summary>
        /// <param name="side">맞은 진영</param>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">피해</param>
        private void RaiseUnitHurt(EDuelSide side, Unit unit, DamageResult result)
        {
            if (result.Amount > 0d) duelEventQueue.Enqueue(new DuelEvent(ETrigger.UnitHurt, side, unit.Part, unit.Position, unit, result.Amount));
        }

        /// <summary>우리 기물이 준 피해면 그 기물 몫으로 더한다.</summary>
        /// <param name="result">적 병사가 받은 피해</param>
        private void Record(DamageResult result)
        {
            if (result.Attacker is IPartAttacker attacker && Owns(playerWagonController, attacker.Part)) tally.Add(attacker.Part, result.Amount, attacker is Unit);
        }

        /// <summary>직접 맞았으면 맞는 소리를 낸다.</summary>
        /// <param name="result">피해 결과</param>
        private static void PlayHitSound(DamageResult result)
        {
            if (result.HitWeight > 0) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_HIT);
        }


        #endregion

        #region 맞은 일을 사건으로 알리기

        /// <summary>맞은 쪽과 때린 쪽의 사건을 알리고 병사 흡혈을 처리하며, 직접 맞은 것이면 가시 피해를 돌려준다 (능력으로 부른 병사의 명중과 빔이 이어 때린 것은 세지 않는다).</summary>
        /// <param name="side">맞힌 편</param>
        /// <param name="target">맞은 병사</param>
        /// <param name="result">피해 결과</param>
        private void RaiseHit(EDuelSide side, Unit target, DamageResult result)
        {
            EDuelSide hurtSide = side == EDuelSide.Player ? EDuelSide.Enemy : EDuelSide.Player;
            IPartAttacker attacker = result.Attacker as IPartAttacker;
            Unit dealer = attacker as Unit;
            bool counted = result.HitWeight > 0;
            double dealt = result.Amount * result.HitWeight;   // 빔은 첫 타격에서 한 번 뿜는 피해를 모두 센다
            if (dealt > 0d) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Hurt, hurtSide, null, target.Position, dealer, dealt, unit: target));
            if (dealt > 0d) ShareToLink(hurtSide, dealt);
            if (result.IsStatus || attacker == null || !Owns(side == EDuelSide.Player ? playerWagonController : enemyWagonController, attacker.Part)) return;
            if (dealer != null) dealer.Leech(result.Amount);
            if (target.IsDead) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Killed, side, attacker.Part, target.Position, target, unit: dealer));
            if (target.IsDead && target.IsAirborne) duelEventQueue.Enqueue(new DuelEvent(ETrigger.AirKilled, side, attacker.Part, target.Position, target, unit: dealer));
            if (!counted) return;
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.Struck, hurtSide, null, target.Position, dealer, unit: target));
            if (dealer == null || dealer.Piece == dealer.EffectAccount.UnitPiece)
            {
                duelEventQueue.Enqueue(new DuelEvent(ETrigger.Hit, side, attacker.Part, target.Position, target, dealt, unit: dealer));
                if (result.IsCritical) duelEventQueue.Enqueue(new DuelEvent(ETrigger.Critical, side, attacker.Part, target.Position, target, unit: dealer));
            }
            DealThorns(hurtSide, target, dealer);
        }


        /// <summary>그 성에 놓인 기물인지 확인한다 (매혹된 병사가 같은 편과 싸운 것을 가려낸다).</summary>
        /// <param name="wagonController">성 모형</param>
        /// <param name="part">때린 기물</param>
        /// <returns>놓여 있는지</returns>
        private static bool Owns(WagonController wagonController, PlacedPart part)
        {
            return wagonController.Layout.Placed.Contains(part);
        }

        /// <summary>맞은 편이 받은 피해 일부를 저주로 이어진 상대 병사에게 준다 (나눈 피해는 다시 나누지 않는다).</summary>
        /// <param name="side">피해를 받은 편</param>
        /// <param name="amount">받은 피해</param>
        private void ShareToLink(EDuelSide side, double amount)
        {
            if (sharing) return;
            UnitArmy other = (side == EDuelSide.Player ? enemyWagonController : playerWagonController).Army;
            sharing = true;
            foreach (Unit linked in new List<Unit>(other.Alive))
            {
                if (!UnitArmy.IsFighting(linked)) continue;
                double ratio = linked.Stats.GetValue(EStatType.DamageShare);
                if (ratio > 0d) linked.TakeDamage(DamageContext.Fixed(amount * ratio, null));
            }
            sharing = false;
        }


        /// <summary>맞은 병사의 성에 있는 가시로 때린 적 병사에게 피해를 준다 (가시 피해는 다시 반사되지 않는다).</summary>
        /// <param name="side">맞은 편</param>
        /// <param name="target">맞은 병사</param>
        /// <param name="striker">때린 병사, 포탑이나 폭발이면 null</param>
        private void DealThorns(EDuelSide side, Unit target, Unit striker)
        {
            if (striker == null || !striker.IsTargetable) return;
            Castle castle = (side == EDuelSide.Player ? playerWagonController : enemyWagonController).Castle;
            double thorns = castle.Thorns + (target.Shield > 0d ? castle.ShieldThorns : 0d);
            if (thorns <= 0d) return;
            striker.TakeDamage(DamageContext.Fixed(thorns, castle.ThornsPart));
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.ThornsDealt, side, castle.ThornsPart, target.Position, striker, thorns));
        }

        #endregion

        #region 능력 알림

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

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
using CastleSystem;

namespace RunSystem
{
    // 성 대결 한 판: 두 진영의 전투원 목록을 들고, 매칭된 적 성을 맞은편에 세우고, 부대를 줄 세워 돌격시키며 맞은 연출을 띄우고 준 피해를 모은다
    public class DuelController : MonoBehaviour
    {
        [SerializeField] private CastleController enemyCastleController;    // 적 성 모형·포탑·막사
        [SerializeField] private Castle enemyCastle;         // 적 성 전투 개체
        public CastleController EnemyCastleController => enemyCastleController;
        public Castle EnemyCastle => enemyCastle;

        public FactionData EnemyFaction => enemyFaction;   // 이번 적 종족, 세우기 전이면 null
        public CastleLayout EnemyLayout { get; private set; }   // 이번 적 성 조립 모델

        private const float LINE_UP_LIMIT = 12f;     // 줄을 다 못 서도 돌격할 때까지 기다리는 한도 (초)
        private const float BLESS_DELAY = 0.1f;      // 줄을 다 섰을 때 나오는 효과가 걸리고 연출하기까지 (초)
        private const float HOLD_TIME = 1.4f;        // 시작 효과를 연출하고 돌격할 때까지 (초)
        [SerializeField] private DamageTextSpawner damageText;   // 병사와 성벽이 받은 피해 숫자
        private StartBlessings startBlessings;       // 대결 시작 효과의 연출
        private const float COLLAPSE_DEPTH = 4f;     // 무너진 성이 땅으로 가라앉는 깊이 (m)
        private const float COLLAPSE_DURATION = 1.6f;   // 무너진 성이 가라앉는 시간 (초)

        private CastleController playerCastleController;
        public CastleController PlayerCastleController => playerCastleController;
        private bool sharing;   // 이어진 상대 병사에 피해를 나눠 주는 중인지
        private Castle playerCastle;
        public Castle PlayerCastle => playerCastle;
        public IReadOnlyList<TriggerAbility> PlayerTraits { get; set; }   // 우리 편에 대결 내내 걸리는 칙령의 능력, 없으면 null
        public IReadOnlyList<TriggerAbility> EnemyTraits { get; set; }    // 적 편에 걸리는 능력, 없으면 null
        private FactionData enemyFaction;
        private RunMapData map;        // 두 성 간격·체력 배율

        private readonly List<Entity> playerSide = new List<Entity>();
        private readonly List<Entity> enemySide = new List<Entity>();
        public List<Entity> PlayerSide => playerSide;   // 플레이어 성과 살아 있는 병사
        public List<Entity> EnemySide => enemySide;     // 적 성과 살아 있는 병사, 적이 없으면 빔

        public Vector3 Center => playerCastleController.transform.position + Vector3.right * (map.LaneGap * 0.5f);   // 두 성 가운데
        public float Width => map.LaneGap + RoyalWall.HALF * 2f;   // 두 성을 성벽 끝까지 감싸는 폭 (m)

        private readonly DuelTally tally = new DuelTally();
        public DuelTally Tally => tally;   // 이번(준비 중이면 지난) 대결에서 우리 기물이 준 피해

        private readonly DuelTally enemyTally = new DuelTally();
        public DuelTally EnemyTally => enemyTally;   // 이번 대결에서 적 기물이 준 피해, 온라인에서 상대에게 돌려준다

        private TriggerEventQueue triggerEventQueue;         // 두 성과 명중이 사건을 넣는 줄
        private TriggerRunner triggerRunner;   // 두 성의 기물 능력과 칙령을 발동한다
        private DuelTeam playerTeam;
        private DuelTeam enemyTeam;
        private CurrencyContainer wallet;   // 능력이 골드를 얻거나 쓸 플레이어 지갑
        public CurrencyContainer EnemyWallet { get; set; }   // 적이 쓸 지갑, 온라인 상대가 아니면 null

        private const float HASTE_START = 30f;     // 이 시간부터 양쪽 기물과 병사가 빨라진다 (초)
        private const double HASTE_GROWTH = 0.05d; // 1초마다 더할 속도 배율
        private const double MAX_HASTE = 2d;       // 가장 빠를 때의 속도 배율

        private const float RAGE_START = 35f;      // 이 시간부터 양쪽 병사의 피해가 불어난다 (초)
        private const double RAGE_GROWTH = 1.1d;   // 1초마다 피해에 곱할 배율
        public bool IsRaging => IsFighting && Clock >= RAGE_START;   // 병사들이 불타며 강해지는 시간인지

        private const float TIME_LIMIT = 120f;     // 이 시간까지 안 끝나면 남은 성벽으로 승패를 가린다 (초)

        private bool isMustering;   // 줄 서는 중인지
        private bool isFighting;    // 돌격해 싸우는 중인지
        private bool isMirrorFighting;    // 남이 계산한 대결이 돌격했는지 (그동안 이 컴포넌트는 꺼져 있다)
        private float mirrorClock;        // 그 대결이 돌격하고 지난 시간 (초)
        private const float STRAY_SHARE = 0.2f;   // 앞줄을 찾을 때 튀어 나갔다고 보고 건너뛸 병사 비율
        private float mirrorFront;        // 그 대결에서 두 편이 맞붙은 자리 (월드 x)
        public bool IsFighting => isFighting || isMirrorFighting;
        public bool IsLinedUp => playerCastleController.Army.IsLinedUp && enemyCastleController.Army.IsLinedUp;   // 두 성의 병사가 모두 줄을 섰는지
        public bool IsSeated => IsLinedUp;   // hoon의 SimRunner가 읽어 남겨 둔 이름
        public float Clock => enabled ? triggerRunner.Clock : mirrorClock;   // 돌격하고 지난 시간 (초)

        public float FrontX => enabled ? FindFront() : mirrorFront;   // 두 편이 맞붙은 자리 (월드 x), 카메라가 따라간다

        public event Action<EDuelOutcome> OnDecided;   // 성벽이 부서져 승패가 정해짐
        public event Action<PlacedPart, TriggerAbility> OnPartActed;   // 우리 기물의 능력이 발동함 (기물, 능력)

        #region 준비와 정리

        /// <summary>플레이어 성과 맵 규칙을 받아 진영을 만들고 적 성을 치워 둔다.</summary>
        /// <param name="castleController">플레이어 성 모형</param>
        /// <param name="castle">플레이어 성 전투 개체</param>
        /// <param name="faction">플레이어 종족</param>
        /// <param name="map">판 규칙 (두 성 간격·체력 배율)</param>
        /// <param name="purse">플레이어 지갑</param>
        /// <param name="triggerEventQueue">플레이어 성과 함께 쓸 사건 줄</param>
        public void Init(CastleController castleController, Castle castle, FactionData faction, RunMapData map, CurrencyContainer purse, TriggerEventQueue triggerEventQueue)
        {
            this.triggerEventQueue = triggerEventQueue;
            triggerRunner = new TriggerRunner(triggerEventQueue);
            wallet = purse;
            playerCastleController = castleController;
            playerCastle = castle;
            this.map = map;
            playerSide.Add(playerCastle);
            playerCastleController.UnitHpScale = map.HpScale;
            enemyCastleController.UnitHpScale = map.HpScale;
            playerCastle.OnDamaged += HandleWallDamaged;
            enemyCastle.OnDamaged += HandleWallDamaged;
            enemyCastleController.OnUnitDamaged += HandleEnemyUnitDamaged;
            playerCastleController.OnUnitDamaged += HandlePlayerUnitDamaged;
            triggerRunner.OnFired += HandleAbilityFired;
            startBlessings = new StartBlessings(Managers.Resource.Get<CastleVisualData>(Defines.Resource.Data.CASTLE_VISUAL).BlessingOrb);
            triggerRunner.OnApplied += HandleAbilityApplied;
            playerCastle.FrontSide = 1f;
            enemyCastle.FrontSide = -1f;
            enemyCastleController.Init(triggerEventQueue, EDuelSide.Enemy);
            Clear();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (playerCastleController != null)
            {
                playerCastleController.OnUnitDamaged -= HandlePlayerUnitDamaged;
                playerCastle.OnDamaged -= HandleWallDamaged;
            }
            if (enemyCastleController != null)
            {
                enemyCastleController.OnUnitDamaged -= HandleEnemyUnitDamaged;
                enemyCastle.OnDamaged -= HandleWallDamaged;
            }
        }

        /// <summary>적 성을 치운다 (병사는 싸움을 끌 때 막사가 치운다).</summary>
        public void Clear()
        {
            enemyCastleController.gameObject.SetActive(false);
            enemySide.Clear();
        }

        #endregion

        #region 대결 진행

        /// <summary>줄 서는 동안은 사건만 처리하고, 싸우는 중이면 능력을 돌리며 오래 끌면 빠르고 강하게 하고 승패를 본다.</summary>
        private void Update()
        {
            if (isMustering) triggerRunner.TickWaiting(Time.deltaTime);
            if (!isFighting) return;
            triggerRunner.Tick(Time.deltaTime);
            TickHaste(triggerRunner.Clock);
            TickRage(triggerRunner.Clock);
            Judge();
        }

        /// <summary>정해진 시간부터 양쪽 막사·포탑·능력·병사를 함께 빠르게 한다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        private void TickHaste(float clock)
        {
            SpreadHaste(GetHaste(clock));
        }

        /// <summary>양쪽 성의 모든 기물에 길어진 대결의 속도 배율을 준다.</summary>
        /// <param name="haste">속도 배율</param>
        private void SpreadHaste(double haste)
        {
            foreach (PartBody body in playerCastleController.Bodies) body.DuelHaste = haste;
            foreach (PartBody body in enemyCastleController.Bodies) body.DuelHaste = haste;
        }

        /// <summary>정해진 시간부터 양쪽 병사의 피해를 함께 불린다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        private void TickRage(float clock)
        {
            double rage = GetRage(clock);
            playerCastleController.Army.Rage = rage;
            enemyCastleController.Army.Rage = rage;
        }

        /// <summary>성벽이 부서졌거나 시간이 다 되었으면 결과를 알린다.</summary>
        private void Judge()
        {
            if (!playerCastle.IsDead && !enemyCastle.IsDead && Clock < TIME_LIMIT) return;
            double playerWall = playerCastle.Hp / playerCastle.MaxHp;
            double enemyWall = enemyCastle.Hp / enemyCastle.MaxHp;
            OnDecided?.Invoke(Decide(playerWall, enemyWall, playerCastleController.Army.LostCount, enemyCastleController.Army.LostCount));
        }

        /// <summary>성벽이 더 남은 쪽을, 같으면 상대 병사를 더 많이 쓰러뜨린 쪽을 이기게 한다.</summary>
        /// <param name="playerWall">우리 성벽의 남은 비율</param>
        /// <param name="enemyWall">적 성벽의 남은 비율</param>
        /// <param name="playerLost">쓰러진 우리 병사 수</param>
        /// <param name="enemyLost">쓰러진 적 병사 수</param>
        /// <returns>결과, 모두 같으면 무승부</returns>
        public static EDuelOutcome Decide(double playerWall, double enemyWall, int playerLost, int enemyLost)
        {
            if (playerWall != enemyWall) return playerWall > enemyWall ? EDuelOutcome.Win : EDuelOutcome.Lose;
            if (enemyLost == playerLost) return EDuelOutcome.Draw;
            return enemyLost > playerLost ? EDuelOutcome.Win : EDuelOutcome.Lose;
        }


        /// <summary>대결 시작 능력을 내고 두 성의 부대를 줄 세운 뒤, 다 서면 잠시 멈췄다가 돌격시킨다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        public async UniTask MusterAsync(CancellationToken token)
        {
            tally.Clear();
            enemyTally.Clear();
            playerTeam = new DuelTeam(EDuelSide.Player, playerCastleController.Layout, playerCastleController, new List<PartBody>(playerCastleController.Bodies), PlayerTraits, wallet);
            enemyTeam = new DuelTeam(EDuelSide.Enemy, enemyCastleController.Layout, enemyCastleController, new List<PartBody>(enemyCastleController.Bodies), EnemyTraits, EnemyWallet);
            startBlessings.Clear();
            isMustering = true;
            triggerRunner.Begin(playerTeam, enemyTeam);
            triggerRunner.TickWaiting(TriggerEventQueue.CHAIN_DELAY);   // 병사 수를 바꾸는 시작 능력이 부대보다 먼저 나온다
            playerCastleController.Muster();
            enemyCastleController.Muster();
            for (float waited = 0f; !IsLinedUp && waited < LINE_UP_LIMIT; waited += Time.deltaTime) await UniTask.Yield(token);
            if (!isMustering) return;   // 줄 서는 동안 한쪽이 무너졌다
            triggerRunner.Announce(ETrigger.LinedUp);
            await UniTask.Delay(TimeSpan.FromSeconds(BLESS_DELAY), cancellationToken: token);
            if (!isMustering) return;
            startBlessings.Play();
            await UniTask.Delay(TimeSpan.FromSeconds(HOLD_TIME), cancellationToken: token);
            if (isMustering) Charge();
        }

        /// <summary>두 성의 부대를 돌격시키고 포탑을 켠다.</summary>
        private void Charge()
        {
            isMustering = false;
            isFighting = true;
            playerCastleController.Charge();
            enemyCastleController.Charge();
            triggerRunner.Announce(ETrigger.Charged);
        }

        /// <summary>싸움을 멈추고 병사와 투사체를 치운다.</summary>
        public void StopFighting()
        {
            if (isFighting) triggerRunner.Finish();
            isMustering = false;
            isFighting = false;
            isMirrorFighting = false;
            enabled = true;
            playerCastleController.SetFiring(false);
            enemyCastleController.SetFiring(false);
            SpreadHaste(1d);
            triggerRunner.End();
        }

        /// <summary>계산을 끄고 남이 계산한 대결을 보이기 시작한다.</summary>
        public void BeginMirror()
        {
            tally.Clear();
            enabled = false;
            mirrorClock = 0f;
            mirrorFront = Center.x;
            playerCastleController.OpenGate();
            enemyCastleController.OpenGate();
        }

        /// <summary>남이 계산한 대결의 진행을 맞춘다.</summary>
        /// <param name="isCharged">돌격했는지</param>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        /// <param name="front">두 편이 맞붙은 자리 (월드 x)</param>
        public void Mirror(bool isCharged, float clock, float front)
        {
            isMirrorFighting = isCharged;
            mirrorClock = clock;
            mirrorFront = front;
        }

        /// <summary>싸우는 병사로 두 편이 맞붙은 자리를 찾는다.</summary>
        /// <returns>맞붙은 자리 (월드 x)</returns>
        private float FindFront()
        {
            float? ours = GetFrontLine(playerCastleController.Army.Alive.Where(UnitArmy.IsFighting).Select(unit => unit.Position.x), false);
            float? enemies = GetFrontLine(enemyCastleController.Army.Alive.Where(UnitArmy.IsFighting).Select(unit => unit.Position.x), true);
            return GetFront(ours, enemies, Center.x);
        }

        /// <summary>한 편의 앞줄을 찾는다, 혼자 튀어 나간 몇 명은 건너뛴다.</summary>
        /// <param name="positions">병사들의 자리 (월드 x)</param>
        /// <param name="isRightSide">왼쪽으로 나아가는 오른쪽 편인지</param>
        /// <returns>앞줄의 자리, 병사가 없으면 null</returns>
        public static float? GetFrontLine(IEnumerable<float> positions, bool isRightSide)
        {
            List<float> line = (isRightSide ? positions.OrderBy(x => x) : positions.OrderByDescending(x => x)).ToList();
            if (line.Count == 0) return null;
            return line[(int)(line.Count * STRAY_SHARE)];
        }

        /// <summary>두 편의 앞줄 사이를 구한다, 한 편뿐이면 그 편의 앞줄을 본다.</summary>
        /// <param name="ours">왼쪽 편의 앞줄, 병사가 없으면 null</param>
        /// <param name="enemies">오른쪽 편의 앞줄, 병사가 없으면 null</param>
        /// <param name="middle">병사가 하나도 없을 때 볼 자리</param>
        /// <returns>맞붙은 자리</returns>
        public static float GetFront(float? ours, float? enemies, float middle)
        {
            if (ours != null && enemies != null) return (ours.Value + enemies.Value) * 0.5f;
            return ours ?? enemies ?? middle;
        }

        /// <summary>그 시간에 기물의 속도에 곱할 배율을 구한다, 정해진 배율까지만 커진다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        /// <returns>속도 배율 (1 이상)</returns>
        public static double GetHaste(float clock)
        {
            return Math.Min(MAX_HASTE, 1d + HASTE_GROWTH * Math.Max(0d, clock - HASTE_START));
        }

        /// <summary>그 시간에 병사의 피해에 곱할 배율을 구한다, 갈수록 빨리 커진다.</summary>
        /// <param name="clock">돌격하고 지난 시간 (초)</param>
        /// <returns>피해 배율 (1 이상)</returns>
        public static double GetRage(float clock)
        {
            return Math.Pow(RAGE_GROWTH, Math.Max(0d, clock - RAGE_START));
        }

        #endregion

        #region 적 성 세우고 치우기

        /// <summary>조립 모델대로 적 성을 플레이어 성 맞은편에 세운다 (이미 서 있으면 바꾼다).</summary>
        /// <param name="layout">적 성 조립 모델</param>
        /// <param name="faction">적 종족 (땅)</param>
        /// <param name="round">판 번호, 두 성벽의 체력을 정한다</param>
        public void Raise(CastleLayout layout, FactionData faction, int round)
        {
            enemySide.Clear();
            CastleLayout previous = EnemyLayout;
            EnemyLayout = layout;
            enemyFaction = faction;
            enemyCastleController.transform.SetPositionAndRotation(playerCastleController.transform.position + Vector3.right * map.LaneGap, Quaternion.identity);
            enemyCastleController.gameObject.SetActive(true);
            playerCastle.WallHp = map.WallHp(round);
            enemyCastle.WallHp = map.WallHp(round);
            enemyCastleController.ClearParts();
            enemyCastleController.SetFaction(faction);
            enemyCastleController.Rebuild(layout, playerSide, enemySide, false);
            enemyCastleController.CombatStats.RefreshActions();
            enemyCastleController.Refill();
            enemySide.Add(enemyCastle);
            if (previous != null) previous.EffectBank.Close(previous.Board);   // 지난 적의 효과는 은행에서 지운다
        }

        /// <summary>적 성의 기물과 왕성을 땅에서 솟아오르게 한다.</summary>
        public void PlayEnemyRise()
        {
            enemyCastleController.PlayRise();
        }

        /// <summary>무너진 적 성을 땅으로 가라앉히고 치운다.</summary>
        /// <param name="token">기다림을 멈출 토큰</param>
        public async UniTask PlayCollapseAsync(CancellationToken token)
        {
            Transform fallen = enemyCastleController.transform;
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
            Record(result, tally, playerCastleController);
            RaiseUnitHurt(EDuelSide.Enemy, victim, result);
            RaiseHit(EDuelSide.Player, victim, result);
            PlayHitSound(result);
            if (result.Amount > 0d) damageText.Show(victim.TargetPoint.position, result, false, true);
        }

        /// <summary>우리 병사가 맞으면 적의 명중으로 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">피해 결과</param>
        private void HandlePlayerUnitDamaged(Entity unit, DamageResult result)
        {
            Unit victim = (Unit)unit;
            Record(result, enemyTally, enemyCastleController);
            RaiseUnitHurt(EDuelSide.Player, victim, result);
            RaiseHit(EDuelSide.Enemy, victim, result);
            PlayHitSound(result);
            if (result.Amount > 0d) damageText.Show(victim.TargetPoint.position, result, true, true);
        }

        /// <summary>성벽을 때린 병사의 흡혈을 처리하고 때린 것을 알리며, 적 성벽이면 준 피해를 모은다.</summary>
        /// <param name="wall">맞은 성</param>
        /// <param name="result">받은 피해</param>
        private void HandleWallDamaged(Entity wall, DamageResult result)
        {
            if (result.Attacker is Unit dealer) dealer.Leech(result.Amount);
            if (wall == enemyCastle) Record(result, tally, playerCastleController);
            else Record(result, enemyTally, enemyCastleController);
            RaiseWallHit(wall == enemyCastle ? EDuelSide.Player : EDuelSide.Enemy, result);
            PlayHitSound(result);
            Vector3 spot = result.Attacker is Unit striker && striker != null ? striker.TargetPoint.position : wall.TargetPoint.position;   // 성벽은 넓어서 때린 병사 자리에 띄운다
            if (result.Amount > 0d) damageText.Show(spot, result, wall == playerCastle);
        }

        /// <summary>병사가 받은 피해를 알린다.</summary>
        /// <param name="side">맞은 진영</param>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">피해</param>
        private void RaiseUnitHurt(EDuelSide side, Unit unit, DamageResult result)
        {
            if (result.Amount > 0d) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.UnitHurt, side, unit.Part, unit.Position, unit, result.Amount));
        }

        /// <summary>그 성의 기물이 준 피해면 그 기물 몫으로 더한다.</summary>
        /// <param name="result">상대가 받은 피해</param>
        /// <param name="tally">더할 곳</param>
        /// <param name="owner">때린 쪽 성</param>
        private static void Record(DamageResult result, DuelTally tally, CastleController owner)
        {
            if (result.Attacker is IPartAttacker attacker && Owns(owner, attacker.Part)) tally.Add(attacker.Part, result.Amount, attacker is Unit);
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
            if (dealt > 0d) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Hurt, hurtSide, null, target.Position, dealer, dealt, unit: target));
            if (dealt > 0d) ShareToLink(hurtSide, dealt);
            if (result.IsStatus || attacker == null || !Owns(side == EDuelSide.Player ? playerCastleController : enemyCastleController, attacker.Part)) return;
            if (dealer != null) dealer.Leech(result.Amount);
            if (target.IsDead) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Killed, side, attacker.Part, target.Position, target, unit: dealer));
            if (target.IsDead && target.IsAirborne) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.AirKilled, side, attacker.Part, target.Position, target, unit: dealer));
            if (!counted) return;
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Struck, hurtSide, null, target.Position, dealer, unit: target));
            if (dealer == null || dealer.Data == dealer.EffectAccount.UnitData)
            {
                triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Hit, side, attacker.Part, target.Position, target, dealt, unit: dealer));
                if (result.IsCritical) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.Critical, side, attacker.Part, target.Position, target, unit: dealer));
            }
            DealThorns(hurtSide, target, dealer);
        }


        /// <summary>막사의 병사가 상대 성벽을 직접 때린 것을 알린다 (능력으로 부른 병사와 매혹된 병사는 세지 않는다).</summary>
        /// <param name="side">때린 편</param>
        /// <param name="result">피해 결과</param>
        private void RaiseWallHit(EDuelSide side, DamageResult result)
        {
            if (result.HitWeight <= 0 || result.Attacker is not Unit dealer) return;
            if (!Owns(side == EDuelSide.Player ? playerCastleController : enemyCastleController, dealer.Part)) return;
            if (dealer.Data == dealer.EffectAccount.UnitData) triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.WallHit, side, dealer.Part, dealer.Position, unit: dealer));
        }

        /// <summary>그 성에 놓인 기물인지 확인한다 (매혹된 병사가 같은 편과 싸운 것을 가려낸다).</summary>
        /// <param name="castleController">성 모형</param>
        /// <param name="part">때린 기물</param>
        /// <returns>놓여 있는지</returns>
        private static bool Owns(CastleController castleController, PlacedPart part)
        {
            return castleController.Layout.Placed.Contains(part);
        }

        /// <summary>맞은 편이 받은 피해 일부를 저주로 이어진 상대 병사에게 준다 (나눈 피해는 다시 나누지 않는다).</summary>
        /// <param name="side">피해를 받은 편</param>
        /// <param name="amount">받은 피해</param>
        private void ShareToLink(EDuelSide side, double amount)
        {
            if (sharing) return;
            UnitArmy other = (side == EDuelSide.Player ? enemyCastleController : playerCastleController).Army;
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
            ArmyDefence defence = (side == EDuelSide.Player ? playerCastleController : enemyCastleController).Army.Defence;
            double thorns = defence.Thorns + (target.Shield > 0d ? defence.ShieldThorns : 0d);
            if (thorns <= 0d) return;
            striker.TakeDamage(DamageContext.Fixed(thorns, defence.ThornsPart));
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.ThornsDealt, side, defence.ThornsPart, target.Position, striker, thorns));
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

        /// <summary>돌격하기 전에 낸 시작 효과를 연출하려고 기억해 둔다.</summary>
        /// <param name="ability">효과를 낸 능력</param>
        /// <param name="context">발동 정보</param>
        private void HandleAbilityApplied(TriggerAbility ability, TriggerContext context)
        {
            if (isMustering) startBlessings.Remember(ability, context);
        }

        #endregion
    }
}

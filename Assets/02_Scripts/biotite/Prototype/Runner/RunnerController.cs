using System.Collections.Generic;
using Combat;
using Currencies;
using GameEvents;
using Items;
using Skills;
using Stats;
using UISystem;
using UnityEngine;
using UnityEngine.Serialization;

namespace Prototype.Runner
{
    // 러너 프로토타입 진입점, 첫 거래처 계약 → (준비 → 낮 300m → [지역 경계면 영주·교역로] → 밤 야영 짐 정리 → 아침 장사) 반복, 쓰러지면 판이 끝나 다시 계약한다
    public class RunnerController : MonoBehaviour
    {
        private const float RESTART_DELAY = 2f;   // 죽은 뒤 계약 창으로 돌아가기까지 (초)
        private const int START_CARDS = 3;        // 시작할 때 받는 계약 상회 카드 수
        private const int ROUTE_CARDS = 3;        // 교역로 개척 때 보여 줄 상회 카드 수
        private const float LORD_HP = 25f;        // 영주 체력 배율 (보통 적 대비)

        [SerializeField] private Transform spawnPoint;   // 마부 자리 위 출발점, 정면이 달리는 방향
        [SerializeField, Range(0.1f, 1f)] private float walkSpeedScale = 0.5f;   // 이동 속도 스탯에 곱할 배율

        [SerializeField, FormerlySerializedAs("cardPool")] private List<WagonPartData> allCards = new List<WagonPartData>();   // 공용·상회 카드 전체
        [SerializeField] private WagonPartData startPlank;    // 시작할 때 2장 주는 판자
        [SerializeField] private WagonPartData startTurret;   // 시작 카드에 포탑이 없으면 주는 기본 포탑
        private readonly List<WagonPartData> deck = new List<WagonPartData>();         // 이번 판 덱 (공용 + 계약 상회 + 교역로 카드)
        private readonly List<WagonPartData> cardOptions = new List<WagonPartData>();
        private readonly System.Random cardRandom = new System.Random();
        private readonly MorningShop shop = new MorningShop();

        [SerializeField, Min(10f)] private float dayLength = 300f;          // 하루에 달리는 거리 (m), 끝나면 밤
        [SerializeField, Min(1)] private int daysPerRegion = 2;             // 이 날수마다 지역 경계에서 영주가 나온다
        [SerializeField, Range(0f, 1f)] private float nightHeal = 0.5f;     // 밤에 쉬며 채우는 체력 (최대 체력 비율)
        [SerializeField] private List<RunnerRegion> regions = new List<RunnerRegion>();   // 지역 후보, 판마다 섞어 차례로 지난다
        private readonly List<RunnerRegion> regionOrder = new List<RunnerRegion>();
        private int regionIndex;
        private int day;                   // 이번 판 몇째 날
        private float nightDistance;       // 밤이 되는 거리 (m)
        private RunnerEnemy lord;          // 지금 싸우는 영주
        private ERunPhase phase;

        [SerializeField] private Vector2Int gridSize = new Vector2Int(9, 11);   // 마차 조립 격자 칸 수
        [SerializeField] private RectInt chassis = new RectInt(3, 4, 3, 4);     // 뗄 수 없는 기본 차대
        [SerializeField] private Vector2Int driverCell = new Vector2Int(4, 5);  // 마부 자리 (성을 놓는 칸)
        private WagonLayout layout;
        private PartUpgrades upgrades;      // 정수로 올리는 부품 종류별 강화 (갈래 하나)
        private CurrencyContainer wallet;   // 플레이어 재화 (끝날 때 Managers 없이 구독을 풀려고 들고 있음)
        private readonly object partStatSource = new object();   // 부품·강화가 마차에 거는 수정자의 출처
        private readonly List<EquipmentStat> bonusBuffer = new List<EquipmentStat>();
        private BasicAttackSkillData defaultBasic;   // 성이 없을 때 플레이어 평타
        private BasicAttackSkillData currentBasic;   // 지금 걸린 플레이어 평타

        [SerializeField] private RunnerTreadmill treadmill;
        [SerializeField] private RunnerSpawner spawner;
        [SerializeField] private RunnerWagon wagon;
        [SerializeField] private Transform viewCamera;   // 마차 뒤 위 3인칭 고정 카메라, 마차 크기에 맞춰 물러난다

        [SerializeField] private PlayerHUD playerHUD;
        [SerializeField] private RunnerHUD runnerHUD;
        [SerializeField] private RunnerSidePanel sidePanel;
        [SerializeField] private RunnerPrepPanel prepPanel;
        [SerializeField] private WagonWorkshopUI workshop;
        [SerializeField] private PartUpgradeUI upgradeUI;
        [SerializeField] private PartCardUI cardUI;               // 교역로 개척 카드 고르기
        [SerializeField] private FactionContractUI contractUI;
        [SerializeField] private MorningShopUI shopUI;
        [SerializeField] private BackpackUI backpackUI;           // 전투 씬의 가방 창을 복사해 둔 것, 밤에 짐 더미를 정리한다
        private PlayerHUDPresenter hudPresenter;

        private Player player;
        private float restartWait;   // 남은 재시작 대기 (초)
        private int kills;           // 이번 판 처치 수

        private readonly BattleRun run = new BattleRun();   // 낮의 짐 더미(RoomLoot)와 판 동안 들고 다니는 가방
        private readonly List<(LootData loot, int count)> rolled = new List<(LootData loot, int count)>();
        private readonly System.Random lootRandom = new System.Random();

        /// <summary>플레이어·마차 조립·HUD를 만들고 적과 부딪히지 않게 한 뒤 전투 모드에서 첫 거래처 계약 창을 띄운다.</summary>
        private void Start()
        {
            player = PlayerFactory.Create(spawnPoint.position, spawnPoint.rotation, gameObject.scene);
            hudPresenter = new PlayerHUDPresenter(player, Managers.Player.Currency, playerHUD, Managers.UI.Popup);
            player.PlayerCamera.Camera.enabled = false;   // 씬의 3인칭 고정 카메라(RunnerCamera)가 Camera.main이 되게
            player.PlayerCamera.enabled = false;          // 1인칭 카메라를 고정 카메라에 맞춰 두려고 고개 돌리기·흔들림을 끈다 (전투 상태의 클릭 조준이 이 카메라로 레이를 쏜다)
            Physics.IgnoreLayerCollision(player.gameObject.layer, spawner.EnemyLayer, true);   // 적에 막히지 않고 지나가게
            spawner.Init(player, spawnPoint, treadmill);
            wagon.Init(treadmill);
            defaultBasic = Managers.Player.Skills.BasicAttack;
            currentBasic = defaultBasic;
            wallet = Managers.Player.Currency;
            upgrades = new PartUpgrades(wallet);
            upgrades.OnChanged += RefreshStats;
            upgradeUI.Bind(upgrades, wallet);
            run.RoomLoot.OnLootChanged += HandlePileChanged;
            layout = new WagonLayout(gridSize, chassis, driverCell);
            layout.OnChanged += HandleLayoutChanged;
            workshop.Bind(layout);
            workshop.OnPartSelected += upgradeUI.Select;
            wallet.OnCurrencyChanged += HandleCurrencyChanged;
            HandleLayoutChanged();
            spawner.OnEnemyKilled += HandleEnemyKilled;
            RefreshCurrency();
            sidePanel.SetPile(0);
            player.OnDied += HandlePlayerDied;
            prepPanel.OnDepartClicked += Depart;
            player.EnterBattle();
            Managers.Event.Publish(new FightChangedEvent { IsFighting = true });   // 평타·체력 재생 조건
            BeginRun();
        }

        /// <summary>HUD를 갱신하고, 죽었으면 재시작을 기다리며, 낮이면 배경을 흘리다 하루 거리가 차면 하루를 끝낸다.</summary>
        private void Update()
        {
            if (player == null) return;
            hudPresenter.Tick();
            runnerHUD.SetProgress(spawner.Distance, kills);
            if (restartWait > 0f)
            {
                restartWait -= Time.deltaTime;
                if (restartWait <= 0f) Restart();
                return;
            }
            if (phase != ERunPhase.Day || player.IsLocked) return;
            treadmill.Speed = WalkSpeed();
            if (spawner.Distance >= nightDistance) EndDay();
        }

        /// <summary>전투 상태가 클릭 조준에 쓰는 1인칭 카메라를 고정 카메라와 같은 위치·화각으로 맞춘다 (평타는 좌클릭을 누르고 있으면 커서 쪽으로 나간다).</summary>
        private void LateUpdate()
        {
            if (player == null) return;
            Camera aim = player.PlayerCamera.Camera;
            aim.transform.SetPositionAndRotation(viewCamera.position, viewCamera.rotation);
            aim.fieldOfView = viewCamera.GetComponent<Camera>().fieldOfView;
        }

        /// <summary>이동 속도 스탯에 배율을 곱한 달리는 속도를 구한다.</summary>
        /// <returns>달리는 속도 (m/초)</returns>
        private float WalkSpeed()
        {
            return (float)player.Stats.GetValue(EStatType.MoveSpeed) * walkSpeedScale;
        }

        /// <summary>세상을 멈추고 마차를 비운 뒤 첫 거래처 계약 창을 띄운다.</summary>
        private void BeginRun()
        {
            phase = ERunPhase.Contract;
            StopWorld();
            layout.Reset(new List<WagonPartData>());   // 지난 판 부품(성 포함)을 치워 평타도 원래대로
            prepPanel.Hide();
            contractUI.Show(allCards, HandleContract);
        }

        /// <summary>덱을 공용 + 계약 상회로 만들고, 판자 2장·상회 카드 3장(포탑이 없으면 기본 포탑)으로 시작해 지역을 섞은 뒤 출발 준비를 띄운다.</summary>
        /// <param name="faction">계약한 거래처</param>
        private void HandleContract(EFaction faction)
        {
            deck.Clear();
            foreach (WagonPartData card in allCards) if (card.Faction == EFaction.Common || card.Faction == faction) deck.Add(card);
            List<WagonPartData> start = new List<WagonPartData> { startPlank, startPlank };
            RollFactionCards(faction, START_CARDS);
            start.AddRange(cardOptions);
            if (!cardOptions.Exists(card => card.Kind == EWagonPartKind.Turret)) start.Add(startTurret);
            layout.Reset(start);
            run.Begin(Time.time, BagSlots());
            kills = 0;
            day = 0;
            regionOrder.Clear();
            regionOrder.AddRange(regions);
            for (int i = regionOrder.Count - 1; i > 0; i--)
            {
                int j = cardRandom.Next(i + 1);
                (regionOrder[i], regionOrder[j]) = (regionOrder[j], regionOrder[i]);
            }
            regionIndex = 0;
            ApplyRegion();
            ShowPrep($"출발 준비 · {EquipmentText.FactionName(faction)} 상회와 계약");
        }

        /// <summary>그 상회 카드에서 겹치지 않게 몇 장을 뽑는다.</summary>
        /// <param name="faction">상회</param>
        /// <param name="count">뽑을 장 수</param>
        private void RollFactionCards(EFaction faction, int count)
        {
            cardOptions.Clear();
            List<WagonPartData> candidates = allCards.FindAll(card => card.Faction == faction);
            while (cardOptions.Count < count && candidates.Count > 0)
            {
                int index = cardRandom.Next(candidates.Count);
                cardOptions.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
        }

        /// <summary>지금 지역의 적을 내보내게 한다.</summary>
        private void ApplyRegion()
        {
            if (regionOrder.Count == 0) return;
            spawner.SetRoster(regionOrder[regionIndex % regionOrder.Count].Enemies);
        }

        /// <summary>지금 지역, 없으면 null.</summary>
        private RunnerRegion CurrentRegion => regionOrder.Count > 0 ? regionOrder[regionIndex % regionOrder.Count] : null;

        /// <summary>마차·적·포탑·호위병을 멈춘다.</summary>
        private void StopWorld()
        {
            treadmill.Speed = 0f;
            spawner.ClearAlive();
            spawner.enabled = false;
            wagon.SetFiring(false);
        }

        /// <summary>세상을 멈추고 마차 조립 창을 띄운다 (강화 칸 포함).</summary>
        /// <param name="title">창 제목</param>
        private void ShowPrep(string title)
        {
            phase = ERunPhase.Prep;
            StopWorld();
            upgradeUI.gameObject.SetActive(true);
            RunnerRegion region = CurrentRegion;
            string land = region != null ? $" · 다음: {EquipmentText.FactionName(region.Faction)}의 땅" : string.Empty;
            prepPanel.Show(title + land, "출발");
        }

        /// <summary>준비 창을 닫고 스탯을 맞춘 뒤 하루를 시작한다.</summary>
        private void Depart()
        {
            phase = ERunPhase.Day;
            prepPanel.Hide();
            RefreshStats();
            day++;
            nightDistance = spawner.Distance + dayLength;
            wagon.SetFiring(true);
            spawner.enabled = true;
        }

        /// <summary>하루가 끝나면 지역 경계 날이면 영주를 세우고, 아니면 밤이 된다.</summary>
        private void EndDay()
        {
            RunnerRegion region = CurrentRegion;
            if (region != null && region.Lord != null && day % daysPerRegion == 0)
            {
                StartLord(region);
                return;
            }
            StartNight();
        }

        /// <summary>마차를 세우고 다른 적을 치운 뒤 영주를 앞에 세운다 (포탑·호위병은 계속 싸운다).</summary>
        /// <param name="region">지금 지역</param>
        private void StartLord(RunnerRegion region)
        {
            phase = ERunPhase.Lord;
            treadmill.Speed = 0f;
            spawner.ClearAlive();
            spawner.enabled = false;
            lord = spawner.SpawnLord(region.Lord, LORD_HP);
        }

        /// <summary>영주를 꺾으면 시간을 멈추고 그 상회 카드 3장 중 1장을 고르게 한다 (교역로 개척).</summary>
        private void OpenTradeRoute()
        {
            phase = ERunPhase.Reward;
            wagon.SetFiring(false);
            RollFactionCards(CurrentRegion.Faction, ROUTE_CARDS);
            if (cardOptions.Count == 0)
            {
                HandleRouteCard(null);
                return;
            }
            Time.timeScale = 0f;
            cardUI.Show(cardOptions, HandleRouteCard);
        }

        /// <summary>고른 카드를 덱에 넣고 다음 지역으로 넘긴 뒤 밤이 된다.</summary>
        /// <param name="card">고른 카드, 없으면 null</param>
        private void HandleRouteCard(WagonPartData card)
        {
            if (card != null) deck.Add(card);
            Time.timeScale = 1f;
            regionIndex++;
            ApplyRegion();
            StartNight();
        }

        /// <summary>세상을 멈추고 쉬어 체력을 채운 뒤, 짐칸에 맞춘 가방으로 짐 더미 정리 창을 연다.</summary>
        private void StartNight()
        {
            phase = ERunPhase.Night;
            StopWorld();
            player.Stats.Increase(EStatType.Hp, player.MaxHp * nightHeal);
            run.Backpack.SetUnlockedCount(BagSlots());
            backpackUI.Show(run);
            backpackUI.BeginSorting(HandleNightSorted);
        }

        /// <summary>정리가 끝나면(못 넣은 짐은 버려짐) 가방 창을 닫고 아침 장사를 연다.</summary>
        private void HandleNightSorted()
        {
            backpackUI.Hide();
            phase = ERunPhase.Morning;
            shopUI.Show(shop, wallet, run.Backpack, layout, deck, HandleMorningDone);
        }

        /// <summary>장사가 끝나면 룬석이 하루만큼 자라고 마차 손질 창을 띄운다.</summary>
        private void HandleMorningDone()
        {
            layout.Grow();
            ShowPrep($"{day + 1}일째 아침 · 마차 손질");
        }

        /// <summary>가방 칸 수(짐칸으로 오르는 스탯)를 구한다.</summary>
        /// <returns>열린 칸 수</returns>
        private int BagSlots()
        {
            return (int)player.Stats.GetValue(EStatType.BackpackSlots);
        }

        /// <summary>조립이 바뀌면 모형·포탑·막사를 다시 만들고 스탯을 다시 걸며 적이 닿는 거리와 카메라를 맞춘다.</summary>
        private void HandleLayoutChanged()
        {
            wagon.Rebuild(layout, spawner.Alive);
            RefreshStats();
            spawner.ContactRange = wagon.Reach;
            FrameCamera();
        }

        /// <summary>부품(레벨·마법)·이웃 보너스·부품 강화 스탯을 마차·포탑·막사에 다시 걸고 성의 평타를 맞춘다.</summary>
        private void RefreshStats()
        {
            ApplyPartStats();
            wagon.ConfigureTurrets(layout, upgrades, player.Stats.GetValue(EStatType.Attack));
            ApplyCastle();
        }

        /// <summary>포탑·막사가 아닌 부품(성 포함)의 스탯과 그 부품들이 받는 이웃 보너스·강화를 마차(플레이어) 스탯에 다시 건다.</summary>
        private void ApplyPartStats()
        {
            player.Stats.RemoveModifier(partStatSource);
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind == EWagonPartKind.Turret || part.Data.Kind == EWagonPartKind.Barracks) continue;
                layout.GetOwnStats(part, bonusBuffer);
                layout.GetReceivedBonuses(part, bonusBuffer);
                upgrades.AppendStats(part.Data, bonusBuffer);
                foreach (EquipmentStat stat in bonusBuffer) AddPartModifier(stat);
            }
        }

        /// <summary>마부 자리 성의 평타로 플레이어 평타를 바꾼다 (성이 없거나 평타가 비었으면 원래 평타).</summary>
        private void ApplyCastle()
        {
            PlacedPart castle = layout.GetCastle();
            BasicAttackSkillData attack = castle != null && castle.Data.CastleAttack != null ? castle.Data.CastleAttack : defaultBasic;
            if (attack == currentBasic) return;
            currentBasic = attack;
            player.Caster.SetBasicAttack(attack);
            player.Caster.BuildIfDirty();
        }

        /// <summary>부품 출처로 마차 스탯에 수정자 하나를 건다.</summary>
        /// <param name="stat">걸 스탯</param>
        private void AddPartModifier(EquipmentStat stat)
        {
            player.Stats.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, partStatSource));
        }

        /// <summary>마차가 클수록 카메라를 뒤·위로 물린다.</summary>
        private void FrameCamera()
        {
            float reach = wagon.Reach;
            viewCamera.SetPositionAndRotation(new Vector3(0f, 2.8f + reach * 1.0f, -(3.2f + reach * 1.3f)), Quaternion.Euler(32f, 0f, 0f));
        }

        /// <summary>구독을 풀고 충돌 설정·Presenter·시간 배율을 정리한다.</summary>
        private void OnDestroy()
        {
            hudPresenter?.Dispose();
            spawner.OnEnemyKilled -= HandleEnemyKilled;
            prepPanel.OnDepartClicked -= Depart;
            if (layout != null) layout.OnChanged -= HandleLayoutChanged;
            if (upgrades != null) upgrades.OnChanged -= RefreshStats;
            workshop.OnPartSelected -= upgradeUI.Select;
            run.RoomLoot.OnLootChanged -= HandlePileChanged;
            if (wallet != null) wallet.OnCurrencyChanged -= HandleCurrencyChanged;
            Time.timeScale = 1f;
            if (player == null) return;
            Physics.IgnoreLayerCollision(player.gameObject.layer, spawner.EnemyLayer, false);
            player.OnDied -= HandlePlayerDied;
        }

        /// <summary>처치 수를 세고 정수를 지갑에 더하며 굴린 전리품을 짐 더미에 쌓고, 영주면 교역로를 연다.</summary>
        /// <param name="enemy">죽은 적</param>
        private void HandleEnemyKilled(RunnerEnemy enemy)
        {
            kills++;
            wallet.Add(ECurrencyType.Essence, enemy.Data.EssenceReward);
            rolled.Clear();
            enemy.Data.LootTable.Roll(lootRandom, rolled);
            foreach ((LootData data, int count) in rolled) run.RoomLoot.Add(data, count);
            if (enemy != lord || phase != ERunPhase.Lord) return;
            lord = null;
            OpenTradeRoute();
        }

        /// <summary>짐 더미가 바뀌면 패널 칸과 개수를 다시 쓴다.</summary>
        /// <param name="data">바뀐 전리품</param>
        /// <param name="oldCount">바뀌기 전 개수</param>
        /// <param name="newCount">바뀐 뒤 개수</param>
        private void HandlePileChanged(LootData data, int oldCount, int newCount)
        {
            sidePanel.SetLoot(data, newCount);
            int total = 0;
            foreach (int count in run.RoomLoot.Counts.Values) total += count;
            sidePanel.SetPile(total);
        }

        /// <summary>보유 정수와 골드를 패널에 쓴다.</summary>
        private void RefreshCurrency()
        {
            sidePanel.SetCurrency(wallet.Get(ECurrencyType.Essence), wallet.Get(ECurrencyType.Gold));
        }

        /// <summary>재화가 바뀌면 패널을 다시 쓴다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">바뀌기 전</param>
        /// <param name="newValue">바뀐 뒤</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            RefreshCurrency();
        }

        /// <summary>쓰러짐 문구를 띄우고 세상을 멈춘 뒤 재시작을 기다린다 (판 끝).</summary>
        /// <param name="entity">죽은 플레이어</param>
        private void HandlePlayerDied(Entity entity)
        {
            phase = ERunPhase.Dead;
            Time.timeScale = 1f;
            runnerHUD.ShowDeath(spawner.Distance, kills);
            treadmill.Speed = 0f;
            wagon.SetFiring(false);
            lord = null;
            restartWait = RESTART_DELAY;
        }

        /// <summary>적·배경·짐을 처음으로 돌리고 체력을 채운 뒤 다시 거래처 계약부터 시작한다 (정수·부품 강화만 남는다).</summary>
        private void Restart()
        {
            restartWait = 0f;
            spawner.ResetRun();
            treadmill.ResetRun();
            player.Teleport(spawnPoint.position);
            player.Stats.Increase(EStatType.Hp, player.MaxHp);
            run.RoomLoot.Clear();
            run.Backpack.Clear();
            runnerHUD.HideDeath();
            BeginRun();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Combat;
using Currencies;
using Cysharp.Threading.Tasks;
using GameEvents;
using Items;
using Maps;
using UISystem;
using UnityEngine;

namespace Enemies
{
    // 전투 지도 진행을 맡는다 (배틀씬): StartRun으로 지도와 방을 만들고, 표지판으로 노드를 고르면 지도 데이터의 적 배치 템플릿 하나(보스 노드면 보스, 휴식 노드면 회복 모닥불, 보물 노드면 보물 상자·확률로 매복)를 세우고 다음 방까지 걷게 한다
    public class StageController : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private RewardSpawner rewardSpawner;   // 정산 직전에 날아오던 보상을 모두 지급하려고 참조

        [SerializeField] private BackpackUI backpack;
        [SerializeField] private RunCurrencyUI runCurrency;         // 가방 위 이번 판 재화               // 오른쪽 가방 창, 방이 끝나면 전리품 정리를 받는다

        [SerializeField] private Transform entryPoint;         // 판을 시작할 때 플레이어가 서는 곳 (출발 구간)
        private DungeonData dungeon;                           // 이번 판 던전, 보스를 잡으면 클리어로 기록

        [SerializeField] private MapWorldLayout layout;
        [SerializeField] private MapCorridorBuilder corridorBuilder;
        [SerializeField] private RouteSignBoard signBoard;
        [SerializeField] private RoomBannerUI roomBanner;      // 노드를 고르면 띄울 "방 n / 전체" 표지판
        [SerializeField, Min(0f)] private float signDelay = 2.5f;   // 전투가 끝나고 표지판을 세우기까지 (초)
        [SerializeField, Min(0f)] private float sortedSignDelay = 0.3f;   // 전리품 정리를 마치고 표지판을 세우기까지 (초)
        [SerializeField, Min(0f)] private float sortDelay = 1f;     // 전투가 끝나고 전리품 정리 화면을 열기까지 (초)

        [SerializeField] private RestCampfire restCampfire;         // 휴식 방에 세울 회복 모닥불, 비우면 회복 없이 넘어간다
        [SerializeField, Min(0f)] private float restDistance = 4f;  // 도착한 플레이어 앞으로 모닥불까지 거리 (m)
        private bool restPending;                                   // 휴식 방으로 걷는 중이라 도착하면 모닥불을 세울지

        [SerializeField] private TreasureChest treasureChest;       // 보물 방에 세울 상자 (열 때 확률로 매복)
        private bool treasurePending;                               // 보물 방으로 걷는 중이라 도착하면 상자를 세울지
        private bool ambushPending;                                 // 상자 매복과 싸우는 중이라 전멸하면 상자 보상을 줄지
        private int roomFloor;                                      // 지금 방의 층 (매복 템플릿에 쓴다)
        private FloorScale roomScale;                               // 지금 방의 층 배율 (매복에 쓴다)
        private readonly System.Random treasureRandom = new System.Random();
        private readonly List<(LootData loot, int count)> treasureLoot = new List<(LootData, int)>();   // 상자에서 굴린 전리품 재사용 목록

        private Player player;         // Init으로 받는다
        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
        private bool settled;          // 이번 판을 이미 정산했는지 (죽어서 정산한 뒤 돌아갈 때 다시 하지 않게)

        private readonly List<(EnemyData data, Vector3 position)> wave = new List<(EnemyData, Vector3)>();   // 템플릿을 적 데이터로 바꿔 담는 재사용 목록

        public MapProgress Map { get; private set; }   // 문을 탈 때마다 새 지도, 타기 전이면 null

        /// <summary>플레이어를 받아 표지판·전투 모드·사망·전투 종료·도착 이벤트를 구독한다.</summary>
        /// <param name="target">생성된 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            signBoard.Init(player);
            signBoard.OnSelected += HandleSignSelected;
            if (restCampfire != null)
            {
                restCampfire.Init(player);
                restCampfire.OnUsed += HandleRested;
            }
            treasureChest.Init(player);
            treasureChest.OnOpened += HandleChestOpened;
            player.OnBattleChanged += HandleBattleChanged;
            player.OnDied += HandlePlayerDied;
            events = Managers.Event;
            events.Subscribe<BattleClearedEvent>(HandleBattleCleared);
            events.Subscribe<PlayerArrivedEvent>(HandlePlayerArrived);
        }

        /// <summary>구독을 해제한다.</summary>
        private void OnDestroy()
        {
            events?.Unsubscribe<BattleClearedEvent>(HandleBattleCleared);
            events?.Unsubscribe<PlayerArrivedEvent>(HandlePlayerArrived);
            if (signBoard != null) signBoard.OnSelected -= HandleSignSelected;
            if (restCampfire != null) restCampfire.OnUsed -= HandleRested;
            if (treasureChest != null) treasureChest.OnOpened -= HandleChestOpened;
            if (player != null)
            {
                player.OnBattleChanged -= HandleBattleChanged;
                player.OnDied -= HandlePlayerDied;
            }
            if (Map != null) Map.OnMoved -= HandleMoved;
        }

        /// <summary>던전의 지도 규칙과 무작위 시드로 새 지도를 만들어 방을 일직선으로 깔고, 전투를 시작해 플레이어를 출발 구간에 세운 뒤 1층 표지판을 세운다.</summary>
        /// <param name="target">고른 던전</param>
        public void StartRun(DungeonData target)
        {
            dungeon = target;
            if (Map != null) Map.OnMoved -= HandleMoved;
            Map = new MapProgress(MapGenerator.Generate(dungeon.MapData, UnityEngine.Random.Range(int.MinValue, int.MaxValue)));
            Map.OnMoved += HandleMoved;
            corridorBuilder.Build(Map.Graph.Seed, Map.Graph.FloorCount + 1, dungeon.MapData.Theme);
            player.EnterBattle();   // 복귀 위치(지도 책상 앞)를 기억한 뒤 옮긴다
            player.Teleport(entryPoint.position);
            player.transform.rotation = layout.Facing;
            player.PlayerCamera.ResetPitch();   // 오두막에서 보던 위아래 각도를 버리고 정면을 본다
            ShowSigns(0, Map.Graph.GetFloor(0));
        }

        /// <summary>방 전투가 끝나면(보스면 던전 클리어를 기록) 얻은 전리품이 있을 때 정리 화면을 열고, 닫히면(없으면 바로) 다음 방 표지판을 세운다 (보스전이 끝나면 세우지 않음).</summary>
        /// <param name="evt">전투 종료 이벤트</param>
        private void HandleBattleCleared(BattleClearedEvent evt)
        {
            if (evt.IsBoss) Managers.Player.Dungeons.MarkCleared(dungeon);
            if (ambushPending)
            {
                ambushPending = false;
                GrantTreasure();   // 매복을 이겨 내면 상자 보상도 준다
            }
            FinishRoom(evt.IsBoss);
        }

        /// <summary>방이 끝나면(전투 종료·상자 열기) 얻은 전리품이 있을 때 정리 화면을 열고, 닫히면(없으면 바로) 다음 방 표지판을 세운다.</summary>
        /// <param name="boss">보스전이었는지</param>
        private void FinishRoom(bool boss)
        {
            if (Managers.Player.Run.RoomLoot.Counts.Count == 0)
            {
                HandleSorted(boss, signDelay);   // 정리할 게 없으면 처치 연출을 볼 시간을 준다
                return;
            }
            BeginSortingAsync(boss).Forget();
        }

        /// <summary>상자를 열면 확률로 그 층 템플릿 무리가 매복해 나오고(전멸하면 상자 보상과 함께 방 끝), 아니면 상자 보상을 주고 방을 끝낸다.</summary>
        private void HandleChestOpened()
        {
            if (UnityEngine.Random.value < dungeon.MapData.AmbushChance)
            {
                List<(EnemyData data, Vector3 position)> ambush = PickWave(roomFloor);
                if (ambush.Count > 0)
                {
                    ambushPending = true;
                    spawner.SpawnWaveNow(ambush, player.transform.position, player.transform.rotation, roomScale);
                    return;
                }
            }
            GrantTreasure();
            FinishRoom(false);
        }

        /// <summary>상자 전리품 표를 굴려 이번 방 전리품에 넣고 골드를 준다.</summary>
        private void GrantTreasure()
        {
            MapGenerationData data = dungeon.MapData;
            data.TreasureLoot.Roll(treasureRandom, treasureLoot);
            foreach ((LootData loot, int count) in treasureLoot) Managers.Player.Run.RoomLoot.Add(loot, count);
            int gold = UnityEngine.Random.Range(data.TreasureGold.x, data.TreasureGold.y + 1);
            if (gold > 0) Managers.Player.EarnInBattle(ECurrencyType.Gold, gold);
        }

        /// <summary>처치 연출을 볼 수 있게 기다린 뒤, 아직 전투 중이면 가방 창에서 전리품 정리를 시작한다.</summary>
        /// <param name="boss">보스전이었는지</param>
        private async UniTaskVoid BeginSortingAsync(bool boss)
        {
            if (await UniTask.Delay(TimeSpan.FromSeconds(sortDelay), cancellationToken: destroyCancellationToken).SuppressCancellationThrow()) return;
            if (!player.IsBattle || settled) return;
            backpack.BeginSorting(() => HandleSorted(boss, sortedSignDelay));
        }

        /// <summary>전리품 정리가 끝나면 열린 보물 상자를 치우고, 보스전이 아니고 아직 전투 중일 때 기다린 뒤 다음 방 표지판을 세운다.</summary>
        /// <param name="boss">보스전이었는지</param>
        /// <param name="delay">표지판을 세우기까지 (초)</param>
        private void HandleSorted(bool boss, float delay)
        {
            treasureChest.Hide();
            if (boss || Map == null || settled) return;
            ShowNextSignsAsync(delay).Forget();
        }

        /// <summary>보물 방에 도착하면 플레이어 앞에 상자를, 휴식 방이면 회복 모닥불을 세운다.</summary>
        /// <param name="evt">도착 이벤트</param>
        private void HandlePlayerArrived(PlayerArrivedEvent evt)
        {
            if (treasurePending)
            {
                treasurePending = false;
                treasureChest.Show(evt.Position + evt.Rotation * Vector3.forward * restDistance, evt.Rotation);
                return;
            }
            if (!restPending) return;
            restPending = false;
            if (restCampfire == null)
            {
                HandleRested();   // 모닥불이 없는 씬이면 회복 없이 넘어간다
                return;
            }
            restCampfire.Show(evt.Position + evt.Rotation * Vector3.forward * restDistance, evt.Rotation);
        }

        /// <summary>모닥불로 회복하면 잠시 뒤 다음 방 표지판을 세운다.</summary>
        private void HandleRested()
        {
            ShowNextSignsAsync(signDelay).Forget();
        }

        /// <summary>기다린 뒤, 아직 전투 중이면 지금 방 끝에 이어진 노드 표지판을 세운다.</summary>
        /// <param name="delay">기다릴 시간 (초)</param>
        private async UniTaskVoid ShowNextSignsAsync(float delay)
        {
            if (await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: destroyCancellationToken).SuppressCancellationThrow()) return;
            if (!player.IsBattle || Map.Current == null) return;
            ShowSigns(Map.Current.Floor + 1, Map.Current.Next);
        }

        /// <summary>방 끝에 노드 표지판을 열 순서(왼쪽부터)로 세운다.</summary>
        /// <param name="room">표지판을 세울 방 번호</param>
        /// <param name="nodes">고를 수 있는 노드</param>
        private void ShowSigns(int room, IReadOnlyList<MapNode> nodes)
        {
            signBoard.Show(nodes.OrderBy(node => node.Column).ToList(), layout.GetSignPosition(room), layout.Facing);
        }

        /// <summary>표지판을 고르면 그 노드로 이동을 요청한다 (갈 수 있는지는 모델이 판단).</summary>
        /// <param name="node">고른 노드</param>
        private void HandleSignSelected(MapNode node)
        {
            Map.MoveTo(node);
        }

        /// <summary>전투에 들어가면 이번 판 기록을 시작하고 가방 창을 켜며, 나가면 끄고 표지판을 치운 뒤 아직 안 했으면 정산한다.</summary>
        /// <param name="battle">전투 모드인지</param>
        private void HandleBattleChanged(bool battle)
        {
            if (battle)
            {
                settled = false;
                Managers.Player.Run.Begin(Time.time, (int)Math.Round(player.Stats.GetValue(Stats.EStatType.BackpackSlots)));
                backpack.Show(Managers.Player.Run);
                runCurrency.Show(Managers.Player.Run);
                return;
            }
            backpack.Hide();
            runCurrency.Hide();
            signBoard.Hide();
            if (restCampfire != null) restCampfire.Hide();
            restPending = false;
            treasureChest.Hide();
            treasurePending = false;
            ambushPending = false;
            if (!settled) Settle();
        }

        /// <summary>전투 중에 플레이어가 쓰러지면 바로 정산한다.</summary>
        /// <param name="entity">쓰러진 플레이어</param>
        private void HandlePlayerDied(Entity entity)
        {
            if (player.IsBattle && !settled) Settle();
        }

        /// <summary>날아오던 보상을 지급하고 이번 판 전리품을 보관함으로 옮긴 뒤 결과를 정산 화면에 띄운다. 닫으면 오두막으로 돌아간다.</summary>
        private void Settle()
        {
            settled = true;
            if (rewardSpawner != null) rewardSpawner.CollectAll();
            PlayerProgress progress = Managers.Player;
            SettlementResult result = progress.Run.Settle(progress.Loot, Time.time, player.IsDead);
            Managers.UI.Popup.Open<SettlementUI>().Show(result, player.ExitBattle);
        }

        /// <summary>노드로 이동하면 표지판을 치우고 방 표지판을 띄운 뒤 스포너에 세울 적을 넘기고, 끝 벽을 부수며 다음 방 입구까지 걷게 한다.</summary>
        /// <param name="node">이동한 노드</param>
        private void HandleMoved(MapNode node)
        {
            signBoard.Hide();
            roomBanner.Show($"방 {node.Floor + 1} / {Map.Graph.FloorCount} · {GetNodeName(node.Type)}");
            FloorScale floorScale = dungeon.MapData.GetFloorScale(node.Floor);
            roomScale = floorScale;
            roomFloor = node.Floor;
            ambushPending = false;
            if (restCampfire != null) restCampfire.Hide();
            treasureChest.Hide();
            restPending = node.Type == EMapNodeType.Rest;
            treasurePending = node.Type == EMapNodeType.Treasure;
            if (node.Type == EMapNodeType.Boss) spawner.SetNextBoss(dungeon.MapData.Boss, floorScale);
            else if (restPending || treasurePending) spawner.SetNextWave(Array.Empty<(EnemyData, Vector3)>(), floorScale);   // 휴식·보물 방에는 적을 세우지 않는다
            else spawner.SetNextWave(PickWave(node.Floor), floorScale);
            corridorBuilder.OpenGate(node.Floor);   // 층 n을 고를 때 서 있는 방은 n번
            player.WalkTo(layout.GetStandPosition(node.Floor + 1), layout.Facing);
        }

        /// <summary>그 층에 맞는 템플릿 하나를 무작위로 골라(없으면 전체에서) 자리마다 id를 적 데이터로 바꾼다.</summary>
        /// <param name="floor">고른 노드의 층 (0부터)</param>
        /// <returns>적과 스포너 기준 위치 목록, 템플릿이 없으면 빈 목록</returns>
        private List<(EnemyData data, Vector3 position)> PickWave(int floor)
        {
            wave.Clear();
            List<EnemyTemplate> candidates = dungeon.MapData.Templates.Where(template => template.Covers(floor)).ToList();
            if (candidates.Count == 0) candidates = dungeon.MapData.Templates.ToList();
            if (candidates.Count == 0) return wave;
            foreach (EnemyTemplate.Slot slot in candidates[UnityEngine.Random.Range(0, candidates.Count)].Slots)
            {
                EnemyData data = dungeon.MapData.FindEnemy(slot.EnemyId);
                if (data != null) wave.Add((data, slot.Position));
            }
            return wave;
        }

        /// <summary>노드 종류의 표시 이름을 돌려준다.</summary>
        /// <param name="type">노드 종류</param>
        /// <returns>한글 이름</returns>
        private static string GetNodeName(EMapNodeType type)
        {
            return type switch
            {
                EMapNodeType.Elite => "정예",
                EMapNodeType.Rest => "휴식",
                EMapNodeType.Event => "이벤트",
                EMapNodeType.Treasure => "보물",
                EMapNodeType.Boss => "보스",
                _ => "전투",
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using GameEvents;
using Maps;
using UnityEngine;

namespace Enemies
{
    // 전투 지도 진행을 맡는다: 문을 타면 지도와 방을 만들고, 표지판으로 고른 노드의 층을 단계로 정해 스포너에 넘기고 다음 방까지 걷게 한다
    public class StageController : MonoBehaviour
    {
        [SerializeField] private EnemySequenceData sequence;   // 단계(층) 순서대로 담은 적 목록
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private StageUI stageUI;              // 현재 단계 표시, 없으면 표시 안 함

        [SerializeField] private MapGenerationData mapData;    // 문을 탈 때 만들 지도 규칙 (나중에 문이 지역을 정함)
        [SerializeField] private MapWorldLayout layout;
        [SerializeField] private MapCorridorBuilder corridorBuilder;
        [SerializeField] private RouteSignBoard signBoard;
        [SerializeField] private RoomBannerUI roomBanner;      // 노드를 고르면 띄울 "방 n / 10" 표지판
        [SerializeField, Min(0f)] private float signDelay = 2.5f;   // 전투가 끝나고 표지판을 세우기까지 (초)

        private Player player;         // Init으로 받는다
        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)

        public int CurrentStage { get; private set; }
        public EnemyData CurrentData => sequence.Get(CurrentStage);
        public MapProgress Map { get; private set; }   // 문을 탈 때마다 새 지도, 타기 전이면 null

        /// <summary>플레이어를 받아 표지판·전투 모드 이벤트를 구독하고 첫 단계를 스포너에 넘긴다.</summary>
        /// <param name="target">생성된 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            signBoard.Init(player);
            signBoard.OnSelected += HandleSignSelected;
            player.OnBattleChanged += HandleBattleChanged;
            events = Managers.Event;
            events.Subscribe<MapOpenRequestedEvent>(HandleMapOpenRequested);
            events.Subscribe<BattleClearedEvent>(HandleBattleCleared);
            SetStage(0);
        }

        /// <summary>구독을 해제한다.</summary>
        private void OnDestroy()
        {
            events?.Unsubscribe<MapOpenRequestedEvent>(HandleMapOpenRequested);
            events?.Unsubscribe<BattleClearedEvent>(HandleBattleCleared);
            if (signBoard != null) signBoard.OnSelected -= HandleSignSelected;
            if (player != null) player.OnBattleChanged -= HandleBattleChanged;
            if (Map != null) Map.OnMoved -= HandleMoved;
        }

        /// <summary>단계를 바꾸고 그 단계 적을 스포너에 넘긴 뒤 UI를 갱신한다 (콘솔도 쓴다).</summary>
        /// <param name="stage">바꿀 단계 순번</param>
        /// <returns>범위 안이라 바꿨는지</returns>
        public bool SetStage(int stage)
        {
            if (stage < 0 || stage >= sequence.Count) return false;
            CurrentStage = stage;
            spawner.ApplyStage(CurrentData, sequence.GetEssenceReward(stage));
            if (stageUI != null) stageUI.SetStage(CurrentStage, CurrentData.DisplayName);
            return true;
        }

        /// <summary>무작위 시드로 새 지도를 만들어 방을 일직선으로 깔고, 문으로 들어가 출발 구간에 1층 표지판을 세운다.</summary>
        /// <param name="evt">지도 열기 요청 이벤트</param>
        private void HandleMapOpenRequested(MapOpenRequestedEvent evt)
        {
            if (Map != null) Map.OnMoved -= HandleMoved;
            Map = new MapProgress(MapGenerator.Generate(mapData, UnityEngine.Random.Range(int.MinValue, int.MaxValue)));
            Map.OnMoved += HandleMoved;
            corridorBuilder.Build(Map.Graph.Seed, Map.Graph.FloorCount + 1);
            evt.Door.Travel(player);
            player.transform.rotation = layout.Facing;
            ShowSigns(0, Map.Graph.GetFloor(0));
        }

        /// <summary>일반 전투가 끝나면 잠시 뒤 다음 방 표지판을 세운다 (보스전이 끝나면 세우지 않음).</summary>
        /// <param name="evt">전투 종료 이벤트</param>
        private void HandleBattleCleared(BattleClearedEvent evt)
        {
            if (evt.IsBoss || Map == null) return;
            ShowNextSignsAsync().Forget();
        }

        /// <summary>처치 연출을 볼 수 있게 기다린 뒤, 아직 전투 중이면 지금 방 끝에 이어진 노드 표지판을 세운다.</summary>
        private async UniTaskVoid ShowNextSignsAsync()
        {
            if (await UniTask.Delay(TimeSpan.FromSeconds(signDelay), cancellationToken: destroyCancellationToken).SuppressCancellationThrow()) return;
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

        /// <summary>전투에서 나가면 세워 둔 표지판을 치운다.</summary>
        /// <param name="battle">전투 모드인지</param>
        private void HandleBattleChanged(bool battle)
        {
            if (!battle) signBoard.Hide();
        }

        /// <summary>노드로 이동하면 그 층을 단계로 정하고 표지판을 치운 뒤 방 표지판을 띄우고, 보스 여부를 스포너에 알리며 끝 벽을 부수고 다음 방 입구까지 걷게 한다.</summary>
        /// <param name="node">이동한 노드</param>
        private void HandleMoved(MapNode node)
        {
            SetStage(Mathf.Min(node.Floor, sequence.Count - 1));
            signBoard.Hide();
            roomBanner.Show($"방 {node.Floor + 1} / {Map.Graph.FloorCount} · {GetNodeName(node.Type)}");
            spawner.SetNextBoss(node.Type == EMapNodeType.Boss);
            corridorBuilder.OpenGate(node.Floor);   // 층 n을 고를 때 서 있는 방은 n번
            player.WalkTo(layout.GetStandPosition(node.Floor + 1), layout.Facing);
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

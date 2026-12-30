using System;
using System.Collections.Generic;
using Pvp;
using RunStates;
using RunSystem;
using SettingsSystem;
using StateMachineSystem;
using UISystem;
using UnityEngine;

namespace OnlineSystem
{
    // 온라인 대전쟁(시제품): 방에 모인 사람과 빈자리를 채운 봇이 한 방에서 마지막까지 겨룬다
    public class OnlineMode : RunMode
    {
        [SerializeField, Min(2)] private int memberCount = 6;         // 방 인원 (나 포함)
        [SerializeField, Min(1f)] private float waitSeconds = 20f;    // 빠른 시작으로 만든 방이 사람을 기다리는 시간 (초), 지나면 봇으로 채운다
        [SerializeField, Min(5f)] private float prepSeconds = 45f;    // 준비 시간 (초)

        private const float NOTICE_SECONDS = 2f;   // 이보다 오래 끊겼을 때만 다시 잇는 중이라고 알린다

        [SerializeField] private int[] marketRounds = { 3, 7, 11 };   // 준비 전에 공동 시장이 열리는 판
        [SerializeField] private int[] edictRounds = { 1, 5, 9 };     // 준비 전에 칙령을 고르는 판

        [SerializeField] private OnlineRoom room;
        [SerializeField] private OnlineLobbyUI lobbyUI;
        [SerializeField] private LobbyDrawer lobbyDrawer;
        [SerializeField] private SpectateStage stage;
        [SerializeField] private DuelSender sender;     // 내가 계산하는 대결을 보낸다
        [SerializeField] private DuelReplica replica;   // 상대가 계산하는 내 대결을 받아 그린다
        [SerializeField] private EdictUI edictUI;
        [SerializeField] private MarketUI marketUI;
        [SerializeField] private TimelineUI timelineUI;

        private OnlineLobby lobby;
        public OnlineLobby Lobby => lobby;   // 시험에서 방 상태를 읽는다
        private StateMachine machine;
        private Lobby schedule;              // 기존 화면과 상태가 일정을 읽는 용도로만 쓴다
        private RunContext context;
        private SoundSettings soundSettings;   // 백그라운드 소리 옵션, 방에서 나오면 이 값으로 되돌린다

        /// <summary>방과 온라인 상태를 만들어 방 목록부터 돌린다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="quit">정산을 닫으면 부를 콜백</param>
        /// <returns>판 진행 상태 머신</returns>
        public override StateMachine CreateStates(RunContext context, Action quit)
        {
            this.context = context;
            soundSettings = Managers.Settings.Sound;
            PvpServer.Offline = true;
            List<EdictData> edicts = Managers.Resource.GetAll<EdictData>();
            schedule = new Lobby(context, 2, marketRounds, edictRounds, edicts, 0);
            lobby = new OnlineLobby(room, context, memberCount, marketRounds, edictRounds, edicts);
            lobby.OnStarted += HandleStarted;
            lobby.OnRemoved += HandleRemoved;
            room.OnClosed += HandleClosed;
            lobbyUI.gameObject.SetActive(false);
            timelineUI.gameObject.SetActive(false);
            stage.Init(context);
            Spectator spectator = new Spectator(context, lobby, lobbyUI, stage);
            WaitingRoom waiting = new WaitingRoom(room, memberCount);
            machine = new StateMachine(new RoomListState(context, new RoomService(), room, waiting, lobby, memberCount, quit));
            machine.AddState(new RoomWaitState(context, room, waiting, lobby, memberCount, waitSeconds));
            machine.AddState(new OnlineEdictState(context, schedule, lobby, edictUI, lobbyUI));
            machine.AddState(new OnlineMarketState(context, schedule, lobby, marketUI));
            machine.AddState(new OnlinePrepState(context, lobby, lobbyUI, spectator, prepSeconds));
            machine.AddState(new OnlineDuelState(context, lobby, lobbyUI, spectator, sender, replica));
            machine.AddState(new OnlineResultState(context, lobby, lobbyUI));
            machine.AddState(new OnlineRunEndState(context, lobby, quit));
            return machine;
        }

        /// <summary>방장이면 봇의 할 일을 진행하고, 남과 겨루거나 대결을 구경하는 동안은 멈춤 메뉴를 열어도, 방에 있는 동안은 창이 뒤로 가도 게임이 흐르게 한다.</summary>
        private void LateUpdate()
        {
            lobby?.Tick(Time.unscaledDeltaTime);
            lobbyUI.ShowReconnecting(room.LostSeconds > NOTICE_SECONDS);
            if (room.IsOnline || stage.IsPlaying) Time.timeScale = stage.Speed;
            if (soundSettings != null) Application.runInBackground = room.IsOnline || soundSettings.PlayInBackground;   // 방에서 소리 옵션을 꺼도 게임은 멈추지 않게 매번 맞춘다
        }

        /// <summary>게임이 시작되면 참가자 목록과 타임라인을 띄운다.</summary>
        private void HandleStarted()
        {
            lobbyUI.Show(lobby);
            lobbyDrawer.Show(machine);
            timelineUI.gameObject.SetActive(true);
            timelineUI.Show(machine, context.Record, schedule);
        }

        /// <summary>늦게 돌아와 봇이 내 자리를 이어받았으면 방을 떠나 정산으로 간다.</summary>
        private void HandleRemoved()
        {
            room.Disconnect();
            HandleClosed();
        }

        /// <summary>겨루던 중에 방이 끝났으면 정산으로 보낸다 (시작 전이면 대기실이 목록으로 돌려보낸다).</summary>
        private void HandleClosed()
        {
            if (lobby.IsStarted) machine.ChangeState<RunEndState>();
        }

        /// <summary>구독을 풀고 서버 연결과 백그라운드 설정을 되돌린다.</summary>
        private void OnDestroy()
        {
            PvpServer.Offline = false;
            if (soundSettings != null) Application.runInBackground = soundSettings.PlayInBackground;
            room.OnClosed -= HandleClosed;
            if (lobby == null) return;
            lobby.OnStarted -= HandleStarted;
            lobby.OnRemoved -= HandleRemoved;
        }
    }
}

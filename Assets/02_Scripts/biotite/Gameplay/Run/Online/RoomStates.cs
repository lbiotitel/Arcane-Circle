using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RunSystem;
using StateMachineSystem;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace OnlineSystem
{
    // 방 목록: 방을 만들거나 고르거나 빠른 시작으로 대기실에 들어간다, 빠른 시작이 연결되지 않으면 혼자 봇과 시작한다
    public class RoomListState : State
    {
        private const float REFRESH_SECONDS = 5f;   // 목록을 저절로 새로 받는 간격 (초)

        private readonly RunContext context;
        private readonly RoomService service;
        private readonly OnlineRoom room;
        private readonly WaitingRoom waiting;
        private readonly OnlineLobby lobby;
        private readonly OnlineFlow flow;
        private readonly int capacity;
        private readonly Action quit;

        private RoomListUI listUI;
        private Func<UniTask<ISession>> opening;   // 누른 버튼의 들어가는 방법, 없으면 null
        private bool isQuick;                      // 빠른 시작을 눌렀는지
        private float refreshLeft;                 // 목록을 다시 받을 때까지 (초)

        private RoomGuest Me => RoomGuest.Create(context);

        /// <summary>방 서비스와 연결, 대기실을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="service">방 서비스</param>
        /// <param name="room">방 연결</param>
        /// <param name="waiting">대기실</param>
        /// <param name="lobby">방</param>
        /// <param name="capacity">방 인원</param>
        /// <param name="quit">타이틀로 돌아갈 콜백</param>
        public RoomListState(RunContext context, RoomService service, OnlineRoom room, WaitingRoom waiting, OnlineLobby lobby, int capacity, Action quit)
        {
            this.context = context;
            this.service = service;
            this.room = room;
            this.waiting = waiting;
            this.lobby = lobby;
            this.capacity = capacity;
            this.quit = quit;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>목록 팝업을 띄우고 방을 받기 시작한다.</summary>
        public override void Enter()
        {
            flow.ClearStage();
            opening = null;
            refreshLeft = 0f;
            listUI = Managers.UI.Popup.Open<RoomListUI>();
            listUI.SetBusy(false);
            listUI.ShowProfile(context.PlayerName, context.FactionOf(context.Faction));
            listUI.ShowRooms(Array.Empty<RoomInfo>(), context.FactionOf);
            listUI.ShowStatus("방 목록을 받는 중");
            listUI.OnCreateClicked += HandleCreate;
            listUI.OnQuickClicked += HandleQuick;
            listUI.OnRefreshClicked += HandleRefresh;
            listUI.OnRoomClicked += HandleRoom;
            listUI.OnExitClicked += quit;
            flow.Start(RunAsync);
        }

        /// <summary>목록 받기를 멈추고 팝업을 닫는다.</summary>
        public override void Exit()
        {
            flow.Stop();
            listUI.OnCreateClicked -= HandleCreate;
            listUI.OnQuickClicked -= HandleQuick;
            listUI.OnRefreshClicked -= HandleRefresh;
            listUI.OnRoomClicked -= HandleRoom;
            listUI.OnExitClicked -= quit;
            Managers.UI.Popup.Close(listUI);
        }

        /// <summary>누른 것이 있으면 들어가고, 없으면 간격마다 목록을 새로 받는다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            await UniTask.WaitWhile(() => room.IsClosing, cancellationToken: token);   // 방금 나온 방이 서버에서 사라진 뒤 목록을 받는다
            while (true)
            {
                await UniTask.Yield(token);
                refreshLeft -= Time.unscaledDeltaTime;
                if (opening != null) await EnterRoomAsync(token);
                else if (refreshLeft <= 0f) await RefreshAsync(token);
            }
        }

        /// <summary>누른 방법으로 들어가 대기실로 넘긴다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask EnterRoomAsync(CancellationToken token)
        {
            Func<UniTask<ISession>> open = opening;
            opening = null;
            listUI.SetBusy(true);
            listUI.ShowStatus("들어가는 중");
            waiting.Open(isQuick);
            lobby.ForgetRoom();
            bool isConnected = await room.ConnectAsync(open, token);
            token.ThrowIfCancellationRequested();
            if (isConnected || isQuick)
            {
                context.Machine.ChangeState<RoomWaitState>();
                return;
            }
            waiting.Close();
            listUI.SetBusy(false);
            listUI.ShowStatus("방에 들어가지 못했습니다");
            refreshLeft = REFRESH_SECONDS;
        }

        /// <summary>목록을 받아 보인다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RefreshAsync(CancellationToken token)
        {
            refreshLeft = REFRESH_SECONDS;
            try
            {
                List<RoomInfo> rooms = await service.QueryAsync();
                token.ThrowIfCancellationRequested();
                rooms.RemoveAll(info => info.Id == room.RemovedId);
                listUI.ShowRooms(rooms, context.FactionOf);
                listUI.ShowStatus(string.Empty);
            }
            catch (Exception exception) when (!(exception is OperationCanceledException))
            {
                Debug.LogWarning($"[Online] 방 목록을 받지 못했습니다: {exception.Message}");
                if (!token.IsCancellationRequested) listUI.ShowStatus("서버에 연결하지 못했습니다. 빠른 시작은 봇과 겨룹니다");
            }
        }

        /// <summary>방 만들기를 적어 둔다.</summary>
        private void HandleCreate()
        {
            isQuick = false;
            opening = () => service.CreateAsync(Me, capacity);
        }

        /// <summary>빠른 시작을 적어 둔다.</summary>
        private void HandleQuick()
        {
            isQuick = true;
            opening = () => service.QuickAsync(Me, capacity);
        }

        /// <summary>고른 방에 들어가기를 적어 둔다.</summary>
        /// <param name="id">방 id</param>
        private void HandleRoom(string id)
        {
            isQuick = false;
            opening = () => service.JoinAsync(id);
        }

        /// <summary>목록을 바로 다시 받게 한다.</summary>
        private void HandleRefresh()
        {
            refreshLeft = 0f;
        }
    }

    // 대기실: 모인 사람과 준비를 보이고, 방장이 시작하면 게임으로, 나가거나 방이 없어지면 목록으로 넘긴다
    public class RoomWaitState : State
    {
        private readonly RunContext context;
        private readonly OnlineRoom room;
        private readonly WaitingRoom waiting;
        private readonly OnlineLobby lobby;
        private readonly OnlineFlow flow;
        private readonly int capacity;
        private readonly float autoSeconds;

        private RoomWaitUI waitUI;

        /// <summary>방 연결과 대기실을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="room">방 연결</param>
        /// <param name="waiting">대기실</param>
        /// <param name="lobby">방</param>
        /// <param name="capacity">방 인원</param>
        /// <param name="autoSeconds">빠른 시작으로 만든 방이 저절로 시작할 때까지 (초)</param>
        public RoomWaitState(RunContext context, OnlineRoom room, WaitingRoom waiting, OnlineLobby lobby, int capacity, float autoSeconds)
        {
            this.context = context;
            this.room = room;
            this.waiting = waiting;
            this.lobby = lobby;
            this.capacity = capacity;
            this.autoSeconds = autoSeconds;
            flow = new OnlineFlow(context, lobby);
        }

        /// <summary>대기실 팝업을 띄우고 나를 소개한다.</summary>
        public override void Enter()
        {
            waitUI = Managers.UI.Popup.Open<RoomWaitUI>();
            waitUI.OnActionClicked += HandleAction;
            waitUI.OnLeaveClicked += HandleLeave;
            waiting.OnChanged += Refresh;
            room.OnRelinked += HandleRelinked;
            waiting.SayHello(RoomGuest.Create(context));
            Refresh();
            flow.Start(RunAsync);
        }

        /// <summary>대기실을 닫는다.</summary>
        public override void Exit()
        {
            flow.Stop();
            waiting.Close();
            waiting.OnChanged -= Refresh;
            room.OnRelinked -= HandleRelinked;
            waitUI.OnActionClicked -= HandleAction;
            waitUI.OnLeaveClicked -= HandleLeave;
            Managers.UI.Popup.Close(waitUI);
        }

        /// <summary>시작할 때까지 기다린다, 연결이 없으면 바로 봇과 시작한다.</summary>
        /// <param name="token">멈출 토큰</param>
        /// <returns>작업</returns>
        private async UniTask RunAsync(CancellationToken token)
        {
            await UniTask.Yield(token);   // 상태에 다 들어온 뒤 넘긴다
            if (!room.IsOnline) Begin();
            float left = autoSeconds;
            while (!lobby.IsStarted)
            {
                if (!room.IsOnline || lobby.IsMissed)
                {
                    HandleLeave();
                    return;
                }
                waiting.Tick(Time.unscaledDeltaTime);
                if (room.LostSeconds > 0f) waitUI.ShowStatus("다시 연결하는 중", string.Empty);
                if (room.IsHost && waiting.IsAuto && !waiting.IsGathering)
                {
                    if (waiting.SecondsLeft != WaitingRoom.NO_COUNTDOWN) left = Mathf.Min(left, waiting.SecondsLeft);   // 방장이 바뀌어도 세던 시간을 잇는다
                    left -= Time.unscaledDeltaTime;
                    waiting.Announce(Mathf.Max(0, Mathf.CeilToInt(left)));
                    if (left <= 0f || waiting.IsFull) Begin();
                }
                await UniTask.Yield(token);
            }
            await flow.LeaveAsync(EOnlinePhase.Waiting, token);
        }

        /// <summary>방을 잠그고 모인 사람으로 시작한다 (방장만).</summary>
        private void Begin()
        {
            waiting.Close();
            room.Lock();
            lobby.Begin(waiting.Guests);
        }

        /// <summary>방장이면 시작하고 참가자면 준비를 켜고 끈다.</summary>
        private void HandleAction()
        {
            if (lobby.IsStarted) return;
            if (!room.IsHost) waiting.ToggleReady();
            else if (waiting.CanStart) Begin();
        }

        /// <summary>방에서 나가 목록으로 돌아간다.</summary>
        private void HandleLeave()
        {
            if (lobby.IsStarted) return;
            room.Disconnect();
            context.Machine.ChangeState<RoomListState>();
        }

        /// <summary>내가 새 방장이 됐으면 방 목록에 내 이름이 보이게 한다.</summary>
        private void HandleRelinked()
        {
            if (room.IsHost) room.SaveHost(RoomGuest.Create(context));
        }

        /// <summary>자리와 버튼, 안내를 다시 그린다.</summary>
        private void Refresh()
        {
            waitUI.ShowGuests(waiting, capacity, context.FactionOf);
            bool isAuto = waiting.SecondsLeft != WaitingRoom.NO_COUNTDOWN;
            if (room.IsHost) waitUI.ShowAction("시작", waiting.CanStart, waiting.CanStart);
            else waitUI.ShowAction(IsMeReady() ? "준비 취소" : "준비", true, !IsMeReady());
            if (isAuto) waitUI.ShowStatus("곧 빈자리를 봇으로 채워 시작합니다", waiting.SecondsLeft.ToString());
            else waitUI.ShowStatus(room.IsHost ? "모두 준비하면 시작할 수 있습니다" : "방장이 시작하기를 기다리는 중", string.Empty);
        }

        /// <summary>내가 준비했는지 본다.</summary>
        /// <returns>준비했는지</returns>
        private bool IsMeReady()
        {
            foreach (RoomGuest guest in waiting.Guests) if (waiting.IsMine(guest)) return guest.isReady;
            return false;
        }
    }
}

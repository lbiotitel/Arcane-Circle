using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Rank;
using RunSystem;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace OnlineSystem
{
    // 방에서 주고받는 메시지 종류
    public enum ERoomMessage
    {
        Hello,        // 참가자 → 방장: 이름과 종족
        Waiting,      // 방장 → 모두: 대기실에 모인 사람과 준비, 남은 시간
        Start,        // 방장 → 모두: 확정된 방 사람과 난수 씨앗
        Phase,        // 방장 → 모두: 다음 단계와 판 번호
        Edict,        // 고른 칙령 (올릴 때와 뿌릴 때 같이 쓴다)
        MarketPick,   // 시장에서 고른 칸
        Build,        // 짓는 중인 성 배치, 구경하는 사람에게만 쓰인다 (올릴 때와 뿌릴 때 같이 쓴다)
        Castle,       // 대결에 낼 성 배치
        Withdraw,     // 참가자 → 방장: 낸 배치를 거둠
        Draw,         // 방장 → 모두: 판을 열 때 미리 뽑은 대진
        Pairs,        // 방장 → 모두: 배치가 모두 모여 그 대진으로 대결을 시작함
        Watch,        // 참가자 → 방장: 구경할 대진 번호, 그만 보면 -1
        Result,       // 계산한 사람 → 방장: 대결 결과와 상대에게 돌려줄 것
        Decided,      // 방장 → 모두: 대진 하나의 확정 결과
        Standing,     // 방장 → 모두: 하트와 순위
        Ready,        // 참가자 → 방장: 대기실에서는 준비를 켜고 끔, 게임에서는 결과를 다 봄
        Left,         // 방장 → 모두: 나간 사람을 봇이 이어받음
        Rejoin,       // 참가자 → 새 방장: 다시 이어진 나와 마지막으로 받은 순번, 최근에 받은 메시지
        NewHost,      // 새 방장 → 모두: 방장 자리가 바뀜
        PrepReady     // 방장 → 모두: 대결 준비를 켜거나 끈 사람, 화면 표시에만 쓴다
    }

    // 방 사람 한 명의 소개
    [Serializable]
    public class RoomGuest
    {
        private const int NO_RP = -1;   // RP를 받지 못한 사람

        public string name;
        public EFaction faction;
        public int rp = NO_RP;
        public bool isBot;
        public bool isReady;
        public string playerId = string.Empty;   // 다시 이어져도 바뀌지 않는 번호, 봇이면 빈 글
        public ulong clientId;                   // 지금 방장에게 이어진 접속 번호

        public bool HasRp => rp > NO_RP;

        /// <summary>내 소개를 만든다.</summary>
        /// <param name="context">내 판 묶음</param>
        /// <returns>소개</returns>
        public static RoomGuest Create(RunContext context)
        {
            return new RoomGuest { name = context.PlayerName, faction = context.Faction, rp = RankServer.Mine?.Rp ?? NO_RP };
        }
    }

    // 메시지 하나, 종류마다 쓰는 칸만 채운다
    [Serializable]
    public class RoomMessage
    {
        public ERoomMessage kind;
        public int order;     // 방장이 뿌린 순번 (1부터), 놓쳐도 되는 메시지는 0
        public int member;    // 방 자리 번호 (대진 결과면 대진 번호)
        public int value;
        public int round;
        public string text;   // 이름이나 배치 JSON
        public List<int> numbers = new List<int>();
        public List<RoomGuest> guests = new List<RoomGuest>();
        public List<string> bundle = new List<string>();   // JSON 여러 개: 봇의 예비본이나 최근에 받은 메시지
    }

    // 방 연결: 참가자는 방장에게 보내고 방장은 모두에게 뿌린다 (시험에서는 가짜 연결을 쓴다)
    public interface IRoomLink
    {
        /// <summary>방장인지, 연결이 없으면 혼자 방장이고 다시 잇는 중에는 아무도 방장이 아니다.</summary>
        bool IsHost { get; }

        /// <summary>방장이 바뀌어도 그대로인 내 번호.</summary>
        string PlayerId { get; }

        /// <summary>내 접속 번호.</summary>
        ulong LocalId { get; }

        /// <summary>방장이 참가자의 메시지를 받음 (보낸 사람, 메시지).</summary>
        event Action<ulong, RoomMessage> OnRequested;

        /// <summary>방장이 참가자가 계산한 대결 장면을 받음 (보낸 사람, 장면).</summary>
        event Action<ulong, byte[]> OnFrameRequested;

        /// <summary>참가자가 볼 대결 장면을 방장에게서 받음.</summary>
        event Action<byte[]> OnFrame;

        /// <summary>방장이 뿌린 메시지를 받음, 방장 자신도 받는다.</summary>
        event Action<RoomMessage> OnBroadcast;

        /// <summary>방장이 참가자가 나간 것을 앎.</summary>
        event Action<ulong> OnLeft;

        /// <summary>방장이 나간 뒤 새 방장과 다시 이어짐, 새 방장 자신도 받는다.</summary>
        event Action OnRelinked;

        /// <summary>방장에게 보낸다, 다시 잇는 중이면 버려진다.</summary>
        /// <param name="message">메시지</param>
        void Send(RoomMessage message);

        /// <summary>내가 계산한 대결 장면을 방장에게 보낸다.</summary>
        /// <param name="frame">장면</param>
        void SendFrame(byte[] frame);

        /// <summary>방장이 대결 장면을 보는 사람에게만 전한다.</summary>
        /// <param name="frame">장면</param>
        /// <param name="targets">볼 사람, 방장은 넣지 않는다</param>
        void RelayFrame(byte[] frame, IReadOnlyList<ulong> targets);

        /// <summary>방장이 모두에게 뿌린다.</summary>
        /// <param name="message">메시지</param>
        void Broadcast(RoomMessage message);
    }

    // 들어간 방의 사람들과 릴레이로 메시지를 주고받는다, 연결이 없으면 혼자 방장인 방으로 움직인다 (방을 만들고 찾는 것은 RoomService가 한다)
    public class OnlineRoom : MonoBehaviour, IRoomLink
    {
        private const string MESSAGE_NAME = "Room";
        private const string FRAME_NAME = "Duel";
        private const float CONNECT_LIMIT = 20f;   // 접속을 기다리는 최대 시간 (초)
        private const float RELINK_LIMIT = 40f;    // 새 방장과 다시 이어지기를 기다리는 최대 시간 (초)
        private const int LENGTH_BYTES = sizeof(int);

        private NetworkManager network;
        private ISession session;
        private int attempt;   // 접속 시도 번호, 늦게 끝난 옛 시도를 버린다

        public bool IsClosing { get; private set; }     // 나가기가 서버에서 아직 끝나지 않았는지
        public string RemovedId { get; private set; }   // 내가 마지막으로 없앤 방, 서버 목록에 잠시 남을 수 있다

        public bool IsOnline { get; private set; }
        public bool IsLinked => messaging != null;       // 지금 방장과 이어져 있는지
        public float LostSeconds { get; private set; }   // 다시 잇는 중이면 끊긴 뒤로 흐른 시간 (초), 아니면 0
        private CustomMessagingManager messaging;        // 듣고 있는 전달 창구, 네트워크를 다시 켜면 새것으로 바뀐다
        public bool IsHost => !IsOnline || IsLinked && network.IsServer;
        public string PlayerId { get; private set; } = string.Empty;
        public ulong LocalId => IsOnline ? network.LocalClientId : NetworkManager.ServerClientId;

        public event Action<ulong, RoomMessage> OnRequested;
        public event Action<RoomMessage> OnBroadcast;
        public event Action<ulong, byte[]> OnFrameRequested;
        public event Action<byte[]> OnFrame;
        public event Action<ulong> OnLeft;
        public event Action OnRelinked;
        public event Action OnClosed;   // 연결이 끊기고 다시 잇지 못함

        #region 접속

        /// <summary>네트워크를 준비하고 받은 방법으로 방에 들어간다.</summary>
        /// <param name="open">방에 들어가는 방법 (만들기·빠른 시작·골라 들어가기)</param>
        /// <param name="token">기다림을 멈출 토큰</param>
        /// <returns>연결했는지 (실패하거나 오래 걸리면 false)</returns>
        public async UniTask<bool> ConnectAsync(Func<UniTask<ISession>> open, CancellationToken token)
        {
            int current = ++attempt;
            CreateNetwork();
            UniTask limit = UniTask.Delay(TimeSpan.FromSeconds(CONNECT_LIMIT), DelayType.UnscaledDeltaTime, cancellationToken: token);
            (bool isFinished, bool isOpened) = await UniTask.WhenAny(OpenAsync(open, current), limit);
            if (isFinished && isOpened) return true;
            Disconnect();
            return false;
        }

        /// <summary>방에 들어가 메시지를 듣기 시작한다, 그사이 그만뒀으면 도로 나간다.</summary>
        /// <param name="open">방에 들어가는 방법</param>
        /// <param name="current">접속 시도 번호</param>
        /// <returns>연결했는지</returns>
        private async UniTask<bool> OpenAsync(Func<UniTask<ISession>> open, int current)
        {
            try
            {
                ISession opened = await open();
                if (current != attempt)
                {
                    await LeaveAsync(opened);
                    return false;
                }
                session = opened;
                Listen();
                Debug.Log($"[Online] 방 접속: {(IsHost ? "방장" : "참가자")} {session.PlayerCount}/{session.MaxPlayers}, 방 {session.Id}");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Online] 방에 들어가지 못했습니다: {exception.Message}");
                return false;
            }
        }

        /// <summary>네트워크 관리자를 만든다, 씬 전환은 우리가 하므로 씬 맞추기는 끈다.</summary>
        private void CreateNetwork()
        {
            GameObject holder = new GameObject("OnlineNetwork");
            holder.SetActive(false);   // 설정을 넣기 전에 켜지지 않게 한다
            UnityTransport transport = holder.AddComponent<UnityTransport>();
            network = holder.AddComponent<NetworkManager>();
            network.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false };
            holder.SetActive(true);
        }

        /// <summary>메시지와 나간 사람을 듣기 시작한다.</summary>
        private void Listen()
        {
            IsOnline = true;
            PlayerId = session.CurrentPlayer.Id;
            session.SessionHostChanged += HandleHostChanged;
            network.OnClientDisconnectCallback += HandleDisconnected;
            OpenMessaging();
        }

        /// <summary>지금 켜진 네트워크의 창구에서 메시지와 장면을 듣는다.</summary>
        private void OpenMessaging()
        {
            messaging = network.CustomMessagingManager;
            messaging.RegisterNamedMessageHandler(MESSAGE_NAME, HandleMessage);
            messaging.RegisterNamedMessageHandler(FRAME_NAME, HandleFrame);
        }

        /// <summary>새 방장의 소개를 방 목록에 보이게 바꾼다.</summary>
        /// <param name="host">나의 소개</param>
        public void SaveHost(RoomGuest host)
        {
            if (IsOnline && session.IsHost) RoomService.SaveHostAsync(session.AsHost(), host).Forget();
        }

        /// <summary>더 들어오지 못하게 방을 잠근다.</summary>
        public void Lock()
        {
            if (IsOnline && session.IsHost) LockAsync(session.AsHost()).Forget();
        }

        /// <summary>방을 잠근 것을 서비스에 알린다, 실패해도 게임은 계속한다.</summary>
        /// <param name="host">방장의 방</param>
        /// <returns>작업</returns>
        private static async UniTaskVoid LockAsync(IHostSession host)
        {
            try
            {
                host.IsLocked = true;
                await host.SavePropertiesAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Online] 방을 잠그지 못했습니다: {exception.Message}");
            }
        }

        /// <summary>방에서 나가 혼자 방장인 상태로 돌아간다.</summary>
        public void Disconnect()
        {
            attempt++;
            IsOnline = false;
            messaging = null;
            LostSeconds = 0f;
            if (session != null) session.SessionHostChanged -= HandleHostChanged;
            if (network != null) network.OnClientDisconnectCallback -= HandleDisconnected;
            CloseAsync(session, network).Forget();
            session = null;
            network = null;
        }

        /// <summary>방을 나가고 네트워크를 치운다.</summary>
        /// <param name="session">나갈 방, 없으면 null</param>
        /// <param name="network">치울 네트워크, 없으면 null</param>
        /// <returns>작업</returns>
        private async UniTaskVoid CloseAsync(ISession session, NetworkManager network)
        {
            IsClosing = true;
            if (session != null && IsLast(session)) RemovedId = session.Id;
            try
            {
                if (session != null) await LeaveAsync(session);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Online] 방 나가기 실패: {exception.Message}");
            }
            if (network != null)
            {
                network.Shutdown();
                Destroy(network.gameObject);
            }
            IsClosing = false;
        }

        /// <summary>내가 나가면 아무도 남지 않는지 본다.</summary>
        /// <param name="session">나갈 방</param>
        /// <returns>혼자 남은 방장인지</returns>
        private static bool IsLast(ISession session)
        {
            return session.IsHost && session.PlayerCount <= 1;
        }

        /// <summary>방에서 나간다, 혼자 남았으면 방을 없애고 아니면 서비스가 남은 사람을 새 방장으로 정한다.</summary>
        /// <param name="session">나갈 방</param>
        /// <returns>작업</returns>
        private static async UniTask LeaveAsync(ISession session)
        {
            if (IsLast(session)) await session.AsHost().DeleteAsync();
            else await session.LeaveAsync();
        }

        /// <summary>씬을 떠나면 방에서도 나간다.</summary>
        private void OnDestroy()
        {
            Disconnect();
        }

        #endregion

        #region 방장이 바뀔 때

        /// <summary>참가자가 나갔으면 알리고, 내 연결이 끊겼으면 다시 잇기를 기다린다.</summary>
        /// <param name="clientId">끊긴 사람</param>
        private void HandleDisconnected(ulong clientId)
        {
            if (!IsLinked) return;
            if (network.IsServer && clientId != network.LocalClientId) OnLeft?.Invoke(clientId);
            else LoseHost();
        }

        /// <summary>끊긴 것을 알기 전에 서비스가 먼저 방장을 바꿨으면 바로 새 방장을 기다린다.</summary>
        /// <param name="hostId">새 방장</param>
        private void HandleHostChanged(string hostId)
        {
            Debug.Log($"[Online] 방장이 바뀜: {(hostId == PlayerId ? "나" : "다른 사람")}");
            if (IsLinked) LoseHost();
        }

        /// <summary>방장을 잃으면 새 방장을 기다리고, 내가 방장이었으면 돌아갈 자리가 없어 방을 끝낸다.</summary>
        private void LoseHost()
        {
            if (network.IsServer) Close();
            else RelinkAsync(messaging).Forget();
        }

        /// <summary>서비스가 새 방장의 네트워크를 켜 주기를 기다렸다가 다시 듣고 알린다.</summary>
        /// <param name="lost">끊긴 전달 창구</param>
        /// <returns>작업</returns>
        private async UniTaskVoid RelinkAsync(CustomMessagingManager lost)
        {
            int current = attempt;
            messaging = null;
            Debug.Log("[Online] 방장과 끊겨 다시 잇는 중");
            while (LostSeconds < RELINK_LIMIT)
            {
                await UniTask.Yield();
                if (current != attempt) return;
                LostSeconds += Time.unscaledDeltaTime;
                CustomMessagingManager opened = network.CustomMessagingManager;
                if (opened == null || opened == lost || !network.IsConnectedClient) continue;
                OpenMessaging();
                Debug.Log($"[Online] {LostSeconds:0.0}초 만에 다시 이어짐: {(IsHost ? "새 방장" : "참가자")}");
                LostSeconds = 0f;
                OnRelinked?.Invoke();
                return;
            }
            Close();
        }

        /// <summary>방을 떠나고 방이 끝난 것을 알린다.</summary>
        private void Close()
        {
            Disconnect();
            OnClosed?.Invoke();
        }

        #endregion

        #region 메시지

        /// <summary>방장에게 보낸다, 내가 방장이면 바로 받는다.</summary>
        /// <param name="message">메시지</param>
        public void Send(RoomMessage message)
        {
            if (IsHost) OnRequested?.Invoke(LocalId, message);
            else if (IsLinked) Write(message, new[] { NetworkManager.ServerClientId });
        }

        /// <summary>남에게 먼저 보내고 나도 받는다 (받으며 또 뿌려도 순서가 지켜진다).</summary>
        /// <param name="message">메시지</param>
        public void Broadcast(RoomMessage message)
        {
            if (IsOnline)
            {
                ulong[] others = network.ConnectedClientsIds.Where(id => id != network.LocalClientId).ToArray();
                if (others.Length > 0) Write(message, others);
            }
            OnBroadcast?.Invoke(message);
        }

        /// <summary>대결 장면을 방장에게 보낸다, 내가 방장이면 바로 받는다.</summary>
        /// <param name="frame">장면</param>
        public void SendFrame(byte[] frame)
        {
            if (IsHost) OnFrameRequested?.Invoke(LocalId, frame);
            else if (IsLinked) WriteBytes(FRAME_NAME, frame, new[] { NetworkManager.ServerClientId });
        }

        /// <summary>대결 장면을 보는 사람에게만 전한다.</summary>
        /// <param name="frame">장면</param>
        /// <param name="targets">볼 사람</param>
        public void RelayFrame(byte[] frame, IReadOnlyList<ulong> targets)
        {
            if (IsOnline && targets.Count > 0) WriteBytes(FRAME_NAME, frame, targets);
        }

        /// <summary>메시지를 JSON으로 바꿔 보낸다.</summary>
        /// <param name="message">메시지</param>
        /// <param name="targets">받을 사람</param>
        private void Write(RoomMessage message, IReadOnlyList<ulong> targets)
        {
            WriteBytes(MESSAGE_NAME, Encoding.UTF8.GetBytes(JsonUtility.ToJson(message)), targets);
        }

        /// <summary>바이트를 순서대로 빠짐없이 보낸다.</summary>
        /// <param name="name">메시지 이름</param>
        /// <param name="bytes">내용</param>
        /// <param name="targets">받을 사람</param>
        private void WriteBytes(string name, byte[] bytes, IReadOnlyList<ulong> targets)
        {
            using FastBufferWriter writer = new FastBufferWriter(bytes.Length + LENGTH_BYTES, Allocator.Temp);
            writer.WriteValueSafe(bytes.Length);
            writer.WriteBytesSafe(bytes);
            messaging.SendNamedMessage(name, targets, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        /// <summary>받은 메시지를 푼다, 방장이면 요청으로 참가자면 뿌린 것으로 알린다.</summary>
        /// <param name="sender">보낸 사람</param>
        /// <param name="reader">내용</param>
        private void HandleMessage(ulong sender, FastBufferReader reader)
        {
            RoomMessage message = JsonUtility.FromJson<RoomMessage>(Encoding.UTF8.GetString(ReadBytes(reader)));
            if (IsHost) OnRequested?.Invoke(sender, message);
            else OnBroadcast?.Invoke(message);
        }

        /// <summary>받은 대결 장면을 알린다.</summary>
        /// <param name="sender">보낸 사람</param>
        /// <param name="reader">내용</param>
        private void HandleFrame(ulong sender, FastBufferReader reader)
        {
            byte[] frame = ReadBytes(reader);
            if (IsHost) OnFrameRequested?.Invoke(sender, frame);
            else OnFrame?.Invoke(frame);
        }

        /// <summary>길이와 함께 적힌 바이트를 읽는다.</summary>
        /// <param name="reader">내용</param>
        /// <returns>바이트</returns>
        private static byte[] ReadBytes(FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);
            byte[] bytes = new byte[length];
            reader.ReadBytesSafe(ref bytes, length);
            return bytes;
        }

        #endregion
    }
}

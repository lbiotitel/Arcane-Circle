using System;
using System.Collections.Generic;

namespace OnlineSystem
{
    // 게임을 시작하기 전의 대기실: 들어온 사람과 준비 상태를 방장이 모아 모두에게 뿌린다
    public class WaitingRoom
    {
        public const int NO_COUNTDOWN = -1;   // 저절로 시작하지 않는 방
        private const float GATHER_LIMIT = 10f;   // 방장이 바뀐 뒤 남은 사람이 다시 모이기를 기다리는 최대 시간 (초)

        private readonly IRoomLink link;
        private readonly int capacity;
        private bool isOpen;   // 대기 중인지, 시작했거나 나갔으면 받지 않는다
        private RoomGuest me;  // 마지막으로 앉아 있던 내 모습, 다시 앉을 때 쓴다

        private readonly List<RoomGuest> guests = new List<RoomGuest>();
        public IReadOnlyList<RoomGuest> Guests => guests;   // 첫째가 방장
        public bool IsFull => guests.Count >= capacity;
        public bool CanStart => link.IsHost && !IsGathering && guests.TrueForAll(guest => guest.isReady || IsHostGuest(guest));

        private int expected;       // 방장이 바뀐 뒤 돌아와야 하는 사람 수
        private float gatherLeft;   // 돌아오기를 기다릴 남은 시간 (초)
        public bool IsGathering => gatherLeft > 0f && guests.Count < expected;   // 새 방장이 남은 사람을 기다리는 중인지

        public bool IsAuto { get; private set; }        // 내가 방장이 되면 시간이 지나 저절로 시작할지 (빠른 시작)
        public int SecondsLeft { get; private set; } = NO_COUNTDOWN;   // 저절로 시작할 때까지 (초)

        public event Action OnChanged;   // 사람·준비·남은 시간이 바뀜

        /// <summary>연결과 방 인원을 받고 메시지를 듣는다.</summary>
        /// <param name="link">방 연결</param>
        /// <param name="capacity">방 인원</param>
        public WaitingRoom(IRoomLink link, int capacity)
        {
            this.link = link;
            this.capacity = capacity;
            link.OnRequested += HandleRequest;
            link.OnBroadcast += HandleBroadcast;
            link.OnLeft += HandleLeft;
            link.OnRelinked += HandleRelinked;
        }

        /// <summary>비우고 사람을 받기 시작한다, 접속하기 전에 부른다.</summary>
        /// <param name="isAuto">시간이 지나면 저절로 시작할지</param>
        public void Open(bool isAuto)
        {
            guests.Clear();
            IsAuto = isAuto;
            SecondsLeft = NO_COUNTDOWN;
            gatherLeft = 0f;
            isOpen = true;
        }

        /// <summary>더 받지 않는다.</summary>
        public void Close()
        {
            isOpen = false;
        }

        /// <summary>방장에게 나를 소개한다.</summary>
        /// <param name="me">내 소개</param>
        public void SayHello(RoomGuest me)
        {
            this.me = me;
            me.playerId = link.PlayerId;
            RoomMessage hello = new RoomMessage { kind = ERoomMessage.Hello };
            hello.guests.Add(me);
            link.Send(hello);
        }

        /// <summary>내 준비를 켜고 끈다.</summary>
        public void ToggleReady()
        {
            link.Send(new RoomMessage { kind = ERoomMessage.Ready });
        }

        /// <summary>저절로 시작할 때까지 남은 시간을 알린다 (방장만, 바뀔 때만 보낸다).</summary>
        /// <param name="seconds">남은 시간 (초)</param>
        public void Announce(int seconds)
        {
            if (SecondsLeft == seconds) return;
            SecondsLeft = seconds;
            Share();
        }

        /// <summary>방장의 칸인지 본다.</summary>
        /// <param name="guest">방 사람</param>
        /// <returns>방장인지</returns>
        public bool IsHostGuest(RoomGuest guest)
        {
            return guests.Count > 0 && guests[0] == guest;
        }

        /// <summary>내 칸인지 본다.</summary>
        /// <param name="guest">방 사람</param>
        /// <returns>나인지</returns>
        public bool IsMine(RoomGuest guest)
        {
            return guest.playerId == link.PlayerId;
        }

        /// <summary>방장이 소개와 준비를 받는다.</summary>
        /// <param name="sender">보낸 사람</param>
        /// <param name="message">요청</param>
        private void HandleRequest(ulong sender, RoomMessage message)
        {
            if (!isOpen) return;
            RoomGuest known = guests.Find(guest => guest.clientId == sender);
            if (message.kind == ERoomMessage.Hello && known == null && !IsFull) Welcome(sender, message.guests[0]);
            else if (message.kind == ERoomMessage.Ready && known != null) known.isReady = !known.isReady;
            else return;
            Share();
        }

        /// <summary>새 사람을 앉힌다, 방장은 첫째 칸에 앉고 이름이 겹치면 번호를 붙인다.</summary>
        /// <param name="sender">보낸 사람</param>
        /// <param name="guest">소개</param>
        private void Welcome(ulong sender, RoomGuest guest)
        {
            guests.RemoveAll(other => other.playerId == guest.playerId);
            guest.clientId = sender;
            guest.isReady &= sender != link.LocalId;
            string baseName = guest.name;
            for (int number = 2; guests.Exists(other => other.name == guest.name); number++) guest.name = $"{baseName} {number}";
            guests.Insert(sender == link.LocalId ? 0 : guests.Count, guest);
        }

        /// <summary>방장이 뿌린 대기실 모습을 적용한다.</summary>
        /// <param name="message">메시지</param>
        private void HandleBroadcast(RoomMessage message)
        {
            if (!isOpen || message.kind != ERoomMessage.Waiting) return;
            if (!link.IsHost)
            {
                guests.Clear();
                guests.AddRange(message.guests);
                SecondsLeft = message.value;
                me = guests.Find(IsMine) ?? me;
            }
            OnChanged?.Invoke();
        }

        /// <summary>나간 사람을 뺀다.</summary>
        /// <param name="clientId">나간 사람</param>
        private void HandleLeft(ulong clientId)
        {
            if (isOpen && guests.RemoveAll(guest => guest.clientId == clientId) > 0) Share();
        }

        /// <summary>방장이 바뀌면 알던 내 모습 그대로 다시 앉는다, 새 방장은 자리를 비우고 남은 사람을 다시 받는다.</summary>
        private void HandleRelinked()
        {
            if (!isOpen || me == null) return;
            if (link.IsHost)
            {
                expected = guests.Count - 1;
                gatherLeft = GATHER_LIMIT;
                IsAuto = SecondsLeft != NO_COUNTDOWN;
                guests.Clear();
            }
            SayHello(me);
        }

        /// <summary>새 방장이 남은 사람을 기다리는 시간을 잰다.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!IsGathering) return;
            gatherLeft -= deltaTime;
            if (gatherLeft <= 0f) OnChanged?.Invoke();
        }

        /// <summary>지금 대기실 모습을 모두에게 뿌린다.</summary>
        private void Share()
        {
            link.Broadcast(new RoomMessage { kind = ERoomMessage.Waiting, value = SecondsLeft, guests = new List<RoomGuest>(guests) });
        }
    }
}

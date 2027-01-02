using System;
using System.Collections.Generic;
using System.Linq;
using RunSystem;
using TMPro;
using UnityEngine;

namespace OnlineSystem
{
    // 게임 중 방 사람들의 종족 그림·닉네임·하트·칙령과 지금 기다리는 것을 보인다 (시제품)
    public class OnlineLobbyUI : MonoBehaviour
    {
        [SerializeField] private RoomSlotView slotTemplate;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text watchText;   // 구경하는 사람이나 대결 결과

        [SerializeField] private Sprite nextIcon;      // 다음에 싸울 상대
        [SerializeField] private Sprite watchIcon;     // 보고 있는 사람

        private string status = string.Empty;   // 남은 시간이나 기다리는 것
        private bool isReconnecting;            // 새 방장과 다시 잇는 중인지

        private RoomSlotList slots;
        private List<OnlineMember> shown;   // 칸 순서대로 보이는 사람
        private OnlineLobby lobby;
        private OnlineMember watched;       // 구경하는 사람, 없으면 null

        public event Action<OnlineMember> OnMemberClicked;

        /// <summary>방을 이어 바뀔 때마다 다시 그린다.</summary>
        /// <param name="lobby">시작한 방</param>
        public void Show(OnlineLobby lobby)
        {
            this.lobby = lobby;
            slots = new RoomSlotList(slotTemplate);
            slots.OnClicked += index => OnMemberClicked?.Invoke(shown[index]);
            lobby.OnChanged += Refresh;
            gameObject.SetActive(true);
            ShowStatus(string.Empty);
            ShowWatched(null, string.Empty);
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (lobby != null) lobby.OnChanged -= Refresh;
        }

        /// <summary>남은 시간이나 기다리는 것을 한 줄로 보인다.</summary>
        /// <param name="text">글, 비우면 지운다</param>
        public void ShowStatus(string text)
        {
            status = text;
            DrawStatus();
        }

        /// <summary>다시 잇는 동안 그 자리에 안내를 대신 보인다.</summary>
        /// <param name="isReconnecting">다시 잇는 중인지</param>
        public void ShowReconnecting(bool isReconnecting)
        {
            if (this.isReconnecting == isReconnecting) return;
            this.isReconnecting = isReconnecting;
            DrawStatus();
        }

        /// <summary>안내 한 줄을 그린다.</summary>
        private void DrawStatus()
        {
            statusText.text = isReconnecting ? "다시 연결하는 중" : status;
        }

        /// <summary>구경하는 사람을 목록에 표시하고 안내를 보인다.</summary>
        /// <param name="member">구경하는 사람, 없으면 null</param>
        /// <param name="text">안내, 비우면 숨긴다</param>
        public void ShowWatched(OnlineMember member, string text)
        {
            watched = member;
            watchText.text = text;
            Refresh();
        }

        /// <summary>하트가 많은 사람부터, 탈락한 사람은 순위대로 보인다.</summary>
        private void Refresh()
        {
            shown = lobby.Members.OrderByDescending(member => member.Hearts).ThenBy(member => member.Rank).ToList();
            slots.Show(shown.Select(ToSlot).ToList());
        }

        /// <summary>참가자를 칸 내용으로 바꾼다.</summary>
        /// <param name="member">참가자</param>
        /// <returns>칸 내용</returns>
        private RoomSlot ToSlot(OnlineMember member)
        {
            bool isNext = member == lobby.Opponent && lobby.Phase < EOnlinePhase.Duel;
            Sprite mark = isNext ? nextIcon : null;
            if (member == watched) mark = watchIcon;
            bool isReady = lobby.Phase == EOnlinePhase.Prep && (member.IsBot || member.IsReady);   // 봇은 늘 준비된 것으로 친다
            string state = isReady ? "준비" : string.Empty;
            return new RoomSlot
            {
                Faction = member.Context.FactionOf(member.Context.Faction),
                Title = member.Name,
                Detail = string.Join(" · ", member.Edicts.Select(edict => edict.DisplayName)),
                State = member.IsAlive ? state : $"{member.Rank}위",
                Mark = mark,
                PipCount = member.Hearts,
                IsMine = member == lobby.Player,
                IsFaded = !member.IsAlive
            };
        }
    }
}

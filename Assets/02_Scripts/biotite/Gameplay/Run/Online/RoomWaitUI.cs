using System;
using System.Collections.Generic;
using System.Linq;
using Rank;
using Rank.UI;
using RunSystem;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace OnlineSystem
{
    // 대기실 팝업: 자리마다 움직이는 왕·닉네임·준비 도장을 보이고 준비(방장은 시작)와 나가기를 알린다
    public class RoomWaitUI : UIBase
    {
        private const float GLOW_SPEED = 3.5f;   // 시작 버튼이 빛나는 빠르기 (라디안/초)

        [SerializeField] private RoomSlotView slotTemplate;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text countText;       // 모인 사람 / 방 인원
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text countdownText;   // 저절로 시작할 때까지 남은 초
        private RoomSlotList slots;
        private int shownPeople;   // 직전에 보인 사람 수와 준비한 수, 늘면 소리를 낸다
        private int shownReady;

        [SerializeField] private Button actionButton;      // 방장은 시작, 참가자는 준비
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private CanvasGroup actionGlow;   // 시작할 수 있을 때 빛나는 테두리
        [SerializeField] private Button leaveButton;
        private bool isGlowing;

        public event Action OnActionClicked;
        public event Action OnLeaveClicked;

        /// <summary>버튼과 자리를 잇는다.</summary>
        private void Awake()
        {
            slots = new RoomSlotList(slotTemplate);
            actionButton.onClick.AddListener(() => Click(OnActionClicked));
            leaveButton.onClick.AddListener(() => Click(OnLeaveClicked));
        }

        /// <summary>시작할 수 있는 동안 버튼 테두리를 천천히 빛낸다.</summary>
        private void Update()
        {
            actionGlow.alpha = isGlowing ? (1f + Mathf.Sin(Time.unscaledTime * GLOW_SPEED)) / 2f : 0f;
        }

        /// <summary>다시 열 때 지난 방의 사람 수를 잊는다.</summary>
        protected override void OnOpen()
        {
            shownPeople = 0;
            shownReady = 0;
        }

        /// <summary>자리마다 앉은 사람을 보이고 빈자리는 봇 자리로 보인다.</summary>
        /// <param name="room">대기실</param>
        /// <param name="capacity">방 인원</param>
        /// <param name="factionOf">종족 데이터를 찾는 함수</param>
        public void ShowGuests(WaitingRoom room, int capacity, Func<EFaction, FactionData> factionOf)
        {
            IReadOnlyList<RoomGuest> guests = room.Guests;
            titleText.text = guests.Count > 0 ? $"{guests[0].name}의 방" : "대기실";
            countText.text = $"{guests.Count} / {capacity}";
            List<RoomSlot> contents = guests.Select(guest => ToSlot(room, guest, factionOf(guest.faction))).ToList();
            while (contents.Count < capacity) contents.Add(new RoomSlot { Title = "기다리는 중", Detail = "비면 봇이 들어옵니다" });
            slots.Show(contents);
            PlayChange(guests.Count, guests.Count(guest => guest.isReady));
        }

        /// <summary>큰 버튼의 글과 누를 수 있는지, 빛날지를 바꾼다.</summary>
        /// <param name="text">글</param>
        /// <param name="isEnabled">누를 수 있는지</param>
        /// <param name="isGlowing">빛날지</param>
        public void ShowAction(string text, bool isEnabled, bool isGlowing)
        {
            actionText.text = text;
            actionButton.interactable = isEnabled;
            this.isGlowing = isGlowing;
        }

        /// <summary>안내 한 줄과 남은 초를 보인다.</summary>
        /// <param name="text">글</param>
        /// <param name="countdown">크게 보일 남은 초, 없으면 빈 글</param>
        public void ShowStatus(string text, string countdown)
        {
            statusText.text = text;
            countdownText.text = countdown;
        }

        /// <summary>뒤로를 누르면 나가기로 받는다.</summary>
        protected override void OnBack()
        {
            OnLeaveClicked?.Invoke();
        }

        /// <summary>앉은 사람을 칸 내용으로 바꾼다.</summary>
        /// <param name="room">대기실</param>
        /// <param name="guest">앉은 사람</param>
        /// <param name="faction">그 사람의 종족</param>
        /// <returns>칸 내용</returns>
        private static RoomSlot ToSlot(WaitingRoom room, RoomGuest guest, FactionData faction)
        {
            string ready = guest.isReady ? "준비 완료" : string.Empty;
            ERankTier? tier = guest.HasRp ? RankRules.TierOf(guest.rp) : null;
            return new RoomSlot
            {
                Faction = faction,
                Title = guest.name,
                Detail = tier.HasValue ? $"{faction.DisplayName} · {RankStyle.Tag(tier.Value)}" : faction.DisplayName,
                Tier = tier,
                State = room.IsHostGuest(guest) ? "방장" : ready,
                IsMine = room.IsMine(guest)
            };
        }

        /// <summary>사람이나 준비가 늘었으면 소리를 낸다.</summary>
        /// <param name="people">모인 사람 수</param>
        /// <param name="ready">준비한 사람 수</param>
        private void PlayChange(int people, int ready)
        {
            if (people > shownPeople) Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_START_MATCHING);
            else if (ready > shownReady) Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_BUILD);
            shownPeople = people;
            shownReady = ready;
        }

        /// <summary>클릭 소리를 내고 알린다.</summary>
        /// <param name="clicked">알릴 곳</param>
        private static void Click(Action clicked)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            clicked?.Invoke();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using RunSystem;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace OnlineSystem
{
    // 방 목록 팝업: 내 정보와 열린 방을 보이고 만들기·빠른 시작·새로고침·들어가기를 알린다
    public class RoomListUI : UIBase
    {
        private const float SPIN_SPEED = 160f;   // 방이 없을 때 칼이 도는 속도 (도/초)

        [SerializeField] private RoomSlotView profile;   // 내 왕과 닉네임
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private CanvasGroup group;      // 들어가는 동안 누르지 못하게 한다

        [SerializeField] private RoomSlotView slotTemplate;
        [SerializeField] private GameObject emptyGroup;  // 방이 없을 때 보일 칼과 글
        [SerializeField] private RectTransform emptyIcon;
        private RoomSlotList slots;
        private IReadOnlyList<RoomInfo> rooms = Array.Empty<RoomInfo>();

        [SerializeField] private Button createButton;
        [SerializeField] private Button quickButton;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button exitButton;

        public event Action OnCreateClicked;
        public event Action OnQuickClicked;
        public event Action OnRefreshClicked;
        public event Action OnExitClicked;
        public event Action<string> OnRoomClicked;   // 누른 방 id

        /// <summary>버튼과 목록을 잇는다.</summary>
        private void Awake()
        {
            slots = new RoomSlotList(slotTemplate);
            slots.OnClicked += index => Click(() => OnRoomClicked?.Invoke(rooms[index].Id));
            createButton.onClick.AddListener(() => Click(OnCreateClicked));
            quickButton.onClick.AddListener(() => Click(OnQuickClicked));
            refreshButton.onClick.AddListener(() => Click(OnRefreshClicked));
            exitButton.onClick.AddListener(() => Click(OnExitClicked));
        }

        /// <summary>방이 없는 동안 칼을 세로축으로 돌린다.</summary>
        private void Update()
        {
            if (emptyGroup.activeSelf) emptyIcon.Rotate(0f, SPIN_SPEED * Time.unscaledDeltaTime, 0f);
        }

        /// <summary>내 왕과 닉네임을 보인다.</summary>
        /// <param name="playerName">닉네임</param>
        /// <param name="faction">고른 종족</param>
        public void ShowProfile(string playerName, FactionData faction)
        {
            profile.Show(new RoomSlot { Faction = faction, Title = playerName, Detail = faction.DisplayName });
        }

        /// <summary>방마다 방장의 얼굴·이름·인원을 보이고, 방이 없으면 안내를 보인다.</summary>
        /// <param name="rooms">방 목록</param>
        /// <param name="factionOf">종족 데이터를 찾는 함수</param>
        public void ShowRooms(IReadOnlyList<RoomInfo> rooms, Func<EFaction, FactionData> factionOf)
        {
            this.rooms = rooms;
            emptyGroup.SetActive(rooms.Count == 0);
            slots.Show(rooms.Select(room => new RoomSlot
            {
                Faction = factionOf(room.HostFaction),
                Title = room.Name,
                Detail = $"방장 {room.HostName}",
                PipCount = room.PeopleCount
            }).ToList());
        }

        /// <summary>안내 한 줄을 보인다.</summary>
        /// <param name="text">글, 비우면 지운다</param>
        public void ShowStatus(string text)
        {
            statusText.text = text;
        }

        /// <summary>들어가는 동안 누르지 못하게 한다.</summary>
        /// <param name="isBusy">들어가는 중인지</param>
        public void SetBusy(bool isBusy)
        {
            group.interactable = !isBusy;
        }

        /// <summary>뒤로를 누르면 나가기로 받는다.</summary>
        protected override void OnBack()
        {
            if (group.interactable) OnExitClicked?.Invoke();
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

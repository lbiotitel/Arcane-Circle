using System;
using System.Collections.Generic;
using DG.Tweening;
using Rank;
using Rank.UI;
using RunSystem;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace OnlineSystem
{
    // 한 칸에 보일 내용
    public struct RoomSlot
    {
        public FactionData Faction { get; set; }   // 종족, 빈칸이면 null
        public string Title { get; set; }
        public string Detail { get; set; }         // 이름 아래 한 줄
        public string State { get; set; }          // 도장처럼 찍히는 상태, 비우면 숨긴다
        public ERankTier? Tier { get; set; }       // 랭크 티어, 모르거나 보이지 않을 칸이면 null
        public Sprite Mark { get; set; }           // 이름 옆에 붙는 아이콘, 없으면 null
        public int PipCount { get; set; }          // 켤 점 수 (인원이나 하트)
        public bool IsMine { get; set; }
        public bool IsFaded { get; set; }
    }

    // 종족 색 칸 하나, 방 목록·대기실·내 정보·참가자 목록이 함께 쓴다 (쓰지 않는 부품은 비워 둔다)
    public class RoomSlotView : MonoBehaviour
    {
        private const float FADED_ALPHA = 0.35f;     // 탈락한 칸의 진하기
        private const float EMPTY_PIP_ALPHA = 0.18f; // 꺼진 점의 진하기
        private const float PLATE_TINT = 0.32f;      // 칸 바탕에 섞을 종족 색 비율
        private const float ENTER_SLIDE = 110f;      // 왕이 미끄러져 들어오는 거리
        private const float ENTER_SECONDS = 0.35f;
        private const float STAMP_SCALE = 1.8f;      // 도장과 아이콘이 찍히기 전 크기
        private const float STAMP_SECONDS = 0.22f;
        private const float MARK_GAP = 6f;           // 이름과 아이콘 사이

        private static readonly Color DarkBase = new Color(0.04f, 0.07f, 0.13f, 0.95f);
        private static readonly Color EmptyAccent = new Color(0.23f, 0.29f, 0.42f, 1f);   // 빈칸의 꺾쇠 색

        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button button;           // 누를 수 있는 칸만

        [SerializeField] private Image emblem;            // 얼굴 그림
        [SerializeField] private UISpriteAnimator king;   // 움직이는 왕
        private Vector2 kingHome;

        [SerializeField] private Image plate;             // 종족 색을 옅게 섞을 바탕
        [SerializeField] private Image[] accents = Array.Empty<Image>();   // 종족 색을 그대로 칠할 띠와 꺾쇠
        [SerializeField] private GameObject mineFrame;    // 내 칸 테두리
        [SerializeField] private GameObject emptyMark;    // 빈칸에 보일 그림

        [SerializeField] private Image[] pips = Array.Empty<Image>();

        [SerializeField] private RectTransform stamp;     // 상태 도장
        [SerializeField] private TMP_Text stampText;

        [SerializeField] private Image mark;              // 이름 옆 아이콘 (이름의 자식)

        [SerializeField] private TierIcon tierIcon;       // 티어 그림

        private FactionData faction;   // 지금 보이는 종족, 바뀔 때만 왕이 다시 들어온다
        private string title;

        public int Index { get; set; }   // 목록에서 몇째 칸인지
        public event Action<int> OnClicked;

        /// <summary>버튼을 잇고 왕의 자리를 기억한다.</summary>
        private void Awake()
        {
            if (button != null) button.onClick.AddListener(() => OnClicked?.Invoke(Index));
            if (king != null) kingHome = KingRect().anchoredPosition;
        }

        /// <summary>움직이던 연출을 멈춘다.</summary>
        private void OnDestroy()
        {
            DOTween.Kill(this);
        }

        /// <summary>칸 내용을 그린다, 새 사람이 앉거나 도장이 새로 찍히면 연출한다.</summary>
        /// <param name="slot">보일 내용</param>
        public void Show(RoomSlot slot)
        {
            nameText.text = slot.Title;
            detailText.text = slot.Detail;
            group.alpha = slot.IsFaded ? FADED_ALPHA : 1f;
            if (mineFrame != null) mineFrame.SetActive(slot.IsMine);
            if (emptyMark != null) emptyMark.SetActive(slot.Faction == null);
            ShowPips(slot.PipCount);
            ShowStamp(slot.State);
            ShowMark(slot.Mark);
            ShowTier(slot.Tier);
            if (faction != slot.Faction || title != slot.Title) ShowFaction(slot.Faction);
            title = slot.Title;
        }

        /// <summary>종족의 색과 그림으로 바꾸고 왕을 들여보낸다.</summary>
        /// <param name="next">종족, 빈칸이면 null</param>
        private void ShowFaction(FactionData next)
        {
            faction = next;
            bool hasFaction = faction != null;
            Color color = hasFaction ? FactionStyle.GetColor(faction.Faction) : EmptyAccent;
            foreach (Image accent in accents) accent.color = color;
            if (plate != null) plate.color = hasFaction ? Color.Lerp(DarkBase, color, PLATE_TINT) : DarkBase;
            if (emblem != null)
            {
                emblem.enabled = hasFaction;
                emblem.sprite = hasFaction ? faction.Emblem : null;
            }
            if (king == null) return;
            king.gameObject.SetActive(hasFaction);
            if (!hasFaction) return;
            king.Play(faction.KingFrames);
            RectTransform rect = KingRect();
            rect.anchoredPosition = kingHome + Vector2.left * ENTER_SLIDE;
            DOTween.To(() => rect.anchoredPosition, value => rect.anchoredPosition = value, kingHome, ENTER_SECONDS).SetEase(Ease.OutBack).SetUpdate(true).SetTarget(this);
        }

        /// <summary>앞에서부터 켤 만큼 점을 밝힌다.</summary>
        /// <param name="count">켤 점 수</param>
        private void ShowPips(int count)
        {
            for (int i = 0; i < pips.Length; i++)
            {
                Color color = pips[i].color;
                color.a = i < count ? 1f : EMPTY_PIP_ALPHA;
                pips[i].color = color;
            }
        }

        /// <summary>상태 도장을 보인다, 글이 바뀌면 크게 나타나 찍힌다.</summary>
        /// <param name="state">상태, 비우면 숨긴다</param>
        private void ShowStamp(string state)
        {
            if (stamp == null) return;
            bool hasState = !string.IsNullOrEmpty(state);
            bool isNew = hasState && (!stamp.gameObject.activeSelf || stampText.text != state);
            stamp.gameObject.SetActive(hasState);
            stampText.text = state;
            if (isNew) Pop(stamp);
        }

        /// <summary>아이콘을 이름 바로 뒤에 보인다, 그림이 바뀌면 크게 나타나 찍힌다.</summary>
        /// <param name="icon">아이콘, 없으면 null</param>
        private void ShowMark(Sprite icon)
        {
            if (mark == null) return;
            bool isNew = icon != null && mark.sprite != icon;
            mark.sprite = icon;
            mark.enabled = icon != null;
            RectTransform rect = mark.rectTransform;
            float lastX = nameText.rectTransform.rect.width - rect.rect.width;   // 긴 이름도 하트를 덮지 않는 끝자리
            float x = Mathf.Min(nameText.preferredWidth + MARK_GAP, lastX);
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            if (isNew) Pop(rect);
        }

        /// <summary>티어 그림을 보인다.</summary>
        /// <param name="tier">티어, 없으면 null</param>
        private void ShowTier(ERankTier? tier)
        {
            if (tierIcon == null) return;
            tierIcon.gameObject.SetActive(tier.HasValue);
            if (tier.HasValue) tierIcon.Show(tier.Value);
        }

        /// <summary>크게 나타났다가 제 크기로 찍히게 한다.</summary>
        /// <param name="target">찍을 그림</param>
        private void Pop(RectTransform target)
        {
            target.localScale = Vector3.one * STAMP_SCALE;
            target.DOScale(Vector3.one, STAMP_SECONDS).SetEase(Ease.InCubic).SetUpdate(true).SetTarget(this);
        }

        /// <summary>왕 그림의 자리를 준다.</summary>
        /// <returns>자리</returns>
        private RectTransform KingRect()
        {
            return (RectTransform)king.transform;
        }
    }

    // 꺼 둔 원본 칸을 필요한 만큼 늘어놓는 목록
    public class RoomSlotList
    {
        private readonly RoomSlotView template;
        private readonly List<RoomSlotView> slots = new List<RoomSlotView>();

        public event Action<int> OnClicked;   // 누른 칸 번호

        /// <summary>원본 칸을 받는다.</summary>
        /// <param name="template">꺼 둔 원본 칸</param>
        public RoomSlotList(RoomSlotView template)
        {
            this.template = template;
            template.gameObject.SetActive(false);
        }

        /// <summary>내용 수만큼 칸을 보인다.</summary>
        /// <param name="contents">칸마다 보일 내용</param>
        public void Show(IReadOnlyList<RoomSlot> contents)
        {
            while (slots.Count < contents.Count)
            {
                RoomSlotView slot = UnityEngine.Object.Instantiate(template, template.transform.parent);
                slot.Index = slots.Count;
                slot.OnClicked += index => OnClicked?.Invoke(index);
                slots.Add(slot);
            }
            for (int i = 0; i < slots.Count; i++)
            {
                bool isUsed = i < contents.Count;
                slots[i].gameObject.SetActive(isUsed);
                if (isUsed) slots[i].Show(contents[i]);
            }
        }
    }
}

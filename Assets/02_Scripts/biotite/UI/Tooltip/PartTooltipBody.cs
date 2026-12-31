using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 두 기물 툴팁이 함께 쓰는 본문, 머리글(이름·종류·칸 모양) 아래에 구역 상자와 태그를 늘어놓고 Alt를 누르면 자세히 보인다
    public class PartTooltipBody : MonoBehaviour
    {
        private const float HEADER_PADDING = 32f;   // 칸 모양 위아래 여백의 합

        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text subText;   // 등급·종류
        [SerializeField] private Image corners;      // 등급 색 모서리 꺾쇠

        [SerializeField] private LayoutElement header;
        [SerializeField] private PieceShapeView shapeView;

        [SerializeField] private TooltipSection sectionTemplate;   // 꺼 둔 구역 원본
        private readonly List<TooltipSection> sections = new List<TooltipSection>();

        [SerializeField] private RectTransform tagRow;
        [SerializeField] private RectTransform tagTemplate;   // 꺼 둔 태그 원본 (자식에 글 하나)
        private readonly List<RectTransform> tags = new List<RectTransform>();

        [SerializeField] private TooltipSidePanel sidePanel;   // 본문 옆에 붙는 병사 상자

        [SerializeField] private GameObject detailHint;   // Alt로 자세히 볼 수 있다는 안내
        private IReadOnlyList<TooltipBlock> blocks = Array.Empty<TooltipBlock>();
        private bool isDetailed;   // 자세히 보는 중인지

        public event Action OnRedrawn;   // Alt를 누르거나 떼어 크기가 바뀜

        public Vector2 SideSize => sidePanel.Size;   // 옆 상자가 옆에 더 차지하는 크기, 꺼져 있으면 0

        /// <summary>기물의 머리글·구역·태그를 그린다.</summary>
        /// <param name="account">기물의 효과 통장, 아직 안 놓은 기물이면 빈 통장</param>
        /// <param name="sub">이름 아래 한 줄</param>
        /// <param name="blocks">구역 글, 아이콘 설명은 맨 뒤 (병사 능력치와 스킬은 옆 상자에 그린다)</param>
        public void Show(EffectAccount account, string sub, IReadOnlyList<TooltipBlock> blocks)
        {
            PieceData data = account.Part.Data;
            nameText.text = data.DisplayName;
            nameText.color = corners.color = data.IsTower ? FactionStyle.GetColor(data.Faction) : GradeStyle.GetColor(data.Grade);   // 타워는 등급이 없다
            subText.text = sub;
            shapeView.Show(account);
            header.minHeight = ((RectTransform)shapeView.transform).sizeDelta.y + HEADER_PADDING;
            ShowTags(data.Tags);
            this.blocks = blocks;
            isDetailed = WantsDetail();
            Draw();
        }

        /// <summary>Alt를 누르거나 떼면 구역을 다시 그린다.</summary>
        private void Update()
        {
            if (isDetailed == WantsDetail()) return;
            isDetailed = !isDetailed;
            Draw();
            OnRedrawn?.Invoke();
        }

        /// <summary>자세히 보여야 하는지 본다 (패드에는 Alt가 없어 늘 자세히 보인다).</summary>
        /// <returns>자세히 보일지</returns>
        private static bool WantsDetail()
        {
            return Managers.Input.IsPad || (Keyboard.current != null && Keyboard.current.altKey.isPressed);
        }

        /// <summary>지금 보일 구역을 본문과 옆 상자에 나눠 그리고, 숨긴 것이 있으면 안내를 띄운다.</summary>
        private void Draw()
        {
            List<TooltipBlock> shown = isDetailed ? blocks.ToList() : blocks.Where(block => block.IsShownBriefly).Select(block => block.Shorten()).ToList();
            ShowSections(shown.Where(block => block.Kind < ETooltipBlock.Unit).ToList());
            sidePanel.Show(shown.Where(block => block.Kind >= ETooltipBlock.Unit).ToList());
            detailHint.SetActive(!isDetailed && blocks.Any(block => block.HasDetail));
            detailHint.transform.SetAsLastSibling();
        }

        /// <summary>옆 상자를 정한 자리대로 본문 옆이나 건너편에 붙인다.</summary>
        /// <param name="spot">툴팁 자리</param>
        public void SetSide(TooltipSpot spot)
        {
            sidePanel.SetSide(spot.IsSideLeft, spot.SideShift);
        }

        /// <summary>구역 상자를 모자라면 더 만들어 채우고 남는 것은 끈다 (태그 줄은 아이콘 설명 앞에 둔다).</summary>
        /// <param name="blocks">구역 글</param>
        private void ShowSections(IReadOnlyList<TooltipBlock> blocks)
        {
            while (sections.Count < blocks.Count) sections.Add(Instantiate(sectionTemplate, sectionTemplate.transform.parent));
            for (int i = 0; i < sections.Count; i++)
            {
                sections[i].gameObject.SetActive(i < blocks.Count);
                if (i >= blocks.Count) continue;
                sections[i].Show(blocks[i]);
                sections[i].transform.SetAsLastSibling();
                if (blocks[i].Kind != ETooltipBlock.Keyword) tagRow.SetAsLastSibling();
            }
        }

        /// <summary>태그를 알약으로 늘어놓고 없으면 줄을 끈다.</summary>
        /// <param name="list">기물 태그</param>
        private void ShowTags(IReadOnlyList<EPieceTag> list)
        {
            tagRow.gameObject.SetActive(list.Count > 0);
            while (tags.Count < list.Count) tags.Add(Instantiate(tagTemplate, tagRow));
            for (int i = 0; i < tags.Count; i++)
            {
                tags[i].gameObject.SetActive(i < list.Count);
                if (i < list.Count) tags[i].GetComponentInChildren<TMP_Text>(true).text = EquipmentText.TagName(list[i]);
            }
        }
    }
}

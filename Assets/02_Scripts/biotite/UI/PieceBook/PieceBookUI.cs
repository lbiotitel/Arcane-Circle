using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 기물 도감 창, 모든 기물을 종류·등급으로 걸러 늘어놓고 마우스를 올리면 설명을 띄운다 (TitleController가 직접 부른다)
    public class PieceBookUI : MonoBehaviour
    {
        private const string ALL = "전체";

        private static readonly Color SelectedColor = new Color(0.95f, 0.72f, 0.29f);
        private static readonly Color NormalColor = new Color(0.66f, 0.68f, 0.77f);

        [SerializeField] private GameObject root;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text countText;

        [SerializeField] private RectTransform kindRow;
        [SerializeField] private RectTransform gradeRow;
        [SerializeField] private Button filterTemplate;   // 꺼 둔 거르기 버튼 원본 (자식에 글 하나)
        private readonly List<(TMP_Text label, EPieceKind? kind)> kindFilters = new List<(TMP_Text label, EPieceKind? kind)>();
        private readonly List<(TMP_Text label, EItemGrade? grade)> gradeFilters = new List<(TMP_Text label, EItemGrade? grade)>();
        private EPieceKind? kind;   // 고른 종류, null이면 전체
        private EItemGrade? grade;      // 고른 등급, null이면 전체

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private PieceBookCell cellTemplate;   // 꺼 둔 기물 칸 원본 (스크롤 내용의 자식)
        private readonly List<PieceBookCell> cells = new List<PieceBookCell>();
        [SerializeField] private PartInfoTooltip tooltip;

        public event Action OnClosed;

        #region 준비와 정리

        /// <summary>원본을 숨기고 닫기 버튼을 잇는다.</summary>
        private void Awake()
        {
            filterTemplate.gameObject.SetActive(false);
            cellTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(Close);
            root.SetActive(false);
        }

        /// <summary>닫기 버튼 구독을 푼다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(Close);
        }

        /// <summary>기물을 종류·등급·이름 순서로 늘어놓고 창을 연다.</summary>
        /// <param name="pieces">보일 기물 전부</param>
        public void Show(IEnumerable<PieceData> pieces)
        {
            root.SetActive(true);
            HideTooltip();
            List<PieceData> sorted = pieces.OrderBy(piece => piece.Kind).ThenBy(piece => piece.Grade).ThenBy(piece => piece.DisplayName, StringComparer.Ordinal).ToList();
            foreach (PieceData piece in sorted) cells.Add(CreateCell(piece));
            if (kindFilters.Count == 0) BuildFilters(sorted);
            kind = null;
            grade = null;
            Refresh();
        }

        /// <summary>클릭 소리를 내고 칸을 모두 지워 기물을 놓아준 뒤 창을 닫는다.</summary>
        private void Close()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            foreach (PieceBookCell cell in cells) Destroy(cell.gameObject);
            cells.Clear();
            HideTooltip();
            root.SetActive(false);
            OnClosed?.Invoke();
        }

        #endregion

        #region 기물 목록과 거르기

        /// <summary>기물 칸 하나를 만든다.</summary>
        /// <param name="piece">기물</param>
        /// <returns>만든 칸</returns>
        private PieceBookCell CreateCell(PieceData piece)
        {
            PieceBookCell cell = Instantiate(cellTemplate, cellTemplate.transform.parent);
            cell.gameObject.SetActive(true);
            cell.Show(piece);
            cell.OnHoverEntered += ShowTooltip;
            cell.OnHoverExited += HideTooltip;
            return cell;
        }

        /// <summary>실제로 있는 종류와 등급마다 거르기 버튼을 만든다.</summary>
        /// <param name="pieces">기물 전부</param>
        private void BuildFilters(List<PieceData> pieces)
        {
            kindFilters.Add((CreateFilter(kindRow, ALL, () => kind = null), null));
            foreach (EPieceKind value in pieces.Select(piece => piece.Kind).Distinct())
                kindFilters.Add((CreateFilter(kindRow, EquipmentText.KindName(value), () => kind = value), value));
            gradeFilters.Add((CreateFilter(gradeRow, ALL, () => grade = null), null));
            foreach (EItemGrade value in pieces.Select(piece => piece.Grade).Distinct().OrderBy(value => value))
                gradeFilters.Add((CreateFilter(gradeRow, GradeStyle.GetName(value), () => grade = value), value));
        }

        /// <summary>거르기 버튼 하나를 만든다.</summary>
        /// <param name="row">놓을 줄</param>
        /// <param name="text">버튼 글</param>
        /// <param name="select">눌렀을 때 고른 값을 바꿀 동작</param>
        /// <returns>버튼 글</returns>
        private TMP_Text CreateFilter(RectTransform row, string text, Action select)
        {
            Button button = Instantiate(filterTemplate, row);
            button.gameObject.SetActive(true);
            button.onClick.AddListener(() =>
            {
                Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
                select();
                Refresh();
            });
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            label.text = text;
            return label;
        }

        /// <summary>고른 종류·등급에 맞는 칸만 켜고 개수를 쓰고 맨 위로 올린다.</summary>
        private void Refresh()
        {
            int count = 0;
            foreach (PieceBookCell cell in cells)
            {
                bool on = (kind == null || cell.Data.Kind == kind) && (grade == null || cell.Data.Grade == grade);
                cell.gameObject.SetActive(on);
                if (on) count++;
            }
            foreach ((TMP_Text label, EPieceKind? value) in kindFilters) label.color = value == kind ? SelectedColor : NormalColor;
            foreach ((TMP_Text label, EItemGrade? value) in gradeFilters) label.color = value == grade ? SelectedColor : NormalColor;
            countText.text = $"{count}개";
            HideTooltip();
            scroll.verticalNormalizedPosition = 1f;
        }

        #endregion

        #region 툴팁

        /// <summary>마우스를 올린 기물의 설명을 칸 옆에 띄운다.</summary>
        /// <param name="cell">마우스를 올린 칸</param>
        private void ShowTooltip(PieceBookCell cell)
        {
            tooltip.Show((RectTransform)cell.transform, cell.Data);
        }

        /// <summary>긴 설명이 떠 있는 동안 휠은 설명만 움직이게 한다 (Alt로 길이가 바뀌어 매번 본다).</summary>
        private void LateUpdate()
        {
            if (tooltip.gameObject.activeSelf) scroll.enabled = !tooltip.CanScroll;
        }

        /// <summary>설명을 닫고 목록 스크롤을 다시 켠다.</summary>
        private void HideTooltip()
        {
            tooltip.Hide();
            scroll.enabled = true;
        }

        #endregion
    }
}

using System;
using System.Collections.Generic;
using DG.Tweening;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 한 판이 끝나면 탐험 시간, 얻은 정수, 전리품을 보여 주는 정산 팝업
    public class SettlementUI : UIBase
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform panel;
        [SerializeField] private float appearDuration = 0.3f;
        [SerializeField] private float appearScale = 0.92f;      // 나타나기 시작할 때 패널 크기 비율

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Color clearColor = new Color(0.45f, 0.85f, 1f);
        [SerializeField] private Color defeatColor = new Color(1f, 0.45f, 0.45f);

        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text essenceText;
        [SerializeField] private float countUpDuration = 0.8f;   // 정수가 0부터 굴러 올라가는 시간

        [SerializeField] private TMP_Text lootHeaderText;
        [SerializeField] private TMP_Text emptyText;             // 전리품이 없을 때 안내
        [SerializeField] private LootRowView cellTemplate;       // 꺼 둔 전리품 칸 템플릿
        private readonly List<LootRowView> cells = new List<LootRowView>();
        private readonly ItemTooltipOpener tooltip = new ItemTooltipOpener();

        [SerializeField] private Button returnButton;   // 돌아가기, 닫으면 onClosed를 부른다
        private Action onClosed;

        /// <summary>돌아가기 버튼을 연결한다.</summary>
        private void Awake()
        {
            returnButton.onClick.AddListener(CloseSelf);
        }

        /// <summary>정산 결과를 그리고 나타나는 연출을 시작한다.</summary>
        /// <param name="result">정산 결과</param>
        /// <param name="closed">닫힐 때 부를 동작 (오두막으로 돌아가기)</param>
        public void Show(SettlementResult result, Action closed)
        {
            onClosed = closed;
            titleText.text = result.Defeated ? "쓰러짐" : "탐험 완료";
            titleText.color = result.Defeated ? defeatColor : clearColor;
            timeText.text = FormatTime(result.Duration);
            DrawLoot(result.Loot);
            PlayAppear(result.Essence);
        }

        /// <summary>툴팁을 닫고 칸과 연출을 정리한 뒤 닫힘 동작을 한 번 부른다.</summary>
        protected override void OnClose()
        {
            tooltip.Hide();
            canvasGroup.DOKill();
            panel.DOKill();
            essenceText.DOKill();
            ClearCells();
            Action closed = onClosed;
            onClosed = null;
            closed?.Invoke();
        }

        /// <summary>전리품 칸을 얻은 순서대로 만들고 개수 제목과 빈 안내를 맞춘다.</summary>
        /// <param name="loot">얻은 전리품과 개수</param>
        private void DrawLoot(IReadOnlyList<(LootData loot, int count)> loot)
        {
            ClearCells();
            int total = 0;
            foreach ((LootData data, int count) in loot)
            {
                LootRowView cell = Instantiate(cellTemplate, cellTemplate.transform.parent);
                cell.Show(data, count);
                cell.OnHoverEntered += HandleHoverEntered;
                cell.OnHoverExited += HandleHoverExited;
                cell.gameObject.SetActive(true);
                cells.Add(cell);
                total += count;
            }
            lootHeaderText.text = $"전리품 {total}개";
            emptyText.gameObject.SetActive(loot.Count == 0);
        }

        /// <summary>패널을 페이드·확대하며 띄우고 정수를 0부터 굴려 올린다.</summary>
        /// <param name="essence">얻은 정수</param>
        private void PlayAppear(double essence)
        {
            canvasGroup.DOKill();
            panel.DOKill();
            essenceText.DOKill();
            canvasGroup.alpha = 0f;
            panel.localScale = Vector3.one * appearScale;
            DOTween.To(() => canvasGroup.alpha, value => canvasGroup.alpha = value, 1f, appearDuration).SetTarget(canvasGroup).SetUpdate(true).SetLink(gameObject);
            panel.DOScale(1f, appearDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            essenceText.text = "0";
            DOVirtual.Float(0f, 1f, countUpDuration, t => essenceText.text = NumberFormatter.ToKorean(essence * t))
                .SetDelay(appearDuration).SetEase(Ease.OutCubic).SetTarget(essenceText).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>만든 전리품 칸을 모두 지운다.</summary>
        private void ClearCells()
        {
            foreach (LootRowView cell in cells) Destroy(cell.gameObject);
            cells.Clear();
        }

        /// <summary>초를 "분:초"(1시간 넘으면 "시:분:초")로 바꾼다.</summary>
        /// <param name="seconds">시간 (초)</param>
        /// <returns>표시 문자열</returns>
        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int hours = total / 3600;
            int minutes = total / 60 % 60;
            int secs = total % 60;
            return hours > 0 ? $"{hours}:{minutes:00}:{secs:00}" : $"{minutes:00}:{secs:00}";
        }

        /// <summary>마우스를 올린 칸의 전리품 툴팁을 띄운다.</summary>
        /// <param name="cell">마우스를 올린 칸</param>
        private void HandleHoverEntered(LootRowView cell)
        {
            tooltip.Show(cell.Data);
        }

        /// <summary>칸에서 나가면 툴팁을 닫는다.</summary>
        /// <param name="cell">마우스가 나간 칸</param>
        private void HandleHoverExited(LootRowView cell)
        {
            tooltip.Hide();
        }
    }
}

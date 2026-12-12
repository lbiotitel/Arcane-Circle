using System.Collections.Generic;
using System.Text;
using GameEvents;
using Skills;
using Stats;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Enemies.UI
{
    // 몬스터 도감 시트, 왼쪽에 모든 몬스터 칸(못 본 몬스터는 실루엣)을, 오른쪽에 고른 몬스터의 체력·설명·평타·스킬·드롭을 그리며 닫기·탭 버튼을 가진다
    public class BestiaryUI : UIBase
    {
        private const string DAMAGE_COLOR = "#FF4D4D";   // 피해 배율 글자색
        private const string HEAD_COLOR = "#FFE9C2";     // 소제목 글자색

        [SerializeField] private Button closeButton;
        [SerializeField] private Button treeTabButton;    // 패시브 트리 탭으로 바꾸는 버튼
        [SerializeField] private Button skillTabButton;   // 스킬 등록 탭으로 바꾸는 버튼

        [SerializeField] private TMP_Text seenCountText;          // "발견 n / 전체"
        [SerializeField] private BestiaryCellView cellTemplate;   // 꺼 둔 목록 칸 템플릿, 몬스터마다 복제한다
        private readonly List<BestiaryCellView> cells = new List<BestiaryCellView>();

        [SerializeField] private GameObject detailRoot;    // 상세 묶음, 고른 몬스터가 없으면 숨긴다
        [SerializeField] private GameObject emptyLabel;    // 본 몬스터가 없을 때 안내
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text infoText;        // 체력·설명·평타·스킬
        [SerializeField] private BestiaryDropRowView dropTemplate;   // 꺼 둔 드롭 줄 템플릿
        private readonly List<BestiaryDropRowView> dropRows = new List<BestiaryDropRowView>();

        private readonly ItemTooltipOpener tooltip = new ItemTooltipOpener();
        private readonly StringBuilder builder = new StringBuilder();
        private BestiaryRecord record;
        private EnemyData selected;

        /// <summary>닫기·탭 버튼을 연결한다.</summary>
        private void Awake()
        {
            closeButton.onClick.AddListener(CloseSelf);
            treeTabButton.onClick.AddListener(HandleTreeTabClicked);
            skillTabButton.onClick.AddListener(HandleSkillTabClicked);
        }

        /// <summary>닫기·탭 버튼과 칸·줄 연결을 해제한다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(CloseSelf);
            treeTabButton.onClick.RemoveListener(HandleTreeTabClicked);
            skillTabButton.onClick.RemoveListener(HandleSkillTabClicked);
            foreach (BestiaryCellView cell in cells) cell.OnClicked -= HandleCellClicked;
            foreach (BestiaryDropRowView row in dropRows)
            {
                row.OnHoverEntered -= HandleDropHoverEntered;
                row.OnHoverExited -= HandleDropHoverExited;
            }
        }

        /// <summary>몬스터마다 칸을 만든다 (체력 낮은 순, 같으면 id 순).</summary>
        /// <param name="enemies">도감에 넣을 적 데이터</param>
        /// <param name="bestiary">본 몬스터 기록</param>
        public void Init(IReadOnlyList<EnemyData> enemies, BestiaryRecord bestiary)
        {
            record = bestiary;
            List<EnemyData> sorted = new List<EnemyData>(enemies);
            sorted.Sort((a, b) => a.BaseHp != b.BaseHp ? a.BaseHp.CompareTo(b.BaseHp) : string.CompareOrdinal(a.Id, b.Id));
            cellTemplate.gameObject.SetActive(false);
            dropTemplate.gameObject.SetActive(false);
            foreach (EnemyData data in sorted)
            {
                BestiaryCellView cell = Instantiate(cellTemplate, cellTemplate.transform.parent);
                cell.gameObject.SetActive(true);
                cell.OnClicked += HandleCellClicked;
                cell.Show(data, false);
                cells.Add(cell);
            }
        }

        /// <summary>열 때마다 발견 상태를 다시 그리고, 고른 몬스터가 없거나 못 본 몬스터면 처음 본 몬스터를 고른다.</summary>
        protected override void OnOpen()
        {
            int seenCount = 0;
            EnemyData firstSeen = null;
            foreach (BestiaryCellView cell in cells)
            {
                bool seen = record.IsSeen(cell.Data.Id);
                cell.Show(cell.Data, seen);
                if (!seen) continue;
                seenCount++;
                if (firstSeen == null) firstSeen = cell.Data;
            }
            seenCountText.text = $"발견 {seenCount} / {cells.Count}";
            Select(selected != null && record.IsSeen(selected.Id) ? selected : firstSeen);
        }

        /// <summary>닫힐 때 툴팁을 닫는다.</summary>
        protected override void OnClose()
        {
            tooltip.Hide();
        }

        /// <summary>몬스터를 고르고 상세를 그린다. null이면 상세를 숨기고 안내를 보인다.</summary>
        /// <param name="data">고를 몬스터</param>
        private void Select(EnemyData data)
        {
            selected = data;
            foreach (BestiaryCellView cell in cells) cell.SetSelected(cell.Data == data);
            detailRoot.SetActive(data != null);
            emptyLabel.SetActive(data == null);
            if (data == null) return;
            portrait.sprite = data.Portrait;
            portrait.enabled = data.Portrait != null;
            nameText.text = data.DisplayName;
            infoText.text = BuildInfo(data);
            ShowDrops(data);
        }

        /// <summary>체력·설명·평타·스킬 글을 만든다.</summary>
        /// <param name="data">몬스터</param>
        /// <returns>표시할 글</returns>
        private string BuildInfo(EnemyData data)
        {
            builder.Clear();
            builder.Append($"<color={HEAD_COLOR}>체력</color> {NumberFormatter.ToKorean(data.BaseHp)}  <size=80%>(1층 기준)</size>\n");
            if (!string.IsNullOrEmpty(data.Description)) builder.Append($"\n{data.Description}\n");
            builder.Append($"\n<color={HEAD_COLOR}>평타</color>\n");
            if (data.BasicAttack != null)
            {
                double speed = data.Stats.GetBaseValue(EStatType.AttackSpeed);
                float interval = data.BasicAttack.AttackInterval / (float)(speed > 0d ? speed : 1d);
                builder.Append($"{data.BasicAttack.DisplayName}  {interval:0.##}초마다  <color={DAMAGE_COLOR}>×{data.BasicAttack.SkillDamage:0.##}</color>\n");
            }
            else builder.Append("없음\n");
            builder.Append($"\n<color={HEAD_COLOR}>스킬</color>\n");
            if (data.Skills.Count == 0) builder.Append("없음\n");
            foreach (SkillData skill in data.Skills)
            {
                if (skill == null) continue;
                builder.Append($"{skill.DisplayName}  {ElementStyle.GetName(skill.Element)}");
                if (skill is CooldownSkillData cooldown) builder.Append($"  <color={DAMAGE_COLOR}>×{cooldown.SkillDamage:0.##}</color>  평타 {cooldown.HitsRequired}회마다");
                builder.Append('\n');
            }
            builder.Append($"\n<color={HEAD_COLOR}>드롭</color>");
            if (data.LootTable.Drops.Count == 0) builder.Append("\n없음");
            return builder.ToString();
        }

        /// <summary>드롭 줄을 그린다. 모자란 줄은 만들고 남는 줄은 끈다.</summary>
        /// <param name="data">몬스터</param>
        private void ShowDrops(EnemyData data)
        {
            tooltip.Hide();
            IReadOnlyList<LootDrop> drops = data.LootTable.Drops;
            int shown = 0;
            foreach (LootDrop drop in drops)
            {
                if (drop.Loot == null) continue;
                if (shown == dropRows.Count)
                {
                    BestiaryDropRowView row = Instantiate(dropTemplate, dropTemplate.transform.parent);
                    row.OnHoverEntered += HandleDropHoverEntered;
                    row.OnHoverExited += HandleDropHoverExited;
                    dropRows.Add(row);
                }
                dropRows[shown].gameObject.SetActive(true);
                dropRows[shown].Show(drop);
                shown++;
            }
            for (int i = shown; i < dropRows.Count; i++) dropRows[i].gameObject.SetActive(false);
        }

        /// <summary>누른 칸의 몬스터를 고른다.</summary>
        /// <param name="cell">누른 칸</param>
        private void HandleCellClicked(BestiaryCellView cell)
        {
            Select(cell.Data);
        }

        /// <summary>마우스를 올린 드롭의 전리품 툴팁을 띄운다.</summary>
        /// <param name="row">마우스를 올린 줄</param>
        private void HandleDropHoverEntered(BestiaryDropRowView row)
        {
            tooltip.Show(row.Data);
        }

        /// <summary>줄에서 나가면 툴팁을 닫는다.</summary>
        /// <param name="row">마우스가 나간 줄</param>
        private void HandleDropHoverExited(BestiaryDropRowView row)
        {
            tooltip.Hide();
        }

        /// <summary>패시브 트리 탭으로 바꿔 달라고 요청한다.</summary>
        private void HandleTreeTabClicked()
        {
            Managers.Event.Publish(new SkillTreeOpenRequestedEvent());
        }

        /// <summary>스킬 등록 탭으로 바꿔 달라고 요청한다.</summary>
        private void HandleSkillTabClicked()
        {
            Managers.Event.Publish(new SkillUIOpenRequestedEvent());
        }
    }
}

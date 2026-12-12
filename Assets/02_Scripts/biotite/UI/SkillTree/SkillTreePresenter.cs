using System;
using System.Collections.Generic;
using System.Text;
using Currencies;
using UISystem;

namespace SkillTree.UI
{
    // 스킬 트리 런타임과 뷰를 잇는다: 노드 클릭 → 랭크 상승, 환불 버튼 → 전체 환불, 활성화·환불·정수 변경 → 화면 갱신, 노드 마우스 올림 → 툴팁
    public class SkillTreePresenter : IDisposable
    {
        private const int NO_NODE = -1;

        private static readonly Dictionary<string, string> statNames = new Dictionary<string, string>
        {
            { "MaxHp", "최대 체력" }, { "HpRegen", "체력 재생" },
            { "Attack", "공격력" }, { "AttackSpeed", "공격 속도" }, { "BackpackSlots", "가방 칸" }, { "Damage", "피해" }, { "CritChance", "크리티컬 확률" }, { "CritDamage", "크리티컬 데미지" },
            { "CooldownAcceleration", "쿨타임 가속" }, { "WaterDamage", "물 데미지" }, { "FireDamage", "불 데미지" },
            { "EarthDamage", "땅 데미지" }, { "LightDamage", "빛 데미지" }, { "DarkDamage", "어둠 데미지" },
            { "AllElementDamage", "전 속성 데미지" }, { "GoldGain", "골드 획득" }, { "EssenceGain", "정수 획득" },
            { "MoveSpeed", "이동 속도" }, { "SkillSlotCount", "스킬 슬롯" }, { "PrismChance", "프리즘 대상 확률" },
        };   // 노드 툴팁에 쓰는 스탯 한글 이름
        private static readonly HashSet<string> chanceStats = new HashSet<string> { "CritChance", "PrismChance" };   // 0~1 값이라 %로 보여 줄 스탯

        private readonly SkillTreeRuntime runtime;
        private readonly CurrencyContainer currency;
        private readonly SkillTreeView view;

        private readonly IUIContainer popup;
        private SkillNodeTooltipUI tooltip;   // 열려 있는 툴팁, 없으면 null
        private int hoveredId = NO_NODE;

        private bool dirty;   // 닫혀 있는 동안 정수가 바뀌어 다시 그려야 함

        /// <summary>런타임·재화·뷰 이벤트를 구독하고 화면을 한 번 갱신한다.</summary>
        /// <param name="runtime">스킬 트리 런타임</param>
        /// <param name="currency">정수 변경을 받을 재화 컨테이너</param>
        /// <param name="view">트리를 그리는 뷰 (레이아웃은 이미 생성돼 있어야 함)</param>
        /// <param name="popup">툴팁을 열 팝업 컨테이너</param>
        public SkillTreePresenter(SkillTreeRuntime runtime, CurrencyContainer currency, SkillTreeView view, IUIContainer popup)
        {
            this.runtime = runtime;
            this.currency = currency;
            this.view = view;
            this.popup = popup;
            view.OnNodeClicked += HandleNodeClicked;
            view.OnNodeHovered += HandleNodeHovered;
            view.OnNodeHoverEnded += HideTooltip;
            view.OnRefundClicked += HandleRefundClicked;
            view.OnShown += HandleShown;
            runtime.OnNodeChanged += HandleNodeChanged;
            runtime.OnRefunded += HandleRefunded;
            currency.OnCurrencyChanged += HandleCurrencyChanged;
            Refresh();
        }

        /// <summary>런타임·재화·뷰 구독을 해제하고 툴팁을 닫는다.</summary>
        public void Dispose()
        {
            view.OnNodeClicked -= HandleNodeClicked;
            view.OnNodeHovered -= HandleNodeHovered;
            view.OnNodeHoverEnded -= HideTooltip;
            view.OnRefundClicked -= HandleRefundClicked;
            view.OnShown -= HandleShown;
            runtime.OnNodeChanged -= HandleNodeChanged;
            runtime.OnRefunded -= HandleRefunded;
            currency.OnCurrencyChanged -= HandleCurrencyChanged;
            HideTooltip();
        }

        /// <summary>모든 노드의 활성·활성 가능 상태를 뷰에 넣고, 툴팁이 열려 있으면 다시 그린다.</summary>
        private void Refresh()
        {
            foreach (SkillTreeNode node in runtime.Asset.nodes)
            {
                view.SetNodeState(node.id, runtime.IsAllocated(node.id), runtime.CanAllocate(node.id), runtime.GetRank(node.id), runtime.GetMaxRank(node.id));
            }
            if (hoveredId != NO_NODE) ShowTooltip(hoveredId);
        }

        /// <summary>클릭된 노드의 랭크 상승을 런타임에 요청한다.</summary>
        /// <param name="nodeId">클릭된 노드 id</param>
        private void HandleNodeClicked(int nodeId)
        {
            runtime.TryAllocate(nodeId);
        }

        /// <summary>마우스를 올린 노드의 툴팁을 연다.</summary>
        /// <param name="nodeId">마우스를 올린 노드 id</param>
        private void HandleNodeHovered(int nodeId)
        {
            hoveredId = nodeId;
            ShowTooltip(nodeId);
        }

        /// <summary>노드의 이름·종류·랭크·효과·비용·상태를 툴팁에 그린다.</summary>
        /// <param name="nodeId">보여 줄 노드 id</param>
        private void ShowTooltip(int nodeId)
        {
            SkillTreeNode node = runtime.GetNode(nodeId);
            if (node == null) return;
            if (tooltip == null || !tooltip.IsOpen) tooltip = popup.Open<SkillNodeTooltipUI>();
            int maxRank = runtime.GetMaxRank(nodeId);
            string type = maxRank > 1 ? $"{GetTypeName(node.type)} · 랭크 {runtime.GetRank(nodeId)}/{maxRank}" : GetTypeName(node.type);
            string stats = maxRank > 1 ? $"랭크당\n{BuildStats(node.data)}" : BuildStats(node.data);
            double cost = runtime.GetCost(nodeId);
            string costText = runtime.IsMaxed(nodeId) ? string.Empty : $"{(runtime.IsAllocated(nodeId) ? "다음 랭크 " : "비용 ")}{NumberFormatter.ToKorean(cost)} 정수";
            tooltip.SetContent(node.name, type, stats, costText, GetState(nodeId, cost));
        }

        /// <summary>열린 툴팁이 있으면 닫는다.</summary>
        private void HideTooltip()
        {
            hoveredId = NO_NODE;
            if (tooltip != null && tooltip.IsOpen) popup.Close(tooltip);
            tooltip = null;
        }

        /// <summary>노드 데이터의 수정치를 한 줄씩 한글 문구로 만든다.</summary>
        /// <param name="data">노드 데이터 (없으면 빈 문자열)</param>
        /// <returns>효과 문구</returns>
        private static string BuildStats(NodeData data)
        {
            if (data == null) return string.Empty;
            StringBuilder sb = new StringBuilder();
            foreach (StatModifier modifier in data.stats)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(FormatModifier(modifier));
            }
            return sb.ToString();
        }

        /// <summary>수정치 하나를 "공격력 ×1.2", "자동 마나 +15%", "공격력 +3" 형식으로 만든다.</summary>
        /// <param name="modifier">노드 수정치</param>
        /// <returns>한글 문구</returns>
        private static string FormatModifier(StatModifier modifier)
        {
            string name = statNames.TryGetValue(modifier.stat, out string koreanName) ? koreanName : modifier.stat;
            double value = modifier.value;
            string sign = value >= 0d ? "+" : "";
            return modifier.modType switch
            {
                StatModType.More => $"{name} ×{1d + value / 100d:0.##}",
                StatModType.Increased => $"{name} {sign}{value:0.##}%",
                _ => chanceStats.Contains(modifier.stat) ? $"{name} {sign}{value * 100d:0.##}%" : $"{name} {sign}{value:0.##}",
            };
        }

        /// <summary>노드 종류의 한글 이름을 반환한다.</summary>
        /// <param name="type">노드 종류</param>
        /// <returns>표시 이름</returns>
        private static string GetTypeName(SkillNodeType type)
        {
            return type switch
            {
                SkillNodeType.Start => "시작 노드",
                SkillNodeType.Notable => "특화 노드",
                SkillNodeType.Keystone => "키스톤",
                _ => "작은 노드",
            };
        }

        /// <summary>할당 상태 문구를 고른다.</summary>
        /// <param name="nodeId">노드 id</param>
        /// <param name="cost">다음 랭크 비용</param>
        /// <returns>상태 문구</returns>
        private string GetState(int nodeId, double cost)
        {
            if (runtime.IsMaxed(nodeId)) return runtime.GetMaxRank(nodeId) > 1 ? "최대 랭크" : "할당됨";
            if (!runtime.IsReachable(nodeId)) return "연결된 노드를 먼저 할당";
            double essence = currency.Get(ECurrencyType.Essence);
            if (essence < cost) return $"정수 부족 (보유 {NumberFormatter.ToKorean(essence)})";
            return runtime.IsAllocated(nodeId) ? "클릭해서 랭크 올리기" : "클릭해서 할당";
        }

        /// <summary>전체 환불을 런타임에 요청한다.</summary>
        private void HandleRefundClicked()
        {
            runtime.RefundAll();
        }

        /// <summary>노드 랭크가 오르면 이웃 상태도 바뀌므로 전체를 다시 넣는다.</summary>
        /// <param name="nodeId">랭크가 오른 노드 id</param>
        private void HandleNodeChanged(int nodeId)
        {
            Refresh();
        }

        /// <summary>전체 환불되면 모든 노드 상태를 다시 넣는다.</summary>
        /// <param name="nodeIds">환불된 노드 id 목록</param>
        private void HandleRefunded(IReadOnlyList<int> nodeIds)
        {
            Refresh();
        }

        /// <summary>정수가 바뀌면 보일 때는 바로, 닫혀 있으면 다음에 열 때 다시 그린다.</summary>
        /// <param name="type">바뀐 재화 종류</param>
        /// <param name="oldValue">이전 보유량</param>
        /// <param name="newValue">새 보유량</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type != ECurrencyType.Essence) return;
            if (view.IsShown) Refresh();
            else dirty = true;
        }

        /// <summary>시트가 열릴 때 밀린 갱신이 있으면 한 번 그린다.</summary>
        private void HandleShown()
        {
            if (!dirty) return;
            dirty = false;
            Refresh();
        }
    }
}

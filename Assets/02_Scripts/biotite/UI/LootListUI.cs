using System.Collections.Generic;
using Items;
using UISystem;
using UnityEngine;

// 이번 판에서 모은 전리품을 얻은 순서대로 아이콘과 개수 줄로 보여 주고, 마우스를 올리면 툴팁을 띄운다
public class LootListUI : MonoBehaviour
{
    [SerializeField] private LootRowView rowTemplate;   // 꺼 둔 줄 템플릿, 전리품마다 복제한다
    private readonly Dictionary<LootData, LootRowView> rows = new Dictionary<LootData, LootRowView>();
    private LootContainer loot;

    private readonly ItemTooltipOpener tooltip = new ItemTooltipOpener();

    /// <summary>모은 전리품을 모두 그리고 변경을 구독한다.</summary>
    private void OnEnable()
    {
        loot = Managers.Player.Run.Loot;
        foreach (KeyValuePair<LootData, int> pair in loot.Counts) GetRow(pair.Key).Show(pair.Key, pair.Value);
        loot.OnLootChanged += HandleLootChanged;
    }

    /// <summary>변경 구독을 풀고 툴팁을 닫는다.</summary>
    private void OnDisable()
    {
        if (loot != null) loot.OnLootChanged -= HandleLootChanged;
        tooltip.Hide();
    }

    /// <summary>바뀐 전리품 줄의 개수를 고치고 톡 튀게 하며, 0이 되면(정산) 줄을 지운다.</summary>
    /// <param name="data">바뀐 전리품</param>
    /// <param name="oldCount">이전 개수</param>
    /// <param name="newCount">새 개수</param>
    private void HandleLootChanged(LootData data, int oldCount, int newCount)
    {
        if (newCount <= 0)
        {
            RemoveRow(data);
            return;
        }
        LootRowView row = GetRow(data);
        row.Show(data, newCount);
        row.Pop();
    }

    /// <summary>전리품의 줄을 돌려주고, 없으면 템플릿을 복제해 목록 끝에 만든다.</summary>
    /// <param name="data">전리품</param>
    /// <returns>그 전리품의 줄</returns>
    private LootRowView GetRow(LootData data)
    {
        if (rows.TryGetValue(data, out LootRowView row)) return row;
        row = Instantiate(rowTemplate, rowTemplate.transform.parent);
        row.OnHoverEntered += HandleHoverEntered;
        row.OnHoverExited += HandleHoverExited;
        row.gameObject.SetActive(true);
        rows.Add(data, row);
        return row;
    }

    /// <summary>전리품의 줄을 지운다.</summary>
    /// <param name="data">전리품</param>
    private void RemoveRow(LootData data)
    {
        if (!rows.Remove(data, out LootRowView row)) return;
        Destroy(row.gameObject);
    }

    /// <summary>마우스를 올린 줄의 전리품 툴팁을 띄운다.</summary>
    /// <param name="row">마우스를 올린 줄</param>
    private void HandleHoverEntered(LootRowView row)
    {
        tooltip.Show(row.Data);
    }

    /// <summary>줄에서 나가면 툴팁을 닫는다.</summary>
    /// <param name="row">마우스가 나간 줄</param>
    private void HandleHoverExited(LootRowView row)
    {
        tooltip.Hide();
    }
}

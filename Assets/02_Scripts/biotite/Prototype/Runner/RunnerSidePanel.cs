using System.Collections.Generic;
using Items;
using TMPro;
using UnityEngine;

namespace Prototype.Runner
{
    // 러너 오른쪽 패널의 재화·짐 더미 부분을 그린다 (RunnerController가 직접 부른다)
    public class RunnerSidePanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text essenceText;
        [SerializeField] private TMP_Text goldText;

        [SerializeField] private TMP_Text lootHeader;   // "짐 더미 7개"
        [SerializeField] private RectTransform lootGrid;
        [SerializeField] private LootRowView lootCellPrefab;   // 정산 창의 전리품 칸을 복사해 씀
        private readonly Dictionary<LootData, LootRowView> lootCells = new Dictionary<LootData, LootRowView>();

        /// <summary>정수·골드를 쓴다.</summary>
        /// <param name="essence">이번 판에 얻은 정수</param>
        /// <param name="gold">보유 골드</param>
        public void SetCurrency(double essence, double gold)
        {
            essenceText.text = NumberFormatter.ToKorean(essence);
            goldText.text = NumberFormatter.ToKorean(gold);
        }

        /// <summary>낮에 쌓인 짐 더미 개수를 쓴다 (밤 야영에 가방으로 정리한다).</summary>
        /// <param name="count">짐 더미 개수</param>
        public void SetPile(int count)
        {
            lootHeader.text = $"짐 더미 {count}개 <size=70%>(밤에 정리)</size>";
        }

        /// <summary>전리품 칸을 만들거나 개수를 바꾸고 톡 튀게 한다. 0이면 칸을 없앤다.</summary>
        /// <param name="loot">바뀐 전리품</param>
        /// <param name="count">지금 개수</param>
        public void SetLoot(LootData loot, int count)
        {
            lootCells.TryGetValue(loot, out LootRowView cell);
            if (count <= 0)
            {
                if (cell != null) Destroy(cell.gameObject);
                lootCells.Remove(loot);
                return;
            }
            if (cell == null)
            {
                cell = Instantiate(lootCellPrefab, lootGrid);
                cell.gameObject.SetActive(true);
                lootCells.Add(loot, cell);
            }
            cell.Show(loot, count);
            cell.Pop();
        }
    }
}

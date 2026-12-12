using System.Collections.Generic;
using Items;
using TMPro;
using UnityEngine;

namespace LootStorage.UI
{
    // 오두막에서 보관 전리품을 아이콘·개수 줄로 보여 주는 HUD 목록 (전투 중엔 숨김)
    public class StoredLootView : MonoBehaviour
    {
        [SerializeField] private LootRowView rowTemplate;   // 꺼 둔 줄 템플릿, 전리품마다 복제한다
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text emptyLabel;       // 보관 전리품이 없을 때 안내

        private readonly Dictionary<LootData, LootRowView> rows = new Dictionary<LootData, LootRowView>();
        private StoredLootPresenter presenter;

        /// <summary>보관 전리품과 전투 모드를 구독하는 프리젠터를 만든다.</summary>
        private void OnEnable()
        {
            presenter = new StoredLootPresenter(this, Managers.Player.Loot, Managers.Event);
        }

        /// <summary>프리젠터 구독을 해제한다.</summary>
        private void OnDisable()
        {
            presenter?.Dispose();
            presenter = null;
        }

        /// <summary>목록을 보이거나 숨긴다.</summary>
        /// <param name="visible">보일지</param>
        public void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
        }

        /// <summary>전리품 줄을 그리고, 없으면 만들어 목록 끝에 붙인다.</summary>
        /// <param name="data">전리품</param>
        /// <param name="count">개수</param>
        /// <param name="pop">톡 튀게 할지</param>
        public void ShowRow(LootData data, int count, bool pop)
        {
            if (!rows.TryGetValue(data, out LootRowView row))
            {
                row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.gameObject.SetActive(true);
                rows.Add(data, row);
            }
            row.Show(data, count);
            if (pop)
            {
                row.Pop();
            }
        }

        /// <summary>전리품 줄을 지운다.</summary>
        /// <param name="data">전리품</param>
        public void RemoveRow(LootData data)
        {
            if (rows.Remove(data, out LootRowView row))
            {
                Destroy(row.gameObject);
            }
        }

        /// <summary>비었을 때 안내를 켜거나 끈다.</summary>
        /// <param name="empty">보관 전리품이 없는지</param>
        public void SetEmpty(bool empty)
        {
            emptyLabel.gameObject.SetActive(empty);
        }
    }
}

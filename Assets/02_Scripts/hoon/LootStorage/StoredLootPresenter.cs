using System;
using System.Collections.Generic;
using GameEvents;
using Items;

namespace LootStorage.UI
{
    // 보관 전리품(Player.Loot) 변경을 목록에 그리고, 전투 중엔 목록을 숨긴다
    public class StoredLootPresenter : IDisposable
    {
        private readonly StoredLootView view;
        private readonly LootContainer storage;
        private readonly EventManager events;

        /// <summary>지금 보관 전리품을 모두 그리고 변경·전투 모드를 구독한다.</summary>
        /// <param name="view">목록 뷰</param>
        /// <param name="storage">보관 전리품</param>
        /// <param name="events">이벤트 매니저</param>
        public StoredLootPresenter(StoredLootView view, LootContainer storage, EventManager events)
        {
            this.view = view;
            this.storage = storage;
            this.events = events;
            foreach (KeyValuePair<LootData, int> pair in storage.Counts)
            {
                if (pair.Value > 0)
                {
                    view.ShowRow(pair.Key, pair.Value, false);
                }
            }
            RefreshEmpty();
            view.SetVisible(true);
            storage.OnLootChanged += HandleLootChanged;
            events.Subscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
        }

        /// <summary>구독을 해제한다.</summary>
        public void Dispose()
        {
            storage.OnLootChanged -= HandleLootChanged;
            events.Unsubscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
        }

        /// <summary>바뀐 줄을 톡 튀게 고치고, 0개가 되면 지운다.</summary>
        /// <param name="data">바뀐 전리품</param>
        /// <param name="oldCount">이전 개수</param>
        /// <param name="newCount">새 개수</param>
        private void HandleLootChanged(LootData data, int oldCount, int newCount)
        {
            if (newCount <= 0)
            {
                view.RemoveRow(data);
            }
            else
            {
                view.ShowRow(data, newCount, true);
            }
            RefreshEmpty();
        }

        /// <summary>전투 중이면 숨기고 안전 구역이면 보인다.</summary>
        /// <param name="e">전투 모드 변경</param>
        private void HandleBattleModeChanged(BattleModeChangedEvent e)
        {
            view.SetVisible(!e.IsBattle);
        }

        /// <summary>보관 전리품이 하나도 없으면 안내를 켠다.</summary>
        private void RefreshEmpty()
        {
            bool empty = true;
            foreach (KeyValuePair<LootData, int> pair in storage.Counts)
            {
                if (pair.Value > 0)
                {
                    empty = false;
                    break;
                }
            }
            view.SetEmpty(empty);
        }
    }
}

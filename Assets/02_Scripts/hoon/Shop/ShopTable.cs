using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GameEvents;
using Items;
using UnityEngine;

namespace Shop
{
    // 등급 확률로 마법서를 진열하는 상점 테이블, 칸·새로고침 버튼의 요청을 받아 ShopStock으로 구매·새로고침한다
    public class ShopTable : MonoBehaviour
    {
        [SerializeField] private float[] gradeWeights = { 70f, 22f, 6.5f, 1.5f };   // 칸마다 등급 확률 (노말·레어·유니크·레전드)
        [SerializeField] private ShopSlot[] slots;
        [SerializeField] private ShopRefreshButton refreshButton;
        [SerializeField, Min(0)] private double refreshPrice = 10d;   // 배율 적용 전 새로고침 가격 (고정, 나중에 교체 예정)
        [SerializeField, Min(0)] private double priceScale = 1d;     // 기획서 economyScale, 단계 해금 전까지 1

        private ShopStock stock;

        /// <summary>비동기 준비를 시작한다.</summary>
        private void Start()
        {
            SetupAsync().Forget();
        }

        /// <summary>데이터 라벨 로드를 기다려 스킬이 있는 마법서 전체로 진열 목록을 만들고, 칸·버튼 요청을 구독한 뒤 전부 진열한다.</summary>
        /// <returns>진열이 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            if (this == null)
            {
                return;
            }
            List<ItemData> pool = Managers.Resource.GetAll<SpellBookData>().FindAll(book => book.Skill != null).ConvertAll<ItemData>(book => book);
            stock = new ShopStock(pool, gradeWeights, slots.Length, refreshPrice, priceScale, new System.Random());
            foreach (ShopSlot slot in slots)
            {
                slot.OnInteracted += HandleSlotInteracted;
            }
            refreshButton.OnInteracted += HandleRefreshInteracted;
            refreshButton.SetPrice(stock.RefreshPrice);
            ShowStock();
        }

        /// <summary>칸·버튼 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            foreach (ShopSlot slot in slots)
            {
                if (slot != null)
                {
                    slot.OnInteracted -= HandleSlotInteracted;
                }
            }
            if (refreshButton != null)
            {
                refreshButton.OnInteracted -= HandleRefreshInteracted;
            }
        }

        /// <summary>골드가 충분하면 칸을 품절로 바꾸고 산 물건을 그 자리에 만든다.</summary>
        /// <param name="slot">구매를 요청한 칸</param>
        private void HandleSlotInteracted(ShopSlot slot)
        {
            int index = Array.IndexOf(slots, slot);
            if (index >= stock.Count || !stock.TryBuy(index, Managers.Player.Currency))
            {
                return;
            }
            slot.ShowSold();
            Deliver(stock.GetItem(index), slot.ItemPoint);
        }

        /// <summary>골드가 충분하면 모든 칸을 다시 뽑는다.</summary>
        private void HandleRefreshInteracted()
        {
            if (stock.TryRefresh(Managers.Player.Currency))
            {
                ShowStock();
            }
        }

        /// <summary>칸마다 팔렸거나 비었으면 품절, 아니면 아이템과 가격을 보여 준다.</summary>
        private void ShowStock()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (i >= stock.Count || stock.IsSold(i))
                {
                    slots[i].ShowSold();
                }
                else
                {
                    slots[i].Show(stock.GetItem(i), stock.GetPrice(i));
                }
            }
        }

        /// <summary>산 물건을 놓을 위치에 만들고 플레이어 손에 들려 달라고 요청한다.</summary>
        /// <param name="item">산 아이템</param>
        /// <param name="point">놓을 위치</param>
        private void Deliver(ItemData item, Transform point)
        {
            GameObject bought = Instantiate(item.Prefab, point.position, point.rotation);
            if (bought.TryGetComponent(out PickableItem pickable))
            {
                pickable.Init(item);
                Managers.Event.Publish(new HoldItemRequestedEvent { Item = pickable });
            }
        }
    }
}

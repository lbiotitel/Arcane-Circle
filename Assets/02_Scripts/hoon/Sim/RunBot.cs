using System.Collections.Generic;
using RunSystem;
using UnityEngine;
using WagonSystem;
using Random = System.Random;

namespace Sim
{
    // 시뮬레이션 봇: 준비 화면에서 성향대로 기물을 사서 놓을 자리를 찾아 놓고, 살 게 없으면 몇 번 다시 뽑는다
    public class RunBot : IRunBot
    {
        private const int MAX_REROLLS = 3;       // 준비 한 번에 다시 뽑는 최대 횟수
        private const int ROTATIONS = 4;         // 회전 단계 수 (시계 방향 90°)
        private const int MAX_BUYS = 20;         // 준비 한 번에 사는 최대 수 (끝없이 돌지 않게)
        private static readonly Vector2Int[] NEIGHBORS = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private readonly EBotStyle style;
        private readonly Random random;
        private IReadOnlyList<FusionRecipe> recipes;   // 이번 런 합체 목록, 등급 우선 봇이 짝 옆에 놓을 때 쓴다
        private PrepLog log;   // 지금 준비 기록

        /// <summary>성향과 난수 씨앗을 받는다.</summary>
        /// <param name="style">봇 성향</param>
        /// <param name="seed">난수 씨앗</param>
        public RunBot(EBotStyle style, int seed)
        {
            this.style = style;
            random = new Random(seed);
        }

        /// <summary>창고 기물을 놓고, 골드가 되는 만큼 사서 놓고, 살 게 없으면 다시 뽑는다 (못 놓는 창고 기물은 판다).</summary>
        /// <param name="context">판 데이터</param>
        /// <param name="log">이번 준비 기록</param>
        public void PlayPrep(RunContext context, PrepLog log)
        {
            this.log = log;
            RunShop shop = context.Shop;
            WagonLayout layout = context.Layout;
            recipes = context.Map.Fusions;
            PlaceAll(shop, layout);
            int buys = 0;
            for (int rerolls = 0; rerolls <= MAX_REROLLS; rerolls++)
            {
                while (buys < MAX_BUYS && BuyBest(shop, layout))
                {
                    buys++;
                    PlaceAll(shop, layout);
                }
                if (!ShouldReroll(shop, layout) || !shop.TryReroll())
                {
                    break;
                }
                log.Reroll();
            }
        }

        /// <summary>살 수 있고 놓을 자리가 있는 진열 기물 중 성향대로 하나를 산다.</summary>
        /// <param name="shop">상점</param>
        /// <param name="layout">조립</param>
        /// <returns>샀는지</returns>
        private bool BuyBest(RunShop shop, WagonLayout layout)
        {
            List<int> candidates = Affordable(shop, layout);
            if (candidates.Count == 0)
            {
                return false;
            }
            int index = candidates[random.Next(candidates.Count)];
            if (style == EBotStyle.Grade)
            {
                foreach (int candidate in candidates)
                {
                    WagonPartData best = shop.Offers[index];
                    WagonPartData offer = shop.Offers[candidate];
                    if (offer.Grade > best.Grade || (offer.Grade == best.Grade && offer.Price > best.Price))
                    {
                        index = candidate;
                    }
                }
            }
            WagonPartData piece = shop.Offers[index];
            if (!shop.TryBuy(index))
            {
                return false;
            }
            log.Buy(piece);
            return true;
        }

        /// <summary>지금 골드로 살 수 있고 놓을 자리가 있는 진열 칸을 모은다.</summary>
        /// <param name="shop">상점</param>
        /// <param name="layout">조립</param>
        /// <returns>진열 칸 번호</returns>
        private static List<int> Affordable(RunShop shop, WagonLayout layout)
        {
            List<int> result = new List<int>();
            for (int i = 0; i < shop.Offers.Count; i++)
            {
                WagonPartData offer = shop.Offers[i];
                if (offer != null && offer.Price <= shop.Gold && HasSpot(layout, offer))
                {
                    result.Add(i);
                }
            }
            return result;
        }

        /// <summary>살 게 없는데 다시 뽑고도 살 골드가 남으면 다시 뽑는다.</summary>
        /// <param name="shop">상점</param>
        /// <param name="layout">조립</param>
        /// <returns>다시 뽑을지</returns>
        private static bool ShouldReroll(RunShop shop, WagonLayout layout)
        {
            int cheapest = int.MaxValue;
            foreach (WagonPartData offer in shop.Offers)
            {
                if (offer != null)
                {
                    cheapest = Mathf.Min(cheapest, offer.Price);
                }
            }
            return Affordable(shop, layout).Count == 0 && shop.Gold >= RunShop.REROLL_COST + Mathf.Min(cheapest, 2);
        }

        /// <summary>창고 기물을 모두 놓아 보고, 놓을 자리가 없는 것은 판다.</summary>
        /// <param name="shop">상점</param>
        /// <param name="layout">조립</param>
        private void PlaceAll(RunShop shop, WagonLayout layout)
        {
            for (int i = layout.Storage.Count - 1; i >= 0; i--)
            {
                if (TryPlace(layout, i))
                {
                    continue;
                }
                StoredPart stored = layout.Storage[i];
                double gold = RunShop.GetSellPrice(stored.Data, stored.Growth);
                if (shop.TrySellStored(i))
                {
                    log.Sell(stored.Data, gold);
                }
            }
        }

        /// <summary>창고 기물 하나를 성향대로 고른 자리에 놓는다.</summary>
        /// <param name="layout">조립</param>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <returns>놓았는지</returns>
        private bool TryPlace(WagonLayout layout, int storageIndex)
        {
            WagonPartData data = layout.Storage[storageIndex].Data;
            List<(Vector2Int position, int rotation)> spots = Spots(layout, data);
            if (spots.Count == 0)
            {
                return false;
            }
            (Vector2Int position, int rotation) spot = spots[random.Next(spots.Count)];
            if (style == EBotStyle.Grade)
            {
                spot = BestSpot(layout, data, spots);
            }
            return layout.TryInstall(storageIndex, spot.position, spot.rotation);
        }

        /// <summary>합체 짝과 가장 많이 맞닿고, 같으면 가운데에 가까운 자리를 고른다.</summary>
        /// <param name="layout">조립</param>
        /// <param name="data">놓을 기물</param>
        /// <param name="spots">놓을 수 있는 자리</param>
        /// <returns>고른 자리</returns>
        private (Vector2Int position, int rotation) BestSpot(WagonLayout layout, WagonPartData data, List<(Vector2Int position, int rotation)> spots)
        {
            List<PlacedPart> partners = layout.Fusion.GetFusable(data, recipes);
            (Vector2Int position, int rotation) best = spots[0];
            int bestTouch = -1;
            float bestDistance = float.MaxValue;
            foreach ((Vector2Int position, int rotation) spot in spots)
            {
                int touch = 0;
                foreach (PlacedPart partner in partners)
                {
                    if (Touches(data, spot.position, spot.rotation, partner))
                    {
                        touch++;
                    }
                }
                float distance = (spot.position - layout.DriverCell).sqrMagnitude;
                if (touch > bestTouch || (touch == bestTouch && distance < bestDistance))
                {
                    best = spot;
                    bestTouch = touch;
                    bestDistance = distance;
                }
            }
            return best;
        }

        /// <summary>그 자리에 놓으면 놓인 기물과 변으로 맞닿는지 본다.</summary>
        /// <param name="data">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="part">놓인 기물</param>
        /// <returns>맞닿는지</returns>
        private static bool Touches(WagonPartData data, Vector2Int position, int rotation, PlacedPart part)
        {
            foreach (Vector2Int offset in data.GetCells(rotation))
            {
                foreach (Vector2Int step in NEIGHBORS)
                {
                    if (part.Covers(position + offset + step))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>기물을 놓을 자리가 하나라도 있는지 본다.</summary>
        /// <param name="layout">조립</param>
        /// <param name="data">기물</param>
        /// <returns>있는지</returns>
        private static bool HasSpot(WagonLayout layout, WagonPartData data)
        {
            for (int rotation = 0; rotation < ROTATIONS; rotation++)
            {
                for (int x = 0; x < layout.GridSize.x; x++)
                {
                    for (int y = 0; y < layout.GridSize.y; y++)
                    {
                        if (layout.CanPlace(data, new Vector2Int(x, y), rotation))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>기물을 놓을 수 있는 자리·회전을 모두 모은다.</summary>
        /// <param name="layout">조립</param>
        /// <param name="data">기물</param>
        /// <returns>자리 목록</returns>
        private static List<(Vector2Int position, int rotation)> Spots(WagonLayout layout, WagonPartData data)
        {
            List<(Vector2Int position, int rotation)> spots = new List<(Vector2Int position, int rotation)>();
            for (int rotation = 0; rotation < ROTATIONS; rotation++)
            {
                for (int x = 0; x < layout.GridSize.x; x++)
                {
                    for (int y = 0; y < layout.GridSize.y; y++)
                    {
                        Vector2Int position = new Vector2Int(x, y);
                        if (layout.CanPlace(data, position, rotation))
                        {
                            spots.Add((position, rotation));
                        }
                    }
                }
            }
            return spots;
        }
    }
}

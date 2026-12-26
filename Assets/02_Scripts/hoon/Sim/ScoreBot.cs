using System.Collections.Generic;
using RunSystem;
using UnityEngine;
using WagonSystem;

namespace Sim
{
    // 점수형 봇: 복사본 배치에서 사기·약한 기물과 바꾸기를 따져 골드 1당 배치 점수가 가장 많이 오르는 것부터 하고, 마땅치 않으면 다시 뽑고, 끝에 기물을 더 나은 자리로 옮긴다
    public class ScoreBot : IRunBot
    {
        private const int MAX_ACTIONS = 30;          // 준비 한 번에 하는 사기·바꾸기 최대 수
        private const int MAX_REROLLS = 6;           // 준비 한 번에 다시 뽑는 최대 수
        private const int REPLACE_CANDIDATES = 3;    // 바꿔 볼 약한 기물 수
        private const double MIN_GAIN = 1e-6d;

        private readonly BoardEval eval;
        private readonly ScoreWeights weights;

        // 따져 본 행동 하나: 진열 칸을 사서 그 자리에 놓기 (sell이 있으면 그 기물을 먼저 판다)
        private struct Plan
        {
            public int Offer;
            public PlacedPart Sell;   // 복사본의 기물, 없으면 null
            public Vector2Int Position;
            public int Rotation;
            public double Gain;
            public double Ratio;      // 골드 1당 오르는 점수
        }

        /// <summary>배치 점수와 가중치로 만든다.</summary>
        /// <param name="eval">배치 점수</param>
        /// <param name="weights">가중치</param>
        public ScoreBot(BoardEval eval, ScoreWeights weights)
        {
            this.eval = eval;
            this.weights = weights;
        }

        /// <summary>창고 기물을 놓고, 사기·바꾸기·다시 뽑기를 되풀이한 뒤 기물을 더 나은 자리로 옮긴다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="log">이번 준비 기록</param>
        public void PlayPrep(RunContext context, PrepLog log)
        {
            int round = context.Record.Round;
            WagonLayout scratch = Scratch(context);
            PlaceStored(context, scratch, round, log);
            int rerolls = 0;
            for (int i = 0; i < MAX_ACTIONS; i++)
            {
                double current = eval.Score(scratch, round);
                Plan buy = BestBuy(context, scratch, round, current);
                Plan replace = BestReplace(context, scratch, round, current);
                Plan best = buy.Ratio >= replace.Ratio ? buy : replace;
                if (ShouldReroll(context, best, rerolls) && context.Shop.TryReroll())
                {
                    rerolls++;
                    log.Reroll();
                    continue;
                }
                if (best.Gain <= MIN_GAIN || !Apply(context, scratch, best, log))
                {
                    break;
                }
            }
            Improve(context, scratch, round);
        }

        /// <summary>진짜 배치를 바꾸지 않고 따져 보려고, 놓인 기물을 그대로 놓은 복사본 배치를 만든다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <returns>복사본 배치</returns>
        private static WagonLayout Scratch(RunContext context)
        {
            WagonLayout scratch = context.WagonData.CreateLayout(new EffectBank());
            WagonSnapshot snapshot = new WagonSnapshot();
            snapshot.Capture(context.Layout);
            int lost = snapshot.Restore(scratch, context.Pieces);
            if (lost > 0)
            {
                Debug.LogWarning($"[Sim] 점수형 봇 복사본에 기물 {lost}개를 놓지 못함");
            }
            return scratch;
        }

        /// <summary>창고 기물을 점수가 가장 높은 자리에 놓고, 놓을 자리가 없으면 판다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="scratch">복사본 배치</param>
        /// <param name="round">지금 판</param>
        /// <param name="log">이번 준비 기록</param>
        private void PlaceStored(RunContext context, WagonLayout scratch, int round, PrepLog log)
        {
            WagonLayout layout = context.Layout;
            for (int i = layout.Storage.Count - 1; i >= 0; i--)
            {
                StoredPart stored = layout.Storage[i];
                if (eval.TryBestSpot(scratch, stored.Data, round, out Vector2Int position, out int rotation, out _) && layout.TryInstall(i, position, rotation))
                {
                    scratch.TryRestore(stored.Data, position, rotation, stored.Growth);
                    continue;
                }
                double gold = RunShop.GetSellPrice(stored.Data, stored.Growth);
                if (context.Shop.TrySellStored(i))
                {
                    log.Sell(stored.Data, gold);
                }
            }
        }

        /// <summary>살 수 있는 진열마다 가장 좋은 자리에 놓았을 때 골드 1당 오르는 점수가 가장 큰 것을 찾는다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="scratch">복사본 배치</param>
        /// <param name="round">지금 판</param>
        /// <param name="current">지금 점수</param>
        /// <returns>가장 좋은 사기, 없으면 Gain 0</returns>
        private Plan BestBuy(RunContext context, WagonLayout scratch, int round, double current)
        {
            Plan best = new Plan { Offer = -1, Ratio = double.MinValue };
            IReadOnlyList<WagonPartData> offers = context.Shop.Offers;
            for (int i = 0; i < offers.Count; i++)
            {
                WagonPartData offer = offers[i];
                if (offer == null || offer.Price > context.Shop.Gold || !eval.TryBestSpot(scratch, offer, round, out Vector2Int position, out int rotation, out double score))
                {
                    continue;
                }
                double gain = score - current;
                double ratio = gain / Mathf.Max(1, offer.Price);
                if (ratio > best.Ratio)
                {
                    best = new Plan { Offer = i, Position = position, Rotation = rotation, Gain = gain, Ratio = ratio };
                }
            }
            return best;
        }

        /// <summary>놓을 자리가 없는 진열을, 가장 약한 기물 몇 개 중 하나를 팔고 그 자리에 놓을 때 골드 1당 오르는 점수가 가장 큰 것을 찾는다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="scratch">복사본 배치</param>
        /// <param name="round">지금 판</param>
        /// <param name="current">지금 점수</param>
        /// <returns>가장 좋은 바꾸기, 없으면 Gain 0</returns>
        private Plan BestReplace(RunContext context, WagonLayout scratch, int round, double current)
        {
            Plan best = new Plan { Offer = -1, Ratio = double.MinValue };
            List<int> blocked = new List<int>();
            IReadOnlyList<WagonPartData> offers = context.Shop.Offers;
            for (int i = 0; i < offers.Count; i++)
            {
                if (offers[i] != null && offers[i].Kind != EWagonPartKind.Plank && !eval.TryBestSpot(scratch, offers[i], round, out _, out _, out _))
                {
                    blocked.Add(i);
                }
            }
            if (blocked.Count == 0)
            {
                return best;
            }
            foreach (PlacedPart weak in Weakest(scratch, round, current))
            {
                double gold = RunShop.GetSellPrice(weak.Data, weak.Growth);
                WagonPartData data = weak.Data;
                Vector2Int home = weak.Position;
                int homeTurn = weak.Rotation;
                int growth = weak.Growth;
                scratch.TryRemove(weak);
                foreach (int i in blocked)
                {
                    WagonPartData offer = offers[i];
                    double cost = offer.Price - gold;
                    if (offer.Price > context.Shop.Gold + gold || !eval.TryBestSpot(scratch, offer, round, out Vector2Int position, out int rotation, out double score))
                    {
                        continue;
                    }
                    double gain = score - current;
                    double ratio = gain / System.Math.Max(1d, cost);
                    if (ratio > best.Ratio)
                    {
                        best = new Plan { Offer = i, Sell = weak, Position = position, Rotation = rotation, Gain = gain, Ratio = ratio };
                    }
                }
                scratch.TryRestore(data, home, homeTurn, growth);
                if (best.Sell == weak)
                {
                    best.Sell = scratch.Placed[scratch.Placed.Count - 1];   // 되돌린 기물은 새 객체다
                }
            }
            return best;
        }

        /// <summary>뺐을 때 점수가 가장 적게 떨어지는 기물을 고른다 (판자·타워·들 수 없는 기물 제외).</summary>
        /// <param name="scratch">복사본 배치</param>
        /// <param name="round">지금 판</param>
        /// <param name="current">지금 점수</param>
        /// <returns>약한 순서로 몇 개</returns>
        private List<PlacedPart> Weakest(WagonLayout scratch, int round, double current)
        {
            List<(PlacedPart part, double loss)> losses = new List<(PlacedPart part, double loss)>();
            foreach (PlacedPart part in new List<PlacedPart>(scratch.Placed))
            {
                if (part.Data.Kind == EWagonPartKind.Plank || part.Data.IsTower || !scratch.Board.CanLift(part))
                {
                    continue;
                }
                Vector2Int home = part.Position;
                int homeTurn = part.Rotation;
                scratch.TryRemove(part);
                double loss = current - eval.Score(scratch, round);
                scratch.TryRestore(part.Data, home, homeTurn, part.Growth);
                losses.Add((scratch.Placed[scratch.Placed.Count - 1], loss));
            }
            losses.Sort((a, b) => a.loss.CompareTo(b.loss));
            List<PlacedPart> result = new List<PlacedPart>();
            for (int i = 0; i < losses.Count && i < REPLACE_CANDIDATES; i++)
            {
                result.Add(losses[i].part);
            }
            return result;
        }

        /// <summary>가장 좋은 행동이 골드 1당 기준보다 못하고, 다시 뽑고도 살 골드가 남으면 다시 뽑는다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="best">가장 좋은 행동</param>
        /// <param name="rerolls">이번 준비에서 다시 뽑은 수</param>
        /// <returns>다시 뽑을지</returns>
        private bool ShouldReroll(RunContext context, Plan best, int rerolls)
        {
            return best.Ratio < weights.RerollBelow && rerolls < MAX_REROLLS && context.Shop.Gold >= RunShop.REROLL_COST + 1;
        }

        /// <summary>고른 행동을 진짜 상점·배치와 복사본에 똑같이 한다.</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="scratch">복사본 배치</param>
        /// <param name="plan">고른 행동</param>
        /// <param name="log">이번 준비 기록</param>
        /// <returns>다 했는지</returns>
        private static bool Apply(RunContext context, WagonLayout scratch, Plan plan, PrepLog log)
        {
            RunShop shop = context.Shop;
            WagonLayout layout = context.Layout;
            if (plan.Sell != null)
            {
                PlacedPart real = FindTwin(layout, plan.Sell);
                double gold = RunShop.GetSellPrice(plan.Sell.Data, plan.Sell.Growth);
                if (real == null || !shop.TrySell(real))
                {
                    return false;
                }
                log.Sell(plan.Sell.Data, gold);
                scratch.TryRemove(plan.Sell);
            }
            WagonPartData piece = shop.Offers[plan.Offer];
            if (!shop.TryBuy(plan.Offer))
            {
                return false;
            }
            log.Buy(piece);
            if (!layout.TryInstall(layout.Storage.Count - 1, plan.Position, plan.Rotation))
            {
                return false;
            }
            scratch.TryRestore(piece, plan.Position, plan.Rotation);
            return true;
        }

        /// <summary>놓인 기물마다 점수가 더 높은 자리가 있으면 옮긴다 (한 번씩).</summary>
        /// <param name="context">지금 판 묶음</param>
        /// <param name="scratch">복사본 배치</param>
        /// <param name="round">지금 판</param>
        private void Improve(RunContext context, WagonLayout scratch, int round)
        {
            foreach (PlacedPart part in new List<PlacedPart>(scratch.Placed))
            {
                if (part.Data.Kind == EWagonPartKind.Plank || !scratch.Board.CanLift(part))
                {
                    continue;
                }
                PlacedPart real = FindTwin(context.Layout, part);
                if (real == null || !eval.TryBetterSpot(scratch, part, round, out Vector2Int position, out int rotation, out _))
                {
                    continue;
                }
                if (context.Layout.TryMove(real, position, rotation))
                {
                    scratch.TryMove(part, position, rotation);
                }
            }
        }

        /// <summary>복사본 기물과 같은 기물·자리·회전인 진짜 기물을 찾는다.</summary>
        /// <param name="layout">진짜 배치</param>
        /// <param name="part">복사본 기물</param>
        /// <returns>진짜 기물, 없으면 null</returns>
        private static PlacedPart FindTwin(WagonLayout layout, PlacedPart part)
        {
            foreach (PlacedPart real in layout.Placed)
            {
                if (real.Data == part.Data && real.Position == part.Position && real.Rotation == part.Rotation)
                {
                    return real;
                }
            }
            return null;
        }
    }
}

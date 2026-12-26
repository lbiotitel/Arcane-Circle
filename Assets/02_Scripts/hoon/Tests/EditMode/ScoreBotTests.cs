using System.Collections.Generic;
using Currencies;
using NUnit.Framework;
using RunSystem;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace Sim.Tests
{
    // 배치 점수(합체 짝·이웃 연결·골드 기물·빈 칸)와 점수형 봇이 실제 기물 데이터로 사고 놓는지 테스트
    public class ScoreBotTests
    {
        private List<WagonPartData> pieces;
        private WagonData wagonData;
        private RunMapData map;
        private BoardEval eval;
        private ScoreWeights weights;

        /// <summary>실제 기물·마차·런 지도 에셋을 읽고 점수표를 만든다.</summary>
        [OneTimeSetUp]
        public void LoadAssets()
        {
            pieces = LoadAll<WagonPartData>();
            wagonData = LoadAll<WagonData>()[0];
            map = LoadAll<RunMapData>()[0];
            weights = ScoreWeights.Default;
            eval = new BoardEval(PieceValues.FromPrices(pieces), weights, map.Fusions);
        }

        // 합체 짝이 맞닿으면 떨어져 있을 때보다 합체 가중치만큼 점수가 높다
        [Test]
        public void Score_TouchingFusionPair_AddsFusionWeight()
        {
            (WagonPartData a, WagonPartData b) = FindPlainPair();
            WagonLayout layout = wagonData.CreateLayout(new EffectBank());
            Assert.IsTrue(PlaceFirst(layout, a, out PlacedPart placedA));

            double touching = ScoreWith(layout, b, placedA, true);
            double apart = ScoreWith(layout, b, placedA, false);

            Assert.AreEqual(weights.Fusion, touching - apart, 1e-6d);
        }

        // 가장 좋은 자리는 합체 짝 옆이다
        [Test]
        public void TryBestSpot_PrefersFusionPartner()
        {
            (WagonPartData a, WagonPartData b) = FindPlainPair();
            WagonLayout layout = wagonData.CreateLayout(new EffectBank());
            Assert.IsTrue(PlaceFirst(layout, a, out PlacedPart placedA));

            Assert.IsTrue(eval.TryBestSpot(layout, b, 1, out Vector2Int position, out int rotation, out _));
            Assert.IsTrue(layout.TryRestore(b, position, rotation));

            Assert.IsTrue(PieceArea.IsTouching(placedA, layout.Placed[layout.Placed.Count - 1]));
        }

        // 골드 기물은 남은 판이 많을수록 점수가 높다
        [Test]
        public void Score_GoldPiece_WorthMoreEarly()
        {
            WagonPartData gold = pieces.Find(piece => piece.RoundGold > 0f && piece.Passives.Count == 0 && piece.Kind != EWagonPartKind.Plank);
            Assume.That(gold, Is.Not.Null, "판마다 골드를 주는 기물이 없음");
            WagonLayout layout = wagonData.CreateLayout(new EffectBank());
            Assert.IsTrue(PlaceFirst(layout, gold, out _));

            double early = eval.Score(layout, 1);
            double late = eval.Score(layout, 13);

            Assert.AreEqual(weights.Economy * gold.RoundGold / gold.GoldEvery * 12d, early - late, 1e-6d);
        }

        // 빈 칸은 정한 수까지만 점수가 된다
        [Test]
        public void Score_EmptyDeck_SpaceCapped()
        {
            WagonLayout layout = wagonData.CreateLayout(new EffectBank());
            Assume.That(BoardEval.CountDeck(layout, out _), Is.GreaterThan(weights.SpaceCap));

            Assert.AreEqual(weights.Space * weights.SpaceCap, eval.Score(layout, 1), 1e-6d);
        }

        // 점수형 봇은 여러 판 동안 골드를 쓰고 산 기물을 놓으며, 창고에 놓지 못한 기물을 남기지 않는다
        [Test]
        public void PlayPrep_SeveralRounds_SpendsAndPlaces()
        {
            FactionData faction = LoadAll<FactionData>().Find(data => data.Starters.Count > 0);
            RunContext context = new RunContext { Map = map, WagonData = wagonData, Pieces = pieces, Layout = wagonData.CreateLayout(new EffectBank()), Wallet = new CurrencyContainer() };
            context.Deck = new RunDeck(pieces, map);
            context.Layout.Reset(context.Deck.Begin(faction));
            context.Shop = new RunShop(context.Deck, context.Wallet, context.Layout);
            ScoreBot bot = new ScoreBot(eval, weights);
            int bought = 0;
            double income = 0d;
            double spent = 0d;
            for (int round = 1; round <= 6; round++)
            {
                context.Record.NextRound();
                context.Wallet.Add(ECurrencyType.Gold, map.Gold(round));
                income += map.Gold(round);
                context.Shop.Roll(round);
                PrepLog log = new PrepLog(context.Shop.Gold);

                bot.PlayPrep(context, log);

                bought += log.Bought.Count;
                spent += log.GoldSpent;
                Assert.AreEqual(0, new List<StoredPart>(context.Layout.Storage).FindAll(stored => !stored.Data.IsTower).Count, $"{round}판 창고에 기물이 남음");
            }
            Assert.Greater(bought, 0);
            Assert.GreaterOrEqual(spent, income * 0.5d, "받은 골드의 절반도 안 씀");
            Assert.Greater(context.Layout.Placed.Count, faction.Starters.Count);
        }

        /// <summary>그 종류의 에셋을 모두 읽는다.</summary>
        /// <typeparam name="T">에셋 종류</typeparam>
        /// <returns>에셋 목록</returns>
        private static List<T> LoadAll<T>() where T : Object
        {
            List<T> result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    result.Add(asset);
                }
            }
            return result;
        }

        /// <summary>규칙·골드가 없는 1칸 재료 둘로 된 합체 짝을 찾는다 (점수 차이가 합체에서만 나게).</summary>
        /// <returns>두 재료</returns>
        private (WagonPartData a, WagonPartData b) FindPlainPair()
        {
            foreach (FusionRecipe recipe in map.Fusions)
            {
                foreach (WagonPartData a in recipe.Materials)
                {
                    foreach (WagonPartData b in recipe.Materials)
                    {
                        if (recipe.Matches(a, b) && IsPlain(a) && IsPlain(b))
                        {
                            return (a, b);
                        }
                    }
                }
            }
            Assert.Inconclusive("규칙 없는 1칸 합체 재료 짝이 없음");
            return (null, null);
        }

        /// <summary>규칙·골드가 없는 1칸 기물인지 본다.</summary>
        /// <param name="piece">기물</param>
        /// <returns>단순한 기물인지</returns>
        private static bool IsPlain(WagonPartData piece)
        {
            return piece.Passives.Count == 0 && piece.RoundGold == 0f && piece.GetCells(0).Count == 1 && piece.Kind != EWagonPartKind.Plank && !piece.IsTower;
        }

        /// <summary>기물을 놓을 수 있는 첫 칸에 놓는다.</summary>
        /// <param name="layout">배치</param>
        /// <param name="piece">기물</param>
        /// <param name="placed">놓인 기물</param>
        /// <returns>놓았는지</returns>
        private static bool PlaceFirst(WagonLayout layout, WagonPartData piece, out PlacedPart placed)
        {
            placed = null;
            for (int x = 0; x < layout.GridSize.x; x++)
            {
                for (int y = 0; y < layout.GridSize.y; y++)
                {
                    if (layout.TryRestore(piece, new Vector2Int(x, y), 0))
                    {
                        placed = layout.Placed[layout.Placed.Count - 1];
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>기물을 다른 기물에 맞닿게(또는 떨어지게) 놓은 점수를 재고 다시 뗀다.</summary>
        /// <param name="layout">배치</param>
        /// <param name="piece">놓을 기물</param>
        /// <param name="other">기준 기물</param>
        /// <param name="touching">맞닿게 놓을지</param>
        /// <returns>점수</returns>
        private double ScoreWith(WagonLayout layout, WagonPartData piece, PlacedPart other, bool touching)
        {
            for (int x = 0; x < layout.GridSize.x; x++)
            {
                for (int y = 0; y < layout.GridSize.y; y++)
                {
                    if (!layout.TryRestore(piece, new Vector2Int(x, y), 0))
                    {
                        continue;
                    }
                    PlacedPart added = layout.Placed[layout.Placed.Count - 1];
                    if (PieceArea.IsTouching(added, other) == touching)
                    {
                        double score = eval.Score(layout, 1);
                        layout.TryRemove(added);
                        return score;
                    }
                    layout.TryRemove(added);
                }
            }
            Assert.Fail(touching ? "맞닿는 자리가 없음" : "떨어진 자리가 없음");
            return 0d;
        }
    }
}

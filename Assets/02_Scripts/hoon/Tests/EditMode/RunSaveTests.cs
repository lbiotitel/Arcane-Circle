using System.Collections.Generic;
using System.IO;
using System.Linq;
using CastleSystem;
using Currencies;
using NUnit.Framework;
using Pvp;
using RunSystem;
using Stats;
using UnityEditor;
using UnityEngine;

namespace RunSaving.Tests
{
    // 도전을 파일에 썼다 되살리기, 고친 파일·깨진 파일 가리기 테스트 (실제 기물 에셋을 쓴다)
    public class RunSaveTests
    {
        private string folder;
        private RunSaveFile file;
        private List<PieceData> pieces;
        private RunMapData map;

        /// <summary>임시 폴더와 기물을 준비한다.</summary>
        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "RunSaveTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            file = new RunSaveFile(Path.Combine(folder, "run.json"));
            pieces = LoadAll<PieceData>();
            map = LoadAll<RunMapData>()[0];
        }

        /// <summary>임시 폴더를 지운다.</summary>
        [TearDown]
        public void TearDown()
        {
            Directory.Delete(folder, true);
        }

        // 성적·골드·덱·성·창고·상점이 파일을 거쳐도 그대로 돌아온다
        [Test]
        public void WriteRead_RestoresEverything()
        {
            RunContext source = CreatePlayed();
            file.Write(new RunSave(source, false, null, new PvpRun()));

            RunSave save = file.Read();
            RunContext loaded = CreateEmpty();
            save.Restore(loaded);

            Assert.IsFalse(save.IsRoundOver);
            Assert.IsNull(save.Opponent);
            Assert.AreEqual(4, loaded.Record.Round);
            Assert.AreEqual(3, loaded.Record.Hearts);
            Assert.AreEqual(1, loaded.Record.Trophies);
            Assert.AreEqual(source.Shop.Gold, loaded.Shop.Gold);
            Assert.AreEqual(2.5d, loaded.PartGold);
            CollectionAssert.AreEqual(source.Deck.Pieces, loaded.Deck.Pieces);
            Assert.AreEqual(source.Layout.Board.Land, loaded.Layout.Board.Land);
            Assert.AreEqual(source.Layout.LandTickets, loaded.Layout.LandTickets);
            CollectionAssert.AreEqual(source.Layout.Placed.Select(Describe), loaded.Layout.Placed.Select(Describe));
            Assert.AreEqual(7d, loaded.Layout.EffectBank.Of(loaded.Layout.Placed[0]).StatBoosts.RunBoosts[0].Value);
            CollectionAssert.AreEqual(source.Layout.Storage.Select(stored => stored.Data), loaded.Layout.Storage.Select(stored => stored.Data));
            Assert.AreEqual(5d, loaded.Layout.Storage.Single(stored => stored.Growth == 6).Boosts[0].Value);
            CollectionAssert.AreEqual(source.Shop.Offers, loaded.Shop.Offers);
            for (int i = 0; i < RunShop.OFFER_COUNT; i++)
            {
                Assert.AreEqual(source.Shop.PriceOf(i), loaded.Shop.PriceOf(i));
                Assert.AreEqual(source.Shop.IsLocked(i), loaded.Shop.IsLocked(i));
            }
        }

        // 되살리는 동안에는 알리지 않고 끝에 한 번만 알린다
        [Test]
        public void Restore_NotifiesLayoutOnce()
        {
            RunSave save = new RunSave(CreatePlayed(), false, null, new PvpRun());
            RunContext loaded = CreateEmpty();
            int count = 0;
            loaded.Layout.OnChanged += () => count++;

            save.Restore(loaded);
            Assert.AreEqual(1, count);
        }

        // 메모장으로 고친 파일은 받지 않고 바로 전 저장을 쓴다
        [Test]
        public void Read_Edited_FallsBackToPrevious()
        {
            RunContext context = CreatePlayed();
            file.Write(new RunSave(context, false, null, new PvpRun()));
            context.Record.NextRound();
            file.Write(new RunSave(context, false, null, new PvpRun()));
            string path = Path.Combine(folder, "run.json");
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"hearts\":3", "\"hearts\":5"));

            RunContext loaded = CreateEmpty();
            file.Read().Restore(loaded);
            Assert.AreEqual(4, loaded.Record.Round);
            Assert.AreEqual(3, loaded.Record.Hearts);
        }

        // 바로 전 저장도 없으면 저장이 없는 것으로 본다
        [Test]
        public void Read_BrokenOrDeleted_Null()
        {
            File.WriteAllText(Path.Combine(folder, "run.json"), "x");
            Assert.IsNull(file.Read());

            RunContext context = CreatePlayed();
            file.Write(new RunSave(context, false, null, new PvpRun()));
            Assert.IsNotNull(file.Read());
            file.Delete();
            Assert.IsNull(file.Read());
        }

        // 대결 중에 저장하면 찾은 상대가 남는다
        [Test]
        public void WriteRead_KeepsOpponent()
        {
            CastleSnapshot opponent = new CastleSnapshot { Name = "상대", Round = 4 };
            file.Write(new RunSave(CreatePlayed(), false, opponent, new PvpRun()));

            Assert.AreEqual("상대", file.Read().Opponent.Name);
        }

        /// <summary>몇 판 진행한 판을 만든다.</summary>
        /// <returns>판 묶음</returns>
        private RunContext CreatePlayed()
        {
            RunContext context = CreateEmpty();
            for (int i = 0; i < 4; i++)
            {
                context.Record.NextRound();
            }
            context.Record.Win();
            context.Record.Lose();
            context.Record.Lose();
            context.PartGold = 2.5d;
            context.Wallet.Add(ECurrencyType.Gold, 500d);
            context.Layout.Reset(context.Deck.Begin(LoadAll<FactionData>().Find(faction => faction.Faction == EFaction.Human)));
            context.Layout.AddLandTicket();
            context.Layout.AddLandTicket();
            Assert.IsTrue(context.Layout.TryExpand(Vector2Int.left));
            PlaceFirst(context.Layout);
            context.Layout.EffectBank.Of(context.Layout.Placed[0]).StatBoosts.AddRunBoost(new StatModifier(EStatType.MaxHp, EStatModType.Flat, 7d));
            context.Layout.Restore(Capture(context.Layout), pieces, context.Layout.Storage.Append(new StoredPart(pieces[0], 6, new[] { new StatModifier(EStatType.MaxHp, EStatModType.Flat, 5d) })).ToList(), context.Layout.LandTickets);
            context.Shop.Roll(4);
            context.Shop.TryBuy(0);
            context.Shop.ToggleLock(2);
            return context;
        }

        /// <summary>창고 기물 하나를 놓을 수 있는 첫 자리에 돌려 놓는다.</summary>
        /// <param name="layout">성 조립</param>
        private static void PlaceFirst(CastleLayout layout)
        {
            for (int i = 0; i < layout.Storage.Count; i++)
            {
                foreach (Vector2Int cell in layout.Board.Chassis.ToList())
                {
                    if (layout.TryInstall(i, cell, 1))
                    {
                        return;
                    }
                }
            }
            Assert.Fail("놓을 수 있는 시작 기물이 없음");
        }

        /// <summary>성을 옮겨 적는다.</summary>
        /// <param name="layout">성 조립</param>
        /// <returns>배치</returns>
        private static CastleSnapshot Capture(CastleLayout layout)
        {
            CastleSnapshot snapshot = new CastleSnapshot();
            snapshot.Capture(layout);
            return snapshot;
        }

        /// <summary>시작 전 판을 만든다.</summary>
        /// <returns>판 묶음</returns>
        private RunContext CreateEmpty()
        {
            RunContext context = new RunContext { Map = map, Pieces = pieces, Faction = EFaction.Human, Wallet = new CurrencyContainer(), Deck = new RunDeck(pieces, map) };
            context.Layout = LoadAll<CastleData>()[0].CreateLayout(new EffectBank());
            context.Shop = new RunShop(context.Deck, context.Wallet, context.Layout);
            return context;
        }

        /// <summary>놓인 기물을 비교할 글로 바꾼다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>글</returns>
        private static string Describe(PlacedPart part)
        {
            return $"{part.Data.Id} {part.Position} {part.Rotation} {part.Growth} {part.IsMirrored}";
        }

        /// <summary>그 타입의 에셋을 모두 읽는다.</summary>
        /// <returns>에셋들</returns>
        private static List<T> LoadAll<T>() where T : Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using Pvp;
using Sim;
using UnityEditor;
using WagonSystem;

namespace PvpStats.Tests
{
    // 가치 학습이 가짜 대결에서 정답을 되찾는지, 가치표 저장·적용, 시뮬 인자의 가치표 경로 테스트
    public class ValueLearnerTests
    {
        private const double TRUE_K = 0.15d;     // 가짜 대결의 가격 1 영향
        private const double TRUE_B = 0.2d;      // 가짜 대결의 우리 쪽 유리함
        private const double STRONG_BONUS = 1d;  // 센 기물 하나의 숨은 로짓
        private const int DUELS = 4000;
        private const int SIDE = 6;

        private List<WagonPartData> pool;
        private Dictionary<string, WagonPartData> byId;

        /// <summary>판자가 아닌 실제 기물 20개(가격이 섞이게)를 고른다.</summary>
        [OneTimeSetUp]
        public void LoadAssets()
        {
            pool = new List<WagonPartData>();
            byId = new Dictionary<string, WagonPartData>();
            Dictionary<int, int> perPrice = new Dictionary<int, int>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece == null || piece.Kind == EWagonPartKind.Plank || piece.Price <= 0)
                {
                    continue;
                }
                byId[piece.Id] = piece;
                perPrice.TryGetValue(piece.Price, out int count);
                if (pool.Count < 21 && count < 5)
                {
                    pool.Add(piece);
                    perPrice[piece.Price] = count + 1;
                }
            }
        }

        /// <summary>정해 둔 k·b·센 기물로 가짜 대결을 만든다 (마지막 기물은 다섯 판에만 나온다).</summary>
        /// <returns>대결 기록</returns>
        private List<DuelRow> MakeDuels()
        {
            System.Random random = new System.Random(7);
            WagonPartData strong = pool[0];
            WagonPartData rare = pool[pool.Count - 1];
            List<DuelRow> rows = new List<DuelRow>();
            for (int i = 0; i < DUELS; i++)
            {
                List<string> mine = new List<string>();
                List<string> theirs = new List<string>();
                double z = TRUE_B;
                for (int j = 0; j < SIDE; j++)
                {
                    WagonPartData a = pool[random.Next(pool.Count - 1)];
                    WagonPartData b = pool[random.Next(pool.Count - 1)];
                    mine.Add(a.Id);
                    theirs.Add(b.Id);
                    z += TRUE_K * (a.Price - b.Price) + (a == strong ? STRONG_BONUS : 0d) - (b == strong ? STRONG_BONUS : 0d);
                }
                if (i < 5)
                {
                    mine.Add(rare.Id);
                    z += TRUE_K * rare.Price;
                }
                bool won = random.NextDouble() < 1d / (1d + System.Math.Exp(-z));
                rows.Add(new DuelRow("d" + i, "bot-" + i, "bot-x", "0.1.0", 1, 0, 5, "Orc", "Elf", mine, theirs, new List<double>(), won, 10f, ""));
            }
            return rows;
        }

        // 센 기물은 가격보다 높게, 다섯 판만 나온 기물은 가격 근처, k·b는 정답 근처, 가격만 쓴 예측보다 낫다
        [Test]
        public void Learn_FakeDuels_RecoversTruth()
        {
            Assume.That(pool.Count, Is.GreaterThanOrEqualTo(12));
            LearnResult result = ValueLearner.Learn(MakeDuels(), byId, ValueLearner.RIDGE);

            PieceValue strong = result.Values.Find(value => value.Id == pool[0].Id);
            PieceValue rare = result.Values.Find(value => value.Id == pool[pool.Count - 1].Id);
            Assert.AreEqual(TRUE_K, result.PriceScale, 0.04d);
            Assert.AreEqual(TRUE_B, result.SideBias, 0.15d);
            Assert.Greater(strong.Gap, 3d);
            Assert.Less(System.Math.Abs(rare.Gap), 1.5d);
            Assert.AreEqual(5, rare.Games);
            Assert.IsTrue(result.IsBetter);
            Assert.Greater(result.TestSamples, DUELS / 10);
        }

        // 기물 효과가 없는 대결이면 배운 가치가 가격과 거의 같고 가격만 쓴 예측보다 나아지지 않는다
        [Test]
        public void Learn_NoHiddenEffect_StaysNearPrice()
        {
            System.Random random = new System.Random(3);
            List<DuelRow> rows = new List<DuelRow>();
            for (int i = 0; i < DUELS; i++)
            {
                List<string> mine = new List<string>();
                List<string> theirs = new List<string>();
                double z = 0d;
                for (int j = 0; j < SIDE; j++)
                {
                    WagonPartData a = pool[random.Next(pool.Count)];
                    WagonPartData b = pool[random.Next(pool.Count)];
                    mine.Add(a.Id);
                    theirs.Add(b.Id);
                    z += TRUE_K * (a.Price - b.Price);
                }
                rows.Add(new DuelRow("d" + i, "bot-" + i, "bot-x", "0.1.0", 1, 0, 5, "Orc", "Elf", mine, theirs, new List<double>(), random.NextDouble() < 1d / (1d + System.Math.Exp(-z)), 10f, ""));
            }

            LearnResult result = ValueLearner.Learn(rows, byId, ValueLearner.RIDGE);

            foreach (PieceValue value in result.Values)
            {
                Assert.Less(System.Math.Abs(value.Gap), 2.5d, value.Id);
            }
        }

        // 가치표는 저장 뒤 다시 읽히고, 적용하면 표의 기물은 배운 값, 없는 기물은 가격, 판자는 0
        [Test]
        public void Book_SaveLoadAndApply()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "values_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            WagonPartData learnedPiece = pool[0];
            WagonPartData other = pool[1];
            WagonPartData plank = null;
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece != null && piece.Kind == EWagonPartKind.Plank)
                {
                    plank = piece;
                    break;
                }
            }
            PieceValueBook book = new PieceValueBook("시험", "2026-12-23 21:00");
            book.Entries.Add(new PieceValueEntry(learnedPiece.Id, 9.5d));
            book.Save(path);

            PieceValueBook loaded = PieceValueBook.Load(path);
            PieceValues values = PieceValues.FromBook(loaded, new List<WagonPartData> { learnedPiece, other, plank });
            System.IO.File.Delete(path);

            Assert.AreEqual("시험", loaded.Source);
            Assert.AreEqual(9.5d, values.Of(learnedPiece), 1e-9d);
            Assert.AreEqual(other.Price, values.Of(other), 1e-9d);
            Assert.AreEqual(0d, values.Of(plank), 1e-9d);
            Assert.IsNull(PieceValueBook.Load(path));
        }

        // 배운 가치 성향은 가치표 경로와 함께 넘어가고, 경로가 없으면 읽기 실패
        [Test]
        public void SimArgs_LearnedNeedsValuesPath()
        {
            SimSettings settings = new SimSettings { RunsPerFaction = 2, OutputPath = "C:/out/0.json", ValuesPath = "C:/my values/v.json" };
            settings.Styles.Clear();
            settings.Styles.Add(EBotStyle.Learned);
            settings.Styles.Add(EBotStyle.Score);
            settings.Factions.Add(RunSystem.EFaction.Orc);

            Assert.IsTrue(SimArgs.TryParse(Split(SimArgs.ToArgs(settings)), out SimSettings parsed));
            Assert.AreEqual("C:/my values/v.json", parsed.ValuesPath);
            CollectionAssert.AreEqual(settings.Styles, parsed.Styles);

            settings.ValuesPath = "";
            Assert.IsFalse(SimArgs.TryParse(Split(SimArgs.ToArgs(settings)), out _));
        }

        /// <summary>명령줄 글을 따옴표를 지켜 인자로 나눈다.</summary>
        /// <param name="line">명령줄</param>
        /// <returns>인자</returns>
        private static string[] Split(string line)
        {
            List<string> args = new List<string>();
            System.Text.StringBuilder current = new System.Text.StringBuilder();
            bool quoted = false;
            foreach (char c in line)
            {
                if (c == '"')
                {
                    quoted = !quoted;
                }
                else if (c == ' ' && !quoted)
                {
                    if (current.Length > 0)
                    {
                        args.Add(current.ToString());
                        current.Clear();
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            if (current.Length > 0)
            {
                args.Add(current.ToString());
            }
            return args.ToArray();
        }
    }
}

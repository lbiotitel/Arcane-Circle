using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Sim;

namespace PvpStats.Tests
{
    // 밸런스 지문, 묶음 정보 저장, 지문별 묶음 고르기, 버전 번호 붙이기, 여러 묶음 합쳐 읽기 테스트
    public class BatchPoolTests
    {
        private string root;

        /// <summary>테스트마다 빈 임시 폴더를 만든다.</summary>
        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "batchpool_test_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
        }

        /// <summary>임시 폴더를 지운다.</summary>
        [TearDown]
        public void TearDown()
        {
            Directory.Delete(root, true);
        }

        /// <summary>임시 폴더 아래에 파일을 쓴다.</summary>
        /// <param name="relative">상대 경로</param>
        /// <param name="text">내용</param>
        private void Write(string relative, string text)
        {
            string path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        /// <summary>지문이 있는 묶음 하나를 만든다.</summary>
        /// <param name="name">묶음 이름</param>
        /// <param name="hash">밸런스 지문</param>
        /// <param name="time">시각</param>
        /// <returns>묶음</returns>
        private PoolEntry Entry(string name, string hash, string time)
        {
            return new PoolEntry(Path.Combine(root, name), new BatchInfo("Score", 10, time, hash, "abc"), 10);
        }

        // 같은 내용이면 같은 지문, .asset 하나만 바꿔도 다른 지문, .asset 아닌 파일은 상관없다
        [Test]
        public void Of_ChangesOnlyWithAssetContent()
        {
            Write("data/Pieces/a.asset", "price: 2");
            Write("data/b.asset", "x");
            string first = BalancePrint.Of(Path.Combine(root, "data"));
            Write("data/readme.txt", "무시");
            string same = BalancePrint.Of(Path.Combine(root, "data"));
            Write("data/Pieces/a.asset", "price: 3");
            string changed = BalancePrint.Of(Path.Combine(root, "data"));

            Assert.AreEqual(12, first.Length);
            Assert.AreEqual(first, same);
            Assert.AreNotEqual(first, changed);
            Assert.AreEqual("", BalancePrint.Of(Path.Combine(root, "none")));
        }

        // 묶음 정보는 저장 뒤 다시 읽히고, 없으면 null
        [Test]
        public void BatchInfo_SaveAndLoad_RoundTrips()
        {
            string folder = Path.Combine(root, "b1");
            new BatchInfo("Grade+Score", 504, "2026-12-23 19:05", "0123456789ab", "5cac9a13").Save(BatchInfo.PathIn(folder));

            BatchInfo info = BatchInfo.Load(BatchInfo.PathIn(folder));

            Assert.AreEqual("Grade+Score", info.Styles);
            Assert.AreEqual(504, info.Runs);
            Assert.AreEqual("0123456789ab", info.BalanceHash);
            Assert.AreEqual("5cac9a13", info.Commit);
            Assert.IsNull(BatchInfo.Load(BatchInfo.PathIn(Path.Combine(root, "none"))));
        }

        // 지문이 같고 빼지 않은 묶음만 고르고, 지문이 비면 아무것도 안 고른다
        [Test]
        public void FoldersOf_SameHashAndNotExcluded()
        {
            List<PoolEntry> entries = new List<PoolEntry>
            {
                Entry("b1", "aaa", "2026-12-23 10:00"), Entry("b2", "bbb", "2026-12-23 11:00"), Entry("b3", "aaa", "2026-12-23 12:00"),
                new PoolEntry(Path.Combine(root, "b4"), null, 5),
            };

            List<string> folders = BatchPool.FoldersOf(entries, "aaa", new List<string> { "b3" });

            CollectionAssert.AreEqual(new[] { Path.Combine(root, "b1") }, folders);
            Assert.AreEqual(0, BatchPool.FoldersOf(entries, "", new List<string>()).Count);
        }

        // 지문에 처음 나온 시각 순으로 번호를 붙이고, 이미 있는 번호는 그대로, 새 지문은 다음 번호
        [Test]
        public void Number_ByFirstTime_KeepsExisting()
        {
            List<BalanceVersion> versions = new List<BalanceVersion>();
            List<PoolEntry> entries = new List<PoolEntry> { Entry("b2", "bbb", "2026-12-23 11:00"), Entry("b1", "aaa", "2026-12-23 10:00"), Entry("b3", "aaa", "2026-12-23 12:00") };

            Assert.IsTrue(BatchPool.Number(versions, entries));
            Assert.AreEqual(1, BatchPool.Find(versions, "aaa").Number);
            Assert.AreEqual(2, BatchPool.Find(versions, "bbb").Number);
            Assert.AreEqual("2026-12-23 10:00", BatchPool.Find(versions, "aaa").Since);
            Assert.IsFalse(BatchPool.Number(versions, entries));

            entries.Add(Entry("b0", "ccc", "2026-12-22 09:00"));
            Assert.IsTrue(BatchPool.Number(versions, entries));
            Assert.AreEqual(3, BatchPool.Find(versions, "ccc").Number);
        }

        // 버전 이름은 저장 뒤 다시 읽힌다
        [Test]
        public void Versions_SaveAndLoad_KeepsName()
        {
            string path = Path.Combine(root, "versions.json");
            List<BalanceVersion> versions = new List<BalanceVersion> { new BalanceVersion("aaa", 1, "2026-12-23 10:00") };
            versions[0].Name = "창병 너프 전";
            BatchPool.SaveVersions(path, versions);

            List<BalanceVersion> loaded = BatchPool.LoadVersions(path);

            Assert.AreEqual(1, loaded.Count);
            Assert.AreEqual("창병 너프 전", loaded[0].Name);
            Assert.AreEqual(0, BatchPool.LoadVersions(Path.Combine(root, "none.json")).Count);
        }

        // 묶음 폴더를 읽으면 정보 파일과 끝낸 런 수(진행 파일 합)가 들어오고, 여러 폴더 기록이 합쳐진다
        [Test]
        public void ScanAndLoadFolders_SumsRunsAndRows()
        {
            string b1 = Path.Combine(root, "b1");
            string b2 = Path.Combine(root, "b2");
            new BatchInfo("Score", 4, "2026-12-23 10:00", "aaa", "").Save(BatchInfo.PathIn(b1));
            SimStore one = new SimStore(Path.Combine(b1, "0.json"));
            one.AddRun(new RunRow("bot-1", "0.1.0", "Score", "Orc", 3, 1, 0, false, new UnityEngine.Vector2Int(8, 6), new List<UnityEngine.Vector2Int>(), "", ""));
            one.Save(1);
            SimStore two = new SimStore(Path.Combine(b1, "1.json"));
            two.Save(2);
            SimStore three = new SimStore(Path.Combine(b2, "0.json"));
            three.AddRun(new RunRow("bot-2", "0.1.0", "Grade", "Elf", 3, 1, 0, false, new UnityEngine.Vector2Int(8, 6), new List<UnityEngine.Vector2Int>(), "", ""));
            three.Save(1);

            List<PoolEntry> entries = BatchPool.Scan(root);

            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual(3, entries[0].RunsDone);
            Assert.AreEqual("aaa", entries[0].Hash);
            Assert.AreEqual("", entries[1].Hash);
            Assert.AreEqual(2, SimStore.LoadRunsFolders(new[] { b1, b2 }).Count);
        }
    }
}

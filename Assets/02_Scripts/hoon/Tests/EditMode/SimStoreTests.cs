using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Sim.Tests
{
    // SimStore의 런 기록 저장·읽기와 예전 파일(런 기록 없음) 호환 테스트
    public class SimStoreTests
    {
        private string path;

        /// <summary>테스트마다 빈 임시 파일 경로를 정한다.</summary>
        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "simstore_test_" + System.Guid.NewGuid().ToString("N") + ".json");
        }

        /// <summary>임시 파일을 지운다.</summary>
        [TearDown]
        public void TearDown()
        {
            SimStore.Clear(path);
        }

        // 더한 런은 저장 뒤 다시 읽어도 같고, 진행 파일에 끝낸 런 수가 남는다
        [Test]
        public void AddRun_SaveAndLoad_RoundTrips()
        {
            SimStore store = new SimStore(path);
            store.AddRun(new RunRow("bot-1", "0.1.0", "Grade", "Orc", 12, 10, 3, true, new Vector2Int(8, 6),
                new List<Vector2Int> { new Vector2Int(1, 2) }, "{\"parts\":[]}", "2026-12-21T00:00:00.000Z"));
            store.Save(1);

            List<RunRow> runs = SimStore.LoadRuns(path);

            Assert.AreEqual(1, runs.Count);
            Assert.AreEqual("bot-1", runs[0].PlayerId);
            Assert.IsTrue(runs[0].Cleared);
            Assert.AreEqual(new Vector2Int(8, 6), runs[0].GridSize);
            Assert.AreEqual(new Vector2Int(1, 2), runs[0].Chassis[0]);
            Assert.AreEqual("{\"parts\":[]}", runs[0].Layout);
            Assert.AreEqual(1, SimStore.ReadProgress(path));
        }

        // 런 기록을 넣기 전에 저장한 파일은 대결 기록만 읽히고 런은 빈 목록이다
        [Test]
        public void LoadRuns_OldFileWithoutRuns_Empty()
        {
            File.WriteAllText(path, "{\"rows\":[]}");

            Assert.AreEqual(0, SimStore.LoadRuns(path).Count);
            Assert.AreEqual(0, SimStore.Load(path).Count);
        }

        // 판 기록도 저장 뒤 다시 읽히고, 예전 파일이면 빈 목록이다
        [Test]
        public void AddRound_SaveAndLoad_RoundTrips()
        {
            File.WriteAllText(path, "{\"rows\":[]}");
            Assert.AreEqual(0, SimStore.LoadRounds(path).Count);

            SimStore store = new SimStore(path);
            PrepLog log = new PrepLog(7d);
            log.Reroll();
            RoundRow row = new RoundRow("bot-1", "Score", "Orc", 3, log, 2d, 9, 4, 31.5d);
            row.Finish(1, true, 2, 5);
            store.AddRound(row);
            store.Save(0);

            List<RoundRow> rounds = SimStore.LoadRounds(path);
            Assert.AreEqual(1, rounds.Count);
            Assert.AreEqual("Score", rounds[0].Style);
            Assert.AreEqual(1, rounds[0].Rerolls);
            Assert.AreEqual(31.5d, rounds[0].BoardScore, 1e-9);
            Assert.IsTrue(rounds[0].Won);
            Assert.AreEqual(1, rounds[0].Fusions);
        }

        // 이어 쌓을 때 예전 런을 지우지 않는다
        [Test]
        public void Reopen_KeepsEarlierRuns()
        {
            SimStore first = new SimStore(path);
            first.AddRun(new RunRow("bot-1", "0.1.0", "Grade", "Orc", 5, 2, 0, false, Vector2Int.one, new List<Vector2Int>(), "{}", ""));
            first.Save(1);

            SimStore second = new SimStore(path);
            second.AddRun(new RunRow("bot-2", "0.1.0", "Grade", "Elf", 6, 3, 0, false, Vector2Int.one, new List<Vector2Int>(), "{}", ""));
            second.Save(2);

            Assert.AreEqual(2, SimStore.LoadRuns(path).Count);
        }
    }
}

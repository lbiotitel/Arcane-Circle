using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Rank.Tests
{
    // 받아 둔 순위표의 유효 시간, 이어 붙이기, 파일 저장 테스트
    public class RankCacheTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
        private string path;

        /// <summary>테스트마다 새 파일 경로를 쓴다.</summary>
        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), $"ranks_{Guid.NewGuid():N}.json");
        }

        /// <summary>테스트 파일을 지운다.</summary>
        [TearDown]
        public void TearDown()
        {
            File.Delete(path);
        }

        // 한 시간 안이고 시즌이 같을 때만 다시 쓰고, 시계를 뒤로 돌리면 새로 받는다
        [TestCase(1, 0, true)]
        [TestCase(1, 59, true)]
        [TestCase(1, 60, false)]
        [TestCase(1, -1, false)]
        [TestCase(2, 0, false)]
        public void IsFresh_SeasonAndTime(int season, int minutes, bool expected)
        {
            Assert.AreEqual(expected, RankCache.Create(1, Now, new List<RankEntry>(), true).IsFresh(season, Now.AddMinutes(minutes)));
        }

        // 저장하고 읽으면 줄, 받은 시각, 끝 여부가 그대로다
        [Test]
        public void SaveLoad_KeepsEverything()
        {
            RankCache.Create(1, Now, new List<RankEntry> { new RankEntry("a", "오리#1", 512, 7, "Orc") }, true).Save(path);

            RankCache loaded = RankCache.Load(path);

            Assert.IsTrue(loaded.IsFresh(1, Now));
            Assert.AreEqual(Now, loaded.UpdatedAt);
            Assert.IsTrue(loaded.IsEnd);
            RankEntry entry = loaded.Entries[0];
            Assert.AreEqual("a 오리#1 512 7 Orc", $"{entry.PlayerId} {entry.Nickname} {entry.Rp} {entry.BestTrophies} {entry.Faction}");
        }

        // 파일이 없거나 깨졌으면 새로 받게 빈 순위표를 준다
        [TestCase(null)]
        [TestCase("")]
        [TestCase("깨진 파일")]
        public void Load_MissingOrBroken_NotFresh(string text)
        {
            if (text != null)
            {
                File.WriteAllText(path, text);
            }
            RankCache loaded = RankCache.Load(path);

            Assert.IsFalse(loaded.IsFresh(0, Now));
            Assert.AreEqual(0, loaded.Entries.Count);
        }

        // 이어 받은 줄은 뒤에 붙고, 두 번 온 사람은 앞 줄만 남으며, 받은 시각은 처음 그대로다
        [Test]
        public void Joined_RepeatedPlayer_KeepsFirst()
        {
            RankCache known = RankCache.Create(1, Now, new List<RankEntry> { new RankEntry("a", "", 300, 0, ""), new RankEntry("b", "", 200, 0, "") }, false);

            RankCache joined = known.Joined(new List<RankEntry> { new RankEntry("a", "", 190, 0, ""), new RankEntry("c", "", 200, 0, "") }, true);

            Assert.AreEqual("a,b,c", string.Join(",", joined.Entries.ConvertAll(entry => entry.PlayerId)));
            Assert.AreEqual(300, joined.Entries[0].Rp);
            Assert.AreEqual(Now, joined.UpdatedAt);
            Assert.IsTrue(joined.IsEnd);
            Assert.AreEqual(2, known.Entries.Count);
        }
    }
}

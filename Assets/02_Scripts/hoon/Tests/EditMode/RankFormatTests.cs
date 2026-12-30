using System.Collections.Generic;
using NUnit.Framework;

namespace Rank.Tests
{
    // RankFormat의 순위 문서·검색 JSON 만들기와 응답 읽기 테스트
    public class RankFormatTests
    {
        private const string FIELDS = "{\"fields\":{\"playerId\":{\"stringValue\":\"u1\"},\"nickname\":{\"stringValue\":\"오리#1\"},\"season\":{\"integerValue\":\"1\"},"
            + "\"rp\":{\"integerValue\":\"512\"},\"bestTrophies\":{\"integerValue\":\"10\"},\"faction\":{\"stringValue\":\"Orc\"}}}";

        // 문서 이름은 시즌_플레이어
        [Test]
        public void RankId_SeasonAndPlayer()
        {
            Assert.AreEqual("1_u1", RankFormat.RankId(1, "u1"));
        }

        // 쓰기에는 모든 칸이 들어가고 time은 서버 시각이다
        [Test]
        public void ToRankWrite_HasFieldsAndTime()
        {
            string write = RankFormat.ToRankWrite("n/ranks/1_u1", 1, new RankEntry("u1", "오리#1", 512, 10, "Orc"));

            StringAssert.StartsWith("{\"update\":{\"name\":\"n/ranks/1_u1\",\"fields\":{", write);
            StringAssert.Contains("\"nickname\":{\"stringValue\":\"오리#1\"}", write);
            StringAssert.Contains("\"season\":{\"integerValue\":\"1\"}", write);
            StringAssert.Contains("\"rp\":{\"integerValue\":\"512\"}", write);
            StringAssert.Contains("\"bestTrophies\":{\"integerValue\":\"10\"}", write);
            StringAssert.EndsWith("}},\"updateTransforms\":[{\"fieldPath\":\"time\",\"setToServerValue\":\"REQUEST_TIME\"}]}", write);
        }

        // 순위표 검색은 시즌이 같고 RP가 0보다 큰 줄을 RP 내림차순으로 찾는다
        [Test]
        public void ToTopQuery_SeasonFilterAndRpOrder()
        {
            string query = RankFormat.ToTopQuery(1, 50, null, null);

            StringAssert.Contains("\"collectionId\":\"ranks\"", query);
            StringAssert.Contains("\"fieldPath\":\"season\"},\"op\":\"EQUAL\",\"value\":{\"integerValue\":\"1\"}", query);
            StringAssert.Contains("\"fieldPath\":\"rp\"},\"op\":\"GREATER_THAN\",\"value\":{\"integerValue\":\"0\"}", query);
            StringAssert.Contains("\"orderBy\":[{\"field\":{\"fieldPath\":\"rp\"},\"direction\":\"DESCENDING\"},{\"field\":{\"fieldPath\":\"__name__\"},\"direction\":\"DESCENDING\"}]", query);
            StringAssert.Contains("\"limit\":50", query);
        }

        // 이어 받을 때는 마지막 줄의 RP와 문서 이름 바로 다음부터 찾고, 처음에는 시작점이 없다
        [Test]
        public void ToTopQuery_After_StartsPastThatRow()
        {
            string query = RankFormat.ToTopQuery(1, 100, new RankEntry("u1", "", 512, 0, ""), "projects/p/ranks/1_u1");

            StringAssert.Contains("\"startAt\":{\"values\":[{\"integerValue\":\"512\"},{\"referenceValue\":\"projects/p/ranks/1_u1\"}],\"before\":false}", query);
            StringAssert.DoesNotContain("startAt", RankFormat.ToTopQuery(1, 100, null, null));
        }

        // 순위 세기는 내 RP보다 큰 줄만 센다
        [Test]
        public void ToCountQuery_CountsAboveRp()
        {
            string query = RankFormat.ToCountQuery(1, 512);

            StringAssert.Contains("\"op\":\"GREATER_THAN\",\"value\":{\"integerValue\":\"512\"}", query);
            StringAssert.Contains("\"aggregations\":[{\"alias\":\"above\",\"count\":{}}]", query);
        }

        // 검색 응답(document)과 문서 받기 응답(found)을 모두 읽는다
        [TestCase("document")]
        [TestCase("found")]
        public void ParseRanks_BothShapes_ReadsFields(string key)
        {
            List<RankEntry> entries = RankFormat.ParseRanks("[{\"" + key + "\":" + FIELDS + ",\"readTime\":\"t\"}]");

            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual("u1", entries[0].PlayerId);
            Assert.AreEqual("오리#1", entries[0].Nickname);
            Assert.AreEqual(512, entries[0].Rp);
            Assert.AreEqual(10, entries[0].BestTrophies);
            Assert.AreEqual("Orc", entries[0].Faction);
            Assert.AreEqual(ERankTier.Gold, entries[0].Tier);
        }

        // 결과가 없으면 빈 목록, 응답이 없거나 깨졌으면 null
        [Test]
        public void ParseRanks_EmptyAndBroken()
        {
            Assert.AreEqual(0, RankFormat.ParseRanks("[{\"readTime\":\"t\"}]").Count);
            Assert.AreEqual(0, RankFormat.ParseRanks("[{\"missing\":\"n\",\"readTime\":\"t\"}]").Count);
            Assert.IsNull(RankFormat.ParseRanks(null));
            Assert.IsNull(RankFormat.ParseRanks("not json"));
        }

        // 세기 응답을 읽고 실패면 -1
        [Test]
        public void ParseCount_ValueAndBroken()
        {
            Assert.AreEqual(3, RankFormat.ParseCount("[{\"result\":{\"aggregateFields\":{\"above\":{\"integerValue\":\"3\"}}},\"readTime\":\"t\"}]"));
            Assert.AreEqual(-1, RankFormat.ParseCount(null));
            Assert.AreEqual(-1, RankFormat.ParseCount("not json"));
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rank;

namespace Pvp.Tests
{
    // FirestoreFormat의 문서·검색 JSON 만들기와 응답 읽기 테스트
    public class FirestoreFormatTests
    {
        // 문서 JSON을 응답 모양으로 감싸 읽으면 같은 값이 나온다
        [Test]
        public void ToDocument_ParseBack_SameValues()
        {
            CastleEntry entry = new CastleEntry("abc", "닉", "0.1.0", 3, 4, 0.72f, "{\"name\":\"성 \\\"A\\\"\",\"parts\":[]}");

            List<CastleEntry> parsed = FirestoreFormat.ParseQuery("[{\"document\":" + FirestoreFormat.ToDocument(entry) + ",\"readTime\":\"t\"}]");

            Assert.AreEqual(1, parsed.Count);
            Assert.AreEqual("abc", parsed[0].PlayerId);
            Assert.AreEqual("닉", parsed[0].Nickname);
            Assert.AreEqual("0.1.0", parsed[0].Version);
            Assert.AreEqual(3, parsed[0].Round);
            Assert.AreEqual(4, parsed[0].Trophies);
            Assert.AreEqual(0.72f, parsed[0].Rand, 0.0001f);
            Assert.AreEqual(entry.Json, parsed[0].Json);
        }

        // 문서 JSON은 Firestore 형식(정수는 integerValue 문자열, rand는 doubleValue)으로 쓴다
        [Test]
        public void ToDocument_Entry_UsesFirestoreTypes()
        {
            string json = FirestoreFormat.ToDocument(new CastleEntry("abc", "닉", "0.1.0", 3, 4, 0.5f, "{}"));

            StringAssert.Contains("\"round\":{\"integerValue\":\"3\"}", json);
            StringAssert.Contains("\"trophies\":{\"integerValue\":\"4\"}", json);
            StringAssert.Contains("\"rand\":{\"doubleValue\":0.5}", json);
            StringAssert.Contains("\"playerId\":{\"stringValue\":\"abc\"}", json);
        }

        // 검색 JSON에 컬렉션·버전·판·트로피 목록·rand 시작값·줄 수가 들어간다
        [Test]
        public void ToQuery_Values_ContainsFilters()
        {
            string query = FirestoreFormat.ToQuery("0.1.0", 3, new[] { 1, 0, 2 }, 0.25f, 5);

            StringAssert.Contains("\"collectionId\":\"wagons\"", query);
            StringAssert.Contains("{\"stringValue\":\"0.1.0\"}", query);
            StringAssert.Contains("{\"integerValue\":\"3\"}", query);
            StringAssert.Contains("{\"doubleValue\":0.25}", query);
            StringAssert.Contains("\"GREATER_THAN_OR_EQUAL\"", query);
            StringAssert.Contains("\"limit\":5", query);
            StringAssert.Contains("\"fieldPath\":\"trophies\"},\"op\":\"IN\",\"value\":{\"arrayValue\":{\"values\":[{\"integerValue\":\"1\"},{\"integerValue\":\"0\"},{\"integerValue\":\"2\"}]}}", query);
        }

        // 버전에 따옴표가 있어도 JSON이 깨지지 않게 이스케이프한다
        [Test]
        public void ToQuery_QuoteInVersion_Escaped()
        {
            StringAssert.Contains("{\"stringValue\":\"a\\\"b\"}", FirestoreFormat.ToQuery("a\"b", 1, new[] { 0 }, 0f, 5));
        }

        // 닉네임이 없는 옛 문서는 닉네임을 빈 문자열로 읽는다
        [Test]
        public void ParseQuery_NoNickname_Empty()
        {
            string document = "{\"fields\":{\"playerId\":{\"stringValue\":\"abc\"},\"version\":{\"stringValue\":\"0.1.0\"},"
                + "\"round\":{\"integerValue\":\"1\"},\"trophies\":{\"integerValue\":\"0\"},\"rand\":{\"doubleValue\":0.5},\"json\":{\"stringValue\":\"{}\"}}}";

            List<CastleEntry> parsed = FirestoreFormat.ParseQuery("[{\"document\":" + document + "}]");

            Assert.AreEqual(1, parsed.Count);
            Assert.AreEqual("", parsed[0].Nickname);
        }

        // 결과가 없는 응답(readTime만 있음)은 빈 목록
        [Test]
        public void ParseQuery_NoDocument_Empty()
        {
            Assert.AreEqual(0, FirestoreFormat.ParseQuery("[{\"readTime\":\"2026-12-17T00:00:00Z\"}]").Count);
        }

        // JSON이 아닌 응답은 예외 없이 빈 목록
        [TestCase("")]
        [TestCase("not json")]
        [TestCase(null)]
        public void ParseQuery_Broken_Empty(string response)
        {
            Assert.AreEqual(0, FirestoreFormat.ParseQuery(response).Count);
        }

        // 이름표 문서는 키·번호(정수)·이름·주인을 담는다
        [Test]
        public void ToNicknameDocument_UsesFirestoreTypes()
        {
            string json = FirestoreFormat.ToNicknameDocument("abc", 3, "Abc", "uid1");

            StringAssert.Contains("\"key\":{\"stringValue\":\"abc\"}", json);
            StringAssert.Contains("\"tag\":{\"integerValue\":\"3\"}", json);
            StringAssert.Contains("\"name\":{\"stringValue\":\"Abc\"}", json);
            StringAssert.Contains("\"uid\":{\"stringValue\":\"uid1\"}", json);
        }

        // 번호 검색은 이름표 표에서 같은 키만, 번호 필드만 받는다
        [Test]
        public void ToTagQuery_FiltersKeyAndSelectsTag()
        {
            string json = FirestoreFormat.ToTagQuery("abc");

            StringAssert.Contains("\"collectionId\":\"nicknames\"", json);
            StringAssert.Contains("\"select\":{\"fields\":[{\"fieldPath\":\"tag\"}]}", json);
            StringAssert.Contains("\"fieldPath\":\"key\"},\"op\":\"EQUAL\",\"value\":{\"stringValue\":\"abc\"}", json);
        }

        // 번호 응답에서 번호들을 읽는다
        [Test]
        public void ParseTags_Documents_ReturnsTags()
        {
            string response = "[{\"document\":{\"fields\":{\"tag\":{\"integerValue\":\"1\"}}}},{\"document\":{\"fields\":{\"tag\":{\"integerValue\":\"3\"}}}}]";

            CollectionAssert.AreEqual(new[] { 1, 3 }, FirestoreFormat.ParseTags(response));
        }

        // 결과가 없으면(readTime만) 빈 목록
        [Test]
        public void ParseTags_NoDocument_Empty()
        {
            CollectionAssert.IsEmpty(FirestoreFormat.ParseTags("[{\"readTime\":\"t\"}]"));
        }

        // 응답이 없거나 깨졌으면 실패(null)
        [TestCase("")]
        [TestCase("not json")]
        [TestCase(null)]
        public void ParseTags_Broken_Null(string response)
        {
            Assert.IsNull(FirestoreFormat.ParseTags(response));
        }

        // 배치 문서 이름은 플레이어_버전_판_트로피
        [Test]
        public void CastleId_IncludesTrophies()
        {
            Assert.AreEqual("uid_0.1.0_5_3", FirestoreFormat.CastleId(new CastleEntry("uid", "", "0.1.0", 5, 3, 0.5f, "{}")));
        }

        // 한도 날짜는 한국 시간, 앞자리 0 없이 (UTC 15시는 한국 다음 날 0시)
        [Test]
        public void DayOf_UsesKoreanDate()
        {
            Assert.AreEqual("2026-1-5", FirestoreFormat.DayOf(new DateTime(2026, 1, 4, 15, 0, 0, DateTimeKind.Utc)));
            Assert.AreEqual("2026-1-4", FirestoreFormat.DayOf(new DateTime(2026, 1, 4, 14, 59, 0, DateTimeKind.Utc)));
        }

        // 플레이어 문서 쓰기는 모든 칸을 정수로 담고 last를 서버 시각으로 찍는다
        [Test]
        public void ToPlayerWrite_HasFieldsAndStampsTime()
        {
            string write = FirestoreFormat.ToPlayerWrite("n/players/uid", new PlayerState("2026-1-4", 7, 1, 3, 2));

            Assert.AreEqual("{\"update\":{\"name\":\"n/players/uid\",\"fields\":{\"day\":{\"stringValue\":\"2026-1-4\"},\"count\":{\"integerValue\":\"7\"},"
                + "\"season\":{\"integerValue\":\"1\"},\"wins\":{\"integerValue\":\"3\"},\"losses\":{\"integerValue\":\"2\"}}},"
                + "\"updateTransforms\":[{\"fieldPath\":\"last\",\"setToServerValue\":\"REQUEST_TIME\"}]}", write);
        }

        // 받은 플레이어 문서를 읽는다
        [Test]
        public void ParsePlayer_Found_ReadsFields()
        {
            PlayerState state = FirestoreFormat.ParsePlayer("[{\"found\":{\"name\":\"n\",\"fields\":{\"day\":{\"stringValue\":\"2026-1-4\"},\"count\":{\"integerValue\":\"7\"},"
                + "\"season\":{\"integerValue\":\"1\"},\"wins\":{\"integerValue\":\"3\"},\"losses\":{\"integerValue\":\"2\"}}},\"readTime\":\"t\"}]");

            Assert.IsTrue(state.IsSame(new PlayerState("2026-1-4", 7, 1, 3, 2)));
        }

        // 아직 없는 문서(missing)는 빈 상태, 응답이 없거나 깨졌으면 null
        [Test]
        public void ParsePlayer_MissingAndBroken()
        {
            Assert.IsTrue(FirestoreFormat.ParsePlayer("[{\"missing\":\"n\",\"readTime\":\"t\"}]").IsSame(new PlayerState("", 0, 0, 0, 0)));
            Assert.IsNull(FirestoreFormat.ParsePlayer(null));
            Assert.IsNull(FirestoreFormat.ParsePlayer("not json"));
        }

        // 이름표 주인을 읽고, 이름표가 없으면 빈 문자열, 실패면 null
        [Test]
        public void ParseNicknameOwner_FoundMissingBroken()
        {
            Assert.AreEqual("uid1", FirestoreFormat.ParseNicknameOwner("[{\"found\":{\"fields\":{\"uid\":{\"stringValue\":\"uid1\"}}}}]"));
            Assert.AreEqual("", FirestoreFormat.ParseNicknameOwner("[{\"missing\":\"n\"}]"));
            Assert.IsNull(FirestoreFormat.ParseNicknameOwner(null));
        }

        // 티어를 알면 문서에 담고 다시 읽으며, 모르면 칸을 만들지 않는다
        [Test]
        public void ToDocument_Tier_RoundTripOrOmitted()
        {
            string known = FirestoreFormat.ToDocument(new CastleEntry("abc", "닉", "0.1.0", 3, 4, 0.5f, "{}", ERankTier.Gold));
            string unknown = FirestoreFormat.ToDocument(new CastleEntry("abc", "닉", "0.1.0", 3, 4, 0.5f, "{}"));

            StringAssert.EndsWith(",\"tier\":{\"integerValue\":\"2\"}}}", known);
            StringAssert.DoesNotContain("tier", unknown);
            Assert.AreEqual(ERankTier.Gold, FirestoreFormat.ParseQuery("[{\"document\":" + known + "}]")[0].Tier);
            Assert.IsNull(FirestoreFormat.ParseQuery("[{\"document\":" + unknown + "}]")[0].Tier);
        }

        // 티어를 주면 같은 티어만 찾고, 안 주면 티어 조건이 없다
        [Test]
        public void ToQuery_Tier_AddsFilterOnlyWhenGiven()
        {
            StringAssert.Contains("\"fieldPath\":\"tier\"},\"op\":\"EQUAL\",\"value\":{\"integerValue\":\"5\"}", FirestoreFormat.ToQuery("0.1.0", 3, new[] { 1 }, 0f, 5, ERankTier.Master));
            StringAssert.DoesNotContain("tier", FirestoreFormat.ToQuery("0.1.0", 3, new[] { 1 }, 0f, 5));
        }

        // 배치 쓰기는 이름과 배치 필드를 함께 담는다
        [Test]
        public void ToCastleWrite_HasNameAndFields()
        {
            string write = FirestoreFormat.ToCastleWrite("n/wagons/x", new CastleEntry("uid", "닉#1", "0.1.0", 5, 3, 0.5f, "{}"));

            StringAssert.StartsWith("{\"update\":{\"name\":\"n/wagons/x\",\"fields\":{", write);
            StringAssert.Contains("\"trophies\":{\"integerValue\":\"3\"}", write);
            StringAssert.EndsWith("}}}", write);
        }

        // 묶음 요청은 쓰기들을 writes 배열에 담는다
        [Test]
        public void ToCommit_WrapsWrites()
        {
            Assert.AreEqual("{\"writes\":[{\"a\":1},{\"b\":2}]}", FirestoreFormat.ToCommit("{\"a\":1}", "{\"b\":2}"));
        }

        // 대결 기록 검색은 time 이상, time 오름차순, 비우면 1970년부터
        [Test]
        public void ToDuelQuery_TimeFilterAndOrder()
        {
            string query = FirestoreFormat.ToDuelQuery("", 300);

            StringAssert.Contains("\"collectionId\":\"duels\"", query);
            StringAssert.Contains("{\"timestampValue\":\"1970-01-01T00:00:00Z\"}", query);
            StringAssert.Contains("\"op\":\"GREATER_THAN_OR_EQUAL\"", query);
            StringAssert.Contains("\"orderBy\":[{\"field\":{\"fieldPath\":\"time\"},\"direction\":\"ASCENDING\"}]", query);
            StringAssert.Contains("\"limit\":300", query);
        }

        // 대결 기록 응답을 읽는다 (빈 배열·문서 이름 포함)
        [Test]
        public void ParseDuels_ReadsFields()
        {
            string response = "[{\"document\":{\"name\":\"projects/p/databases/(default)/documents/duels/abc\",\"fields\":{"
                + "\"playerId\":{\"stringValue\":\"u1\"},\"opponentId\":{\"stringValue\":\"u2\"},\"version\":{\"stringValue\":\"0.1.0\"},"
                + "\"round\":{\"integerValue\":\"3\"},\"trophies\":{\"integerValue\":\"2\"},\"hearts\":{\"integerValue\":\"4\"},"
                + "\"faction\":{\"stringValue\":\"Human\"},\"enemyFaction\":{\"stringValue\":\"Orc\"},"
                + "\"pieces\":{\"arrayValue\":{\"values\":[{\"stringValue\":\"a\"},{\"stringValue\":\"b\"}]}},"
                + "\"enemyPieces\":{\"arrayValue\":{}},"
                + "\"damage\":{\"arrayValue\":{\"values\":[{\"doubleValue\":1.5},{\"doubleValue\":2}]}},"
                + "\"won\":{\"booleanValue\":true},\"seconds\":{\"doubleValue\":12.5},\"time\":{\"timestampValue\":\"2026-12-19T11:22:36.436Z\"}}},"
                + "\"readTime\":\"2026-12-19T11:26:03Z\"}]";

            List<DuelRow> rows = FirestoreFormat.ParseDuels(response);

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("abc", rows[0].Id);
            Assert.AreEqual(3, rows[0].Round);
            Assert.AreEqual(4, rows[0].Hearts);
            CollectionAssert.AreEqual(new[] { "a", "b" }, rows[0].Pieces);
            Assert.AreEqual(0, rows[0].EnemyPieces.Count);
            CollectionAssert.AreEqual(new[] { 1.5d, 2d }, rows[0].Damage);
            Assert.IsTrue(rows[0].Won);
            Assert.AreEqual("2026-12-19T11:22:36.436Z", rows[0].Time);
        }

        // 결과가 없으면 빈 목록, 응답이 없거나 깨졌으면 null
        [Test]
        public void ParseDuels_EmptyAndBroken()
        {
            Assert.AreEqual(0, FirestoreFormat.ParseDuels("[{\"readTime\":\"2026-12-19T11:26:03Z\"}]").Count);
            Assert.IsNull(FirestoreFormat.ParseDuels(null));
            Assert.IsNull(FirestoreFormat.ParseDuels("not json"));
        }
    }
}

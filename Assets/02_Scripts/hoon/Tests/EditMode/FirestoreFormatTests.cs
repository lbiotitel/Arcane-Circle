using System.Collections.Generic;
using NUnit.Framework;

namespace Pvp.Tests
{
    // FirestoreFormat의 문서·검색 JSON 만들기와 응답 읽기 테스트
    public class FirestoreFormatTests
    {
        // 문서 JSON을 응답 모양으로 감싸 읽으면 같은 값이 나온다
        [Test]
        public void ToDocument_ParseBack_SameValues()
        {
            WagonEntry entry = new WagonEntry("abc", "닉", "0.1.0", 3, 4, 0.72f, "{\"name\":\"성 \\\"A\\\"\",\"parts\":[]}");

            List<WagonEntry> parsed = FirestoreFormat.ParseQuery("[{\"document\":" + FirestoreFormat.ToDocument(entry) + ",\"readTime\":\"t\"}]");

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
            string json = FirestoreFormat.ToDocument(new WagonEntry("abc", "닉", "0.1.0", 3, 4, 0.5f, "{}"));

            StringAssert.Contains("\"round\":{\"integerValue\":\"3\"}", json);
            StringAssert.Contains("\"trophies\":{\"integerValue\":\"4\"}", json);
            StringAssert.Contains("\"rand\":{\"doubleValue\":0.5}", json);
            StringAssert.Contains("\"playerId\":{\"stringValue\":\"abc\"}", json);
        }

        // 검색 JSON에 컬렉션·버전·판·rand 시작값·줄 수가 들어간다
        [Test]
        public void ToQuery_Values_ContainsFilters()
        {
            string query = FirestoreFormat.ToQuery("0.1.0", 3, 0.25f, 5);

            StringAssert.Contains("\"collectionId\":\"wagons\"", query);
            StringAssert.Contains("{\"stringValue\":\"0.1.0\"}", query);
            StringAssert.Contains("{\"integerValue\":\"3\"}", query);
            StringAssert.Contains("{\"doubleValue\":0.25}", query);
            StringAssert.Contains("\"GREATER_THAN_OR_EQUAL\"", query);
            StringAssert.Contains("\"limit\":5", query);
        }

        // 버전에 따옴표가 있어도 JSON이 깨지지 않게 이스케이프한다
        [Test]
        public void ToQuery_QuoteInVersion_Escaped()
        {
            StringAssert.Contains("{\"stringValue\":\"a\\\"b\"}", FirestoreFormat.ToQuery("a\"b", 1, 0f, 5));
        }

        // 닉네임이 없는 옛 문서는 닉네임을 빈 문자열로 읽는다
        [Test]
        public void ParseQuery_NoNickname_Empty()
        {
            string document = "{\"fields\":{\"playerId\":{\"stringValue\":\"abc\"},\"version\":{\"stringValue\":\"0.1.0\"},"
                + "\"round\":{\"integerValue\":\"1\"},\"trophies\":{\"integerValue\":\"0\"},\"rand\":{\"doubleValue\":0.5},\"json\":{\"stringValue\":\"{}\"}}}";

            List<WagonEntry> parsed = FirestoreFormat.ParseQuery("[{\"document\":" + document + "}]");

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
    }
}

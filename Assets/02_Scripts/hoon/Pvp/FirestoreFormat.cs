using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Pvp
{
    // 배치 한 줄과 Firestore REST JSON 사이를 바꾼다
    public static class FirestoreFormat
    {
        public const string COLLECTION = "wagons";   // 배치를 쌓는 표 이름

        /// <summary>배치 한 줄을 Firestore 문서 JSON으로 바꾼다.</summary>
        /// <param name="entry">배치 한 줄</param>
        /// <returns>문서 JSON</returns>
        public static string ToDocument(WagonEntry entry)
        {
            Document document = new Document
            {
                fields = new Fields
                {
                    playerId = new StringField { stringValue = entry.PlayerId },
                    nickname = new StringField { stringValue = entry.Nickname },
                    version = new StringField { stringValue = entry.Version },
                    round = Integer(entry.Round),
                    trophies = Integer(entry.Trophies),
                    rand = new DoubleField { doubleValue = entry.Rand },
                    json = new StringField { stringValue = entry.Json }
                }
            };
            return JsonUtility.ToJson(document);
        }

        /// <summary>버전·판이 같고 rand가 from 이상인 줄을 rand 순으로 찾는 검색 JSON을 만든다.</summary>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="from">rand 시작값</param>
        /// <param name="limit">최대 줄 수</param>
        /// <returns>runQuery 요청 JSON</returns>
        public static string ToQuery(string version, int round, float from, int limit)
        {
            string filters = string.Join(",",
                Filter("version", "EQUAL", JsonUtility.ToJson(new StringField { stringValue = version })),
                Filter("round", "EQUAL", JsonUtility.ToJson(Integer(round))),
                Filter("rand", "GREATER_THAN_OR_EQUAL", JsonUtility.ToJson(new DoubleField { doubleValue = from })));
            return "{\"structuredQuery\":{"
                + "\"from\":[{\"collectionId\":\"" + COLLECTION + "\"}],"
                + "\"where\":{\"compositeFilter\":{\"op\":\"AND\",\"filters\":[" + filters + "]}},"
                + "\"orderBy\":[{\"field\":{\"fieldPath\":\"rand\"},\"direction\":\"ASCENDING\"}],"
                + "\"limit\":" + limit.ToString(CultureInfo.InvariantCulture)
                + "}}";
        }

        /// <summary>runQuery 응답에서 배치 줄들을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>배치 줄 목록, 읽을 수 없으면 빈 목록</returns>
        public static List<WagonEntry> ParseQuery(string response)
        {
            List<WagonEntry> entries = new List<WagonEntry>();
            if (string.IsNullOrEmpty(response))
            {
                return entries;
            }

            QueryResponse parsed;
            try
            {
                // JsonUtility는 맨 바깥 배열을 못 읽어서 객체로 감싼다
                parsed = JsonUtility.FromJson<QueryResponse>("{\"items\":" + response + "}");
            }
            catch (ArgumentException)
            {
                return entries;
            }

            foreach (QueryItem item in parsed.items)
            {
                Fields fields = item.document.fields;
                if (fields == null)
                {
                    continue;   // 결과가 없으면 readTime만 와서 fields가 비어 있다
                }
                if (!int.TryParse(fields.round.integerValue, out int round) || !int.TryParse(fields.trophies.integerValue, out int trophies))
                {
                    continue;
                }
                entries.Add(new WagonEntry(fields.playerId.stringValue, fields.nickname?.stringValue, fields.version.stringValue, round, trophies, (float)fields.rand.doubleValue, fields.json.stringValue));
            }
            return entries;
        }

        /// <summary>정수를 Firestore 정수 값(문자열)으로 만든다.</summary>
        /// <param name="value">정수</param>
        /// <returns>정수 값</returns>
        private static IntegerField Integer(int value)
        {
            return new IntegerField { integerValue = value.ToString(CultureInfo.InvariantCulture) };
        }

        /// <summary>필드 조건 하나의 JSON을 만든다.</summary>
        /// <param name="field">필드 이름</param>
        /// <param name="op">비교 연산</param>
        /// <param name="valueJson">비교할 값 JSON</param>
        /// <returns>fieldFilter JSON</returns>
        private static string Filter(string field, string op, string valueJson)
        {
            return "{\"fieldFilter\":{\"field\":{\"fieldPath\":\"" + field + "\"},\"op\":\"" + op + "\",\"value\":" + valueJson + "}}";
        }

        // 아래는 JsonUtility용 Firestore JSON 모양, 필드 이름이 JSON 키와 같아야 해서 public 소문자로 둔다
        [Serializable]
        private class StringField
        {
            public string stringValue;
        }

        [Serializable]
        private class IntegerField
        {
            public string integerValue;
        }

        [Serializable]
        private class DoubleField
        {
            public double doubleValue;
        }

        [Serializable]
        private class Fields
        {
            public StringField playerId;
            public StringField nickname;
            public StringField version;
            public IntegerField round;
            public IntegerField trophies;
            public DoubleField rand;
            public StringField json;
        }

        [Serializable]
        private class Document
        {
            public Fields fields;
        }

        [Serializable]
        private class QueryItem
        {
            public Document document;
        }

        [Serializable]
        private class QueryResponse
        {
            public QueryItem[] items;
        }
    }
}

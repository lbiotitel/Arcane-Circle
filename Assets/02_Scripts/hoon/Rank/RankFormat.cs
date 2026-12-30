using System;
using System.Collections.Generic;
using Pvp;
using UnityEngine;

namespace Rank
{
    // 순위 문서와 Firestore REST JSON 사이를 바꾼다
    public static class RankFormat
    {
        public const string COLLECTION = "ranks";   // 순위 표, 문서 이름이 시즌_플레이어

        /// <summary>순위 문서 이름을 만든다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="playerId">플레이어 아이디</param>
        /// <returns>시즌_플레이어</returns>
        public static string RankId(int season, string playerId)
        {
            return $"{season}_{playerId}";
        }

        /// <summary>순위 문서를 통째로 쓰는 쓰기 JSON을 만든다 (time은 서버 시각).</summary>
        /// <param name="name">문서 전체 이름</param>
        /// <param name="season">시즌</param>
        /// <param name="entry">순위표 한 줄</param>
        /// <returns>쓰기 JSON</returns>
        public static string ToRankWrite(string name, int season, RankEntry entry)
        {
            return "{\"update\":{\"name\":" + FirestoreFormat.Quote(name) + ",\"fields\":{"
                + "\"playerId\":" + FirestoreFormat.StringJson(entry.PlayerId)
                + ",\"nickname\":" + FirestoreFormat.StringJson(entry.Nickname)
                + ",\"season\":" + FirestoreFormat.IntegerJson(season)
                + ",\"rp\":" + FirestoreFormat.IntegerJson(entry.Rp)
                + ",\"bestTrophies\":" + FirestoreFormat.IntegerJson(entry.BestTrophies)
                + ",\"faction\":" + FirestoreFormat.StringJson(entry.Faction)
                + "}},\"updateTransforms\":[{\"fieldPath\":\"time\",\"setToServerValue\":\"REQUEST_TIME\"}]}";
        }

        /// <summary>한 시즌에서 RP가 0보다 큰 줄을 높은 순으로 찾는 검색 JSON을 만든다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="limit">최대 줄 수</param>
        /// <param name="after">이 줄 다음부터 찾는다, 처음부터면 null</param>
        /// <param name="afterName">after의 문서 전체 이름 (RP가 같은 줄끼리는 문서 이름 순서다)</param>
        /// <returns>runQuery 요청 JSON</returns>
        public static string ToTopQuery(int season, int limit, RankEntry after, string afterName)
        {
            string start = after == null ? "" : ",\"startAt\":{\"values\":[" + FirestoreFormat.IntegerJson(after.Rp) + ",{\"referenceValue\":" + FirestoreFormat.Quote(afterName) + "}],\"before\":false}";
            return "{\"structuredQuery\":{" + Above(season, 0) + start + ",\"limit\":" + limit + "}}";
        }

        /// <summary>한 시즌에서 RP가 더 높은 줄 수를 세는 JSON을 만든다.</summary>
        /// <param name="season">시즌</param>
        /// <param name="rp">기준 RP</param>
        /// <returns>runAggregationQuery 요청 JSON</returns>
        public static string ToCountQuery(int season, int rp)
        {
            return "{\"structuredAggregationQuery\":{\"structuredQuery\":{" + Above(season, rp) + "},"
                + "\"aggregations\":[{\"alias\":\"above\",\"count\":{}}]}}";
        }

        /// <summary>검색(runQuery) 응답에서 순위표 줄들을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>순위표 줄 목록, 응답이 없거나 깨졌으면 null</returns>
        public static List<RankEntry> ParseRanks(string response)
        {
            RankItem[] items = Parse<RankResponse>(response)?.items;
            if (items == null)
            {
                return null;
            }
            List<RankEntry> entries = new List<RankEntry>();
            foreach (RankItem item in items)
            {
                RankFields fields = item.document?.fields;
                if (string.IsNullOrEmpty(fields?.playerId?.stringValue))
                {
                    fields = item.found?.fields;   // 문서 받기(batchGet)는 document 대신 found에 온다
                }
                if (string.IsNullOrEmpty(fields?.playerId?.stringValue))
                {
                    continue;   // 결과가 없으면 readTime만 온다
                }
                int.TryParse(fields.rp?.integerValue, out int rp);
                int.TryParse(fields.bestTrophies?.integerValue, out int best);
                entries.Add(new RankEntry(fields.playerId.stringValue, fields.nickname?.stringValue, rp, best, fields.faction?.stringValue));
            }
            return entries;
        }

        /// <summary>세기 응답에서 줄 수를 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>줄 수, 응답이 없거나 깨졌으면 -1</returns>
        public static int ParseCount(string response)
        {
            CountItem[] items = Parse<CountResponse>(response)?.items;
            string value = items != null && items.Length > 0 ? items[0].result?.aggregateFields?.above?.integerValue : null;
            return int.TryParse(value, out int count) ? count : -1;
        }

        /// <summary>시즌이 같고 RP가 기준보다 큰 줄을 높은 순으로 찾는 조건을 만든다 (찾기와 세기가 같은 색인을 쓴다).</summary>
        /// <param name="season">시즌</param>
        /// <param name="rp">기준 RP</param>
        /// <returns>from·where·orderBy JSON 조각</returns>
        private static string Above(int season, int rp)
        {
            return "\"from\":[{\"collectionId\":\"" + COLLECTION + "\"}],"
                + "\"where\":{\"compositeFilter\":{\"op\":\"AND\",\"filters\":["
                + FirestoreFormat.Filter("season", "EQUAL", FirestoreFormat.IntegerJson(season)) + ","
                + FirestoreFormat.Filter("rp", "GREATER_THAN", FirestoreFormat.IntegerJson(rp)) + "]}},"
                + "\"orderBy\":[{\"field\":{\"fieldPath\":\"rp\"},\"direction\":\"DESCENDING\"},{\"field\":{\"fieldPath\":\"__name__\"},\"direction\":\"DESCENDING\"}]";
        }

        /// <summary>배열 응답을 객체로 감싸 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>읽은 객체, 없거나 깨졌으면 null</returns>
        private static T Parse<T>(string response) where T : class
        {
            if (string.IsNullOrEmpty(response))
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<T>("{\"items\":" + response + "}");
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        // 아래는 JsonUtility용 Firestore JSON 모양, 필드 이름이 JSON 키와 같아야 해서 public 소문자로 둔다
        [Serializable]
        private class Value
        {
            public string stringValue;
            public string integerValue;
        }

        [Serializable]
        private class RankFields
        {
            public Value playerId;
            public Value nickname;
            public Value rp;
            public Value bestTrophies;
            public Value faction;
        }

        [Serializable]
        private class RankDocument
        {
            public RankFields fields;
        }

        [Serializable]
        private class RankItem
        {
            public RankDocument document;
            public RankDocument found;
        }

        [Serializable]
        private class RankResponse
        {
            public RankItem[] items;
        }

        [Serializable]
        private class CountFields
        {
            public Value above;
        }

        [Serializable]
        private class CountResult
        {
            public CountFields aggregateFields;
        }

        [Serializable]
        private class CountItem
        {
            public CountResult result;
        }

        [Serializable]
        private class CountResponse
        {
            public CountItem[] items;
        }
    }
}

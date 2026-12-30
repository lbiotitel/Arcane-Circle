using System;
using System.Collections.Generic;
using System.Globalization;
using Rank;
using UnityEngine;

namespace Pvp
{
    // 배치·대결 기록·이름표와 Firestore REST JSON 사이를 바꾼다 (쓰기는 플레이어 문서와 한 묶음)
    public static class FirestoreFormat
    {
        public const string COLLECTION = "wagons";   // 배치를 쌓는 표 이름
        public const string NICKNAME_COLLECTION = "nicknames";   // 이름#번호 이름표 표, 문서 이름이 키#번호
        public const string DUEL_COLLECTION = "duels";    // 대결 기록 표 (통계용, 계속 쌓인다)
        public const string PLAYER_COLLECTION = "players";   // 하루 쓰기 한도와 진행 중인 도전의 승·패, 문서 이름이 uid
        private const double KST_OFFSET_HOURS = 9d;       // 한도 날짜는 한국 시간 기준 (보안 규칙과 같게)
        private const string EPOCH = "1970-01-01T00:00:00Z";   // 대결 기록을 처음부터 받을 때의 시작 시각

        /// <summary>배치 문서 이름을 만든다 (판·트로피마다 하나, 같으면 덮어쓴다).</summary>
        /// <param name="entry">배치 한 줄</param>
        /// <returns>플레이어_버전_판_트로피</returns>
        public static string CastleId(CastleEntry entry)
        {
            return $"{entry.PlayerId}_{entry.Version}_{entry.Round}_{entry.Trophies}";
        }

        /// <summary>하루 한도를 세는 한국 날짜를 만든다.</summary>
        /// <param name="utcNow">지금 시각 (UTC)</param>
        /// <returns>년-월-일 (앞자리 0 없음, 보안 규칙과 같은 모양)</returns>
        public static string DayOf(DateTime utcNow)
        {
            DateTime kst = utcNow.AddHours(KST_OFFSET_HOURS);
            return $"{kst.Year}-{kst.Month}-{kst.Day}";
        }

        /// <summary>여러 쓰기를 한 묶음(commit) 요청 JSON으로 만든다.</summary>
        /// <param name="writes">쓰기 JSON들</param>
        /// <returns>commit 요청 JSON</returns>
        public static string ToCommit(params string[] writes)
        {
            return "{\"writes\":[" + string.Join(",", writes) + "]}";
        }

        /// <summary>배치 문서를 통째로 쓰는 쓰기 JSON을 만든다.</summary>
        /// <param name="name">문서 전체 이름 (projects/.../documents/castles/id)</param>
        /// <param name="entry">배치 한 줄</param>
        /// <returns>쓰기 JSON</returns>
        public static string ToCastleWrite(string name, CastleEntry entry)
        {
            return "{\"update\":{\"name\":" + Quote(name) + "," + ToDocument(entry).Substring(1) + "}";
        }

        /// <summary>대결 기록을 새 문서로 만드는 쓰기 JSON을 만든다 (time은 서버 시각).</summary>
        /// <param name="name">문서 전체 이름</param>
        /// <param name="record">대결 기록</param>
        /// <param name="uid">내 아이디</param>
        /// <param name="opponentId">상대 아이디, 미리 만든 배치면 빈 문자열</param>
        /// <param name="version">게임 버전</param>
        /// <returns>쓰기 JSON</returns>
        public static string ToDuelWrite(string name, DuelRecord record, string uid, string opponentId, string version)
        {
            DuelFields fields = new DuelFields
            {
                playerId = new StringField { stringValue = uid },
                opponentId = new StringField { stringValue = opponentId ?? "" },
                version = new StringField { stringValue = version },
                round = Integer(record.Round),
                trophies = Integer(record.Trophies),
                hearts = Integer(record.Hearts),
                faction = new StringField { stringValue = record.Faction },
                enemyFaction = new StringField { stringValue = record.EnemyFaction },
                pieces = Strings(record.PieceIds),
                enemyPieces = Strings(record.EnemyPieceIds),
                damage = Doubles(record.Damage),
                won = new BoolField { booleanValue = record.Won },
                seconds = new DoubleField { doubleValue = record.Seconds }
            };
            return "{\"update\":{\"name\":" + Quote(name) + ",\"fields\":" + JsonUtility.ToJson(fields) + "},"
                + "\"currentDocument\":{\"exists\":false},"
                + "\"updateTransforms\":[{\"fieldPath\":\"time\",\"setToServerValue\":\"REQUEST_TIME\"}]}";
        }

        /// <summary>플레이어 문서를 통째로 쓰는 쓰기 JSON을 만든다 (last는 서버 시각).</summary>
        /// <param name="name">문서 전체 이름</param>
        /// <param name="state">쓸 상태</param>
        /// <returns>쓰기 JSON</returns>
        public static string ToPlayerWrite(string name, PlayerState state)
        {
            return "{\"update\":{\"name\":" + Quote(name) + ",\"fields\":{"
                + "\"day\":" + StringJson(state.Day)
                + ",\"count\":" + IntegerJson(state.Count)
                + ",\"season\":" + IntegerJson(state.Season)
                + ",\"wins\":" + IntegerJson(state.Wins)
                + ",\"losses\":" + IntegerJson(state.Losses)
                + "}},\"updateTransforms\":[{\"fieldPath\":\"last\",\"setToServerValue\":\"REQUEST_TIME\"}]}";
        }

        /// <summary>문서 하나를 이름으로 받는 요청 JSON을 만든다 (없는 문서도 실패가 아니라 missing으로 온다).</summary>
        /// <param name="name">문서 전체 이름</param>
        /// <returns>batchGet 요청 JSON</returns>
        public static string ToGet(string name)
        {
            return "{\"documents\":[" + Quote(name) + "]}";
        }

        /// <summary>문서 받기 응답에서 플레이어 문서를 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>플레이어 문서(아직 없으면 빈 상태), 응답이 없거나 깨졌으면 null</returns>
        public static PlayerState ParsePlayer(string response)
        {
            FoundItem[] items = ParseFound(response);
            if (items == null)
            {
                return null;
            }
            FoundFields fields = items.Length > 0 ? items[0].found?.fields : null;
            int.TryParse(fields?.count?.integerValue, out int count);
            int.TryParse(fields?.season?.integerValue, out int season);
            int.TryParse(fields?.wins?.integerValue, out int wins);
            int.TryParse(fields?.losses?.integerValue, out int losses);
            return new PlayerState(fields?.day?.stringValue ?? "", count, season, wins, losses);
        }

        /// <summary>문서 받기 응답에서 이름표의 주인을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>주인 아이디(이름표가 없으면 빈 문자열), 응답이 없거나 깨졌으면 null</returns>
        public static string ParseNicknameOwner(string response)
        {
            FoundItem[] items = ParseFound(response);
            return items == null ? null : items.Length > 0 ? items[0].found?.fields?.uid?.stringValue ?? "" : "";
        }

        /// <summary>문서 받기(batchGet) 응답을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>받은 문서들, 응답이 없거나 깨졌으면 null</returns>
        private static FoundItem[] ParseFound(string response)
        {
            if (string.IsNullOrEmpty(response))
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<FoundResponse>("{\"items\":" + response + "}").items;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>배치 한 줄을 Firestore 문서 JSON으로 바꾼다.</summary>
        /// <param name="entry">배치 한 줄</param>
        /// <returns>문서 JSON</returns>
        public static string ToDocument(CastleEntry entry)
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
            string json = JsonUtility.ToJson(document);
            return entry.Tier == null ? json : json.Substring(0, json.Length - 2) + ",\"tier\":" + IntegerJson((int)entry.Tier.Value) + "}}";   // 모르는 티어는 칸을 만들지 않는다
        }

        /// <summary>버전·판(과 티어)이 같고 트로피가 목록 안이며 rand가 from 이상인 줄을 rand 순으로 찾는 검색 JSON을 만든다.</summary>
        /// <param name="version">게임 버전</param>
        /// <param name="round">판 번호</param>
        /// <param name="trophies">찾을 트로피 값들</param>
        /// <param name="from">rand 시작값</param>
        /// <param name="limit">최대 줄 수</param>
        /// <param name="tier">찾을 티어, 모두면 null</param>
        /// <returns>runQuery 요청 JSON</returns>
        public static string ToQuery(string version, int round, IReadOnlyList<int> trophies, float from, int limit, ERankTier? tier = null)
        {
            List<string> values = new List<string>();
            foreach (int trophy in trophies)
            {
                values.Add(JsonUtility.ToJson(Integer(trophy)));
            }
            string filters = string.Join(",",
                Filter("version", "EQUAL", JsonUtility.ToJson(new StringField { stringValue = version })),
                Filter("round", "EQUAL", JsonUtility.ToJson(Integer(round))),
                Filter("trophies", "IN", "{\"arrayValue\":{\"values\":[" + string.Join(",", values) + "]}}"),
                Filter("rand", "GREATER_THAN_OR_EQUAL", JsonUtility.ToJson(new DoubleField { doubleValue = from })));
            if (tier != null)
            {
                filters += "," + Filter("tier", "EQUAL", IntegerJson((int)tier.Value));
            }
            return "{\"structuredQuery\":{"
                + "\"from\":[{\"collectionId\":\"" + COLLECTION + "\"}],"
                + "\"where\":{\"compositeFilter\":{\"op\":\"AND\",\"filters\":[" + filters + "]}},"
                + "\"orderBy\":[{\"field\":{\"fieldPath\":\"rand\"},\"direction\":\"ASCENDING\"}],"
                + "\"limit\":" + limit.ToString(CultureInfo.InvariantCulture)
                + "}}";
        }

        /// <summary>time이 after 이상인 대결 기록을 time 순으로 찾는 검색 JSON을 만든다.</summary>
        /// <param name="after">시작 서버 시각 (RFC 3339), 비우면 처음부터</param>
        /// <param name="limit">최대 줄 수</param>
        /// <returns>runQuery 요청 JSON</returns>
        public static string ToDuelQuery(string after, int limit)
        {
            string from = string.IsNullOrEmpty(after) ? EPOCH : after;
            return "{\"structuredQuery\":{"
                + "\"from\":[{\"collectionId\":\"" + DUEL_COLLECTION + "\"}],"
                + "\"where\":" + Filter("time", "GREATER_THAN_OR_EQUAL", "{\"timestampValue\":" + Quote(from) + "}") + ","
                + "\"orderBy\":[{\"field\":{\"fieldPath\":\"time\"},\"direction\":\"ASCENDING\"}],"
                + "\"limit\":" + limit.ToString(CultureInfo.InvariantCulture)
                + "}}";
        }

        /// <summary>runQuery 응답에서 대결 기록들을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>대결 기록 목록, 응답이 없거나 깨졌으면 null</returns>
        public static List<DuelRow> ParseDuels(string response)
        {
            if (string.IsNullOrEmpty(response))
            {
                return null;
            }
            DuelResponse parsed;
            try
            {
                parsed = JsonUtility.FromJson<DuelResponse>("{\"items\":" + response + "}");
            }
            catch (ArgumentException)
            {
                return null;
            }
            List<DuelRow> rows = new List<DuelRow>();
            foreach (DuelItem item in parsed.items)
            {
                DuelReadFields fields = item.document?.fields;
                if (fields == null || fields.playerId == null || fields.time == null)
                {
                    continue;   // 결과가 없으면 readTime만 온다
                }
                int.TryParse(fields.round?.integerValue, out int round);
                int.TryParse(fields.trophies?.integerValue, out int trophies);
                int.TryParse(fields.hearts?.integerValue, out int hearts);
                string name = item.document.name ?? "";
                rows.Add(new DuelRow(name.Substring(name.LastIndexOf('/') + 1), fields.playerId.stringValue, fields.opponentId?.stringValue ?? "", fields.version?.stringValue ?? "",
                    round, trophies, hearts, fields.faction?.stringValue ?? "", fields.enemyFaction?.stringValue ?? "",
                    ReadStrings(fields.pieces), ReadStrings(fields.enemyPieces), ReadDoubles(fields.damage),
                    fields.won != null && fields.won.booleanValue, (float)(fields.seconds?.doubleValue ?? 0d), fields.time.timestampValue));
            }
            return rows;
        }

        /// <summary>runQuery 응답에서 배치 줄들을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>배치 줄 목록, 읽을 수 없으면 빈 목록</returns>
        public static List<CastleEntry> ParseQuery(string response)
        {
            List<CastleEntry> entries = new List<CastleEntry>();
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
                ReadFields fields = item.document.fields;
                if (fields == null)
                {
                    continue;   // 결과가 없으면 readTime만 와서 fields가 비어 있다
                }
                if (!int.TryParse(fields.round.integerValue, out int round) || !int.TryParse(fields.trophies.integerValue, out int trophies))
                {
                    continue;
                }
                entries.Add(new CastleEntry(fields.playerId.stringValue, fields.nickname?.stringValue, fields.version.stringValue, round, trophies, (float)fields.rand.doubleValue, fields.json.stringValue,
                    int.TryParse(fields.tier?.integerValue, out int tier) ? (ERankTier?)tier : null));
            }
            return entries;
        }

        /// <summary>이름표 문서 JSON을 만든다.</summary>
        /// <param name="key">소문자 등록 키</param>
        /// <param name="tag">번호</param>
        /// <param name="name">보여 줄 이름</param>
        /// <param name="uid">주인 플레이어 아이디</param>
        /// <returns>문서 JSON</returns>
        public static string ToNicknameDocument(string key, int tag, string name, string uid)
        {
            NicknameDocument document = new NicknameDocument
            {
                fields = new NicknameFields
                {
                    key = new StringField { stringValue = key },
                    tag = Integer(tag),
                    name = new StringField { stringValue = name },
                    uid = new StringField { stringValue = uid }
                }
            };
            return JsonUtility.ToJson(document);
        }

        /// <summary>같은 키의 이름표 번호만 받는 검색 JSON을 만든다.</summary>
        /// <param name="key">소문자 등록 키</param>
        /// <returns>runQuery 요청 JSON</returns>
        public static string ToTagQuery(string key)
        {
            return "{\"structuredQuery\":{"
                + "\"from\":[{\"collectionId\":\"" + NICKNAME_COLLECTION + "\"}],"
                + "\"select\":{\"fields\":[{\"fieldPath\":\"tag\"}]},"
                + "\"where\":" + Filter("key", "EQUAL", JsonUtility.ToJson(new StringField { stringValue = key }))
                + "}}";
        }

        /// <summary>번호 검색 응답에서 번호들을 읽는다.</summary>
        /// <param name="response">응답 JSON</param>
        /// <returns>번호 목록, 응답이 없거나 읽을 수 없으면 null</returns>
        public static List<int> ParseTags(string response)
        {
            if (string.IsNullOrEmpty(response))
            {
                return null;
            }
            TagResponse parsed;
            try
            {
                parsed = JsonUtility.FromJson<TagResponse>("{\"items\":" + response + "}");
            }
            catch (ArgumentException)
            {
                return null;
            }
            List<int> tags = new List<int>();
            foreach (TagItem item in parsed.items)
            {
                if (item.document.fields?.tag != null && int.TryParse(item.document.fields.tag.integerValue, out int tag))
                {
                    tags.Add(tag);
                }
            }
            return tags;
        }

        /// <summary>Firestore 글자 배열 값을 목록으로 읽는다.</summary>
        /// <param name="field">배열 값, 없으면 null</param>
        /// <returns>글자 목록 (빈 배열이면 빈 목록)</returns>
        private static List<string> ReadStrings(StringArrayField field)
        {
            List<string> items = new List<string>();
            if (field?.arrayValue?.values != null)
            {
                foreach (StringField value in field.arrayValue.values)
                {
                    items.Add(value.stringValue);
                }
            }
            return items;
        }

        /// <summary>Firestore 실수 배열 값을 목록으로 읽는다.</summary>
        /// <param name="field">배열 값, 없으면 null</param>
        /// <returns>실수 목록 (빈 배열이면 빈 목록)</returns>
        private static List<double> ReadDoubles(DoubleArrayField field)
        {
            List<double> items = new List<double>();
            if (field?.arrayValue?.values != null)
            {
                foreach (DoubleField value in field.arrayValue.values)
                {
                    items.Add(value.doubleValue);
                }
            }
            return items;
        }

        /// <summary>글자들을 Firestore 배열 값으로 만든다.</summary>
        /// <param name="items">글자들</param>
        /// <returns>배열 값</returns>
        private static StringArrayField Strings(List<string> items)
        {
            StringField[] values = new StringField[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                values[i] = new StringField { stringValue = items[i] };
            }
            return new StringArrayField { arrayValue = new StringArray { values = values } };
        }

        /// <summary>실수들을 Firestore 배열 값으로 만든다.</summary>
        /// <param name="items">실수들</param>
        /// <returns>배열 값</returns>
        private static DoubleArrayField Doubles(List<double> items)
        {
            DoubleField[] values = new DoubleField[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                values[i] = new DoubleField { doubleValue = items[i] };
            }
            return new DoubleArrayField { arrayValue = new DoubleArray { values = values } };
        }

        /// <summary>글자를 JSON 문자열(따옴표·이스케이프 포함)로 만든다.</summary>
        /// <param name="text">글자</param>
        /// <returns>JSON 문자열</returns>
        internal static string Quote(string text)
        {
            string json = JsonUtility.ToJson(new StringField { stringValue = text });   // {"stringValue":"..."}
            return json.Substring(15, json.Length - 16);
        }

        /// <summary>글자를 Firestore 글자 값 JSON으로 만든다.</summary>
        /// <param name="text">글자</param>
        /// <returns>값 JSON</returns>
        internal static string StringJson(string text)
        {
            return JsonUtility.ToJson(new StringField { stringValue = text });
        }

        /// <summary>정수를 Firestore 정수 값 JSON으로 만든다.</summary>
        /// <param name="value">정수</param>
        /// <returns>값 JSON</returns>
        internal static string IntegerJson(int value)
        {
            return JsonUtility.ToJson(Integer(value));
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
        internal static string Filter(string field, string op, string valueJson)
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
        private class ReadFields : Fields
        {
            public IntegerField tier;   // 옛 문서에는 없다
        }

        [Serializable]
        private class Document
        {
            public Fields fields;
        }

        [Serializable]
        private class ReadDocument
        {
            public ReadFields fields;
        }

        [Serializable]
        private class QueryItem
        {
            public ReadDocument document;
        }

        [Serializable]
        private class QueryResponse
        {
            public QueryItem[] items;
        }

        [Serializable]
        private class FoundFields
        {
            public StringField day;
            public IntegerField count;
            public IntegerField season;
            public IntegerField wins;
            public IntegerField losses;
            public StringField uid;
        }

        [Serializable]
        private class FoundDocument
        {
            public FoundFields fields;
        }

        [Serializable]
        private class FoundItem
        {
            public FoundDocument found;
        }

        [Serializable]
        private class FoundResponse
        {
            public FoundItem[] items;
        }

        [Serializable]
        private class BoolField
        {
            public bool booleanValue;
        }

        [Serializable]
        private class StringArray
        {
            public StringField[] values;
        }

        [Serializable]
        private class StringArrayField
        {
            public StringArray arrayValue;
        }

        [Serializable]
        private class DoubleArray
        {
            public DoubleField[] values;
        }

        [Serializable]
        private class DoubleArrayField
        {
            public DoubleArray arrayValue;
        }

        [Serializable]
        private class DuelFields
        {
            public StringField playerId;
            public StringField opponentId;
            public StringField version;
            public IntegerField round;
            public IntegerField trophies;
            public IntegerField hearts;
            public StringField faction;
            public StringField enemyFaction;
            public StringArrayField pieces;
            public StringArrayField enemyPieces;
            public DoubleArrayField damage;
            public BoolField won;
            public DoubleField seconds;
        }

        [Serializable]
        private class TimestampField
        {
            public string timestampValue;
        }

        [Serializable]
        private class DuelReadFields : DuelFields
        {
            public TimestampField time;
        }

        [Serializable]
        private class DuelDocument
        {
            public string name;
            public DuelReadFields fields;
        }

        [Serializable]
        private class DuelItem
        {
            public DuelDocument document;
        }

        [Serializable]
        private class DuelResponse
        {
            public DuelItem[] items;
        }

        [Serializable]
        private class NicknameFields
        {
            public StringField key;
            public IntegerField tag;
            public StringField name;
            public StringField uid;
        }

        [Serializable]
        private class NicknameDocument
        {
            public NicknameFields fields;
        }

        [Serializable]
        private class TagItem
        {
            public NicknameDocument document;
        }

        [Serializable]
        private class TagResponse
        {
            public TagItem[] items;
        }
    }
}

using System.Collections.Generic;

namespace Relics
{
    // 유물 디버그 콘솔 명령 (F1 콘솔), 얻기·지우기
    public static class RelicConsoleCommands
    {
        private static RelicCollection relics;

        /// <summary>유물 명령을 콘솔에 등록한다.</summary>
        /// <param name="console">biotite 디버그 콘솔</param>
        /// <param name="collection">다룰 유물 컬렉션</param>
        public static void Register(ConsoleSystem console, RelicCollection collection)
        {
            relics = collection;
            console.Register("Add Relic", "Add Relic <유물 id>", AddRelic, AllIds);
            console.Register("Add All Relics", "Add All Relics", AddAllRelics);
            console.Register("Remove Relic", "Remove Relic <유물 id>", RemoveRelic, OwnedIds);
            console.Register("Remove All Relics", "Remove All Relics", RemoveAllRelics);
        }

        /// <summary>id의 유물을 얻는다 (획득 연출·효과 포함).</summary>
        /// <param name="args">유물 id</param>
        /// <returns>결과 메시지</returns>
        private static string AddRelic(string[] args)
        {
            if (args.Length != 1)
            {
                return "사용법: Add Relic <유물 id>";
            }
            RelicData relic = relics.Find(args[0]);
            if (relic == null)
            {
                return $"없는 유물 id: {args[0]}";
            }
            return relics.Acquire(relic) ? $"{relic.DisplayName} 획득" : $"{relic.DisplayName}은(는) 이미 가지고 있음";
        }

        /// <summary>아직 없는 유물을 모두 얻는다.</summary>
        /// <param name="args">없음</param>
        /// <returns>결과 메시지</returns>
        private static string AddAllRelics(string[] args)
        {
            int count = 0;
            foreach (RelicData relic in relics.All)
            {
                if (relics.Acquire(relic))
                {
                    count++;
                }
            }
            return $"유물 {count}개 획득";
        }

        /// <summary>id의 유물을 지운다 (효과 해제·진열장에서 치움).</summary>
        /// <param name="args">유물 id</param>
        /// <returns>결과 메시지</returns>
        private static string RemoveRelic(string[] args)
        {
            if (args.Length != 1)
            {
                return "사용법: Remove Relic <유물 id>";
            }
            RelicData relic = relics.Find(args[0]);
            if (relic == null)
            {
                return $"없는 유물 id: {args[0]}";
            }
            return relics.Remove(relic) ? $"{relic.DisplayName} 지움" : $"{relic.DisplayName}은(는) 가지고 있지 않음";
        }

        /// <summary>가진 유물을 모두 지운다.</summary>
        /// <param name="args">없음</param>
        /// <returns>결과 메시지</returns>
        private static string RemoveAllRelics(string[] args)
        {
            List<RelicData> owned = new List<RelicData>(relics.Owned);
            foreach (RelicData relic in owned)
            {
                relics.Remove(relic);
            }
            return $"유물 {owned.Count}개 지움";
        }

        /// <summary>자동완성용 전체 유물 id.</summary>
        /// <returns>id 목록</returns>
        private static IEnumerable<string> AllIds()
        {
            foreach (RelicData relic in relics.All)
            {
                yield return relic.Id;
            }
        }

        /// <summary>자동완성용 가진 유물 id.</summary>
        /// <returns>id 목록</returns>
        private static IEnumerable<string> OwnedIds()
        {
            foreach (RelicData relic in relics.Owned)
            {
                yield return relic.Id;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace UISystem
{
    // 툴팁 글 속 키워드(행동력·둔화 등)를 아이콘으로 바꾸고, 글에 나온 아이콘의 설명을 쓴다
    public static class KeywordText
    {
        private const string ICON_FORMAT = "<sprite name=\"{0}\">";

        private static readonly (string icon, string name, string info, string[] words)[] keywords =
        {
            ("attack", "공격력", "한 번 맞힐 때 주는 피해", new[] { "공격력" }),
            ("damage", "피해", "공격으로 깎는 체력", new[] { "피해" }),
            ("speed", "공격 속도", "1초에 공격하는 횟수", new[] { "공격 속도" }),
            ("cooldown", "소환 간격", "막사가 부대를 부르는 간격", new[] { "소환 간격" }),
            ("range", "사거리", "이 거리 안의 적을 공격한다", new[] { "사거리" }),
            ("hp", "체력", "다 잃으면 기물이 부서진다", new[] { "최대 체력", "체력" }),
            ("energy", "행동력", "공격과 소환에 쓴다. 모자라면 찰 때까지 기다린다", new[] { "행동력" }),
            ("crit", "치명타", "확률로 더 큰 피해를 준다", new[] { "치명타", "크리티컬" }),
            ("shield", "보호막", "체력보다 먼저 깎이고 대결이 끝나면 사라진다", new[] { "보호막" }),
            ("thorns", "가시", "맞을 때마다 공격자에게 피해를 돌려준다", new[] { "가시" }),
            ("knockback", "넉백", "맞은 병사를 뒤로 밀어낸다", new[] { "넉백" }),
            ("burn", "화상", "시간이 지나며 피해를 입는다", new[] { "화상" }),
            ("slow", "둔화", "느려진다", new[] { "둔화" }),
            ("stun", "기절", "아무것도 하지 못한다", new[] { "기절" }),
            ("corrode", "부식", "받는 피해가 커진다", new[] { "부식" }),
        };

        private static readonly (string name, string info)[] actions =   // 아이콘 없이 글자 그대로 찾는 행동 낱말
        {
            ("즉시 발동", "기다리지 않고 바로 행동한다. 포탑은 바로 쏘고, 막사는 바로 부대를 내보낸다"),
            ("즉시 출전", "소환 간격을 기다리지 않고 바로 부대를 내보낸다"),
            ("매혹", "걸린 병사가 잠깐 자기편을 공격한다"),
        };

        private static readonly Regex wordPattern = BuildPattern();
        private static readonly Regex iconPattern = new Regex("<sprite name=\"(\\w+)\">");

        /// <summary>키워드 아이콘의 글 태그를 준다.</summary>
        /// <param name="icon">아이콘 이름</param>
        /// <returns>TMP 스프라이트 태그</returns>
        public static string Icon(string icon)
        {
            return string.Format(ICON_FORMAT, icon);
        }

        /// <summary>글 속 키워드를 뒤따르는 조사까지 아이콘으로 바꾼다.</summary>
        /// <param name="text">글</param>
        /// <returns>아이콘으로 바꾼 글</returns>
        public static string WithIcons(string text)
        {
            return wordPattern.Replace(text, match => Icon(FindIcon(match.Groups[1].Value)));
        }

        /// <summary>글에 나온 아이콘마다 이름과 설명을 한 줄씩 쓴다.</summary>
        /// <param name="text">아이콘 태그가 든 글</param>
        /// <param name="named">아이콘 옆에 이름이 적혀 있어 설명이 필요 없는 글</param>
        /// <param name="statuses">"화상: 초당 피해 40%"처럼 한 줄씩 쓴 상태이상 수치, 없으면 빈 글</param>
        /// <returns>설명 글, 아이콘이 없으면 빈 글</returns>
        public static string Explain(string text, string named, string statuses)
        {
            HashSet<string> shown = new HashSet<string>();
            foreach (Match match in iconPattern.Matches(text)) shown.Add(match.Groups[1].Value);
            foreach (Match match in iconPattern.Matches(named)) shown.Remove(match.Groups[1].Value);
            StringBuilder lines = new StringBuilder();
            foreach ((string icon, string name, string info, string[] _) in keywords)
            {
                if (!shown.Contains(icon)) continue;
                if (lines.Length > 0) lines.Append('\n');
                lines.Append($"{Icon(icon)} <color=#5CE0E6>{name}</color>  {info}{FindDetail(name, statuses)}");
            }
            foreach ((string name, string info) in actions)
            {
                if (!text.Contains(name)) continue;
                if (lines.Length > 0) lines.Append('\n');
                lines.Append($"<color=#5CE0E6>{name}</color>  {info}");
            }
            return lines.ToString();
        }

        /// <summary>그 상태이상의 수치를 찾아 괄호로 감싼다.</summary>
        /// <param name="name">상태이상 이름</param>
        /// <param name="statuses">한 줄씩 쓴 상태이상 수치</param>
        /// <returns>예: " (속도 -30%)", 없으면 빈 글</returns>
        private static string FindDetail(string name, string statuses)
        {
            string head = name + ": ";
            foreach (string line in statuses.Split('\n')) if (line.StartsWith(head, StringComparison.Ordinal)) return $" ({line.Substring(head.Length)})";
            return string.Empty;
        }

        /// <summary>낱말에 맞는 아이콘 이름을 찾는다.</summary>
        /// <param name="word">키워드 낱말</param>
        /// <returns>아이콘 이름</returns>
        private static string FindIcon(string word)
        {
            foreach ((string icon, string _, string _, string[] words) in keywords) if (Array.IndexOf(words, word) >= 0) return icon;
            return string.Empty;
        }

        /// <summary>모든 키워드 낱말과 뒤따르는 조사를 찾는 식을 만든다.</summary>
        /// <returns>낱말 찾기 식</returns>
        private static Regex BuildPattern()
        {
            List<string> all = new List<string>();
            foreach ((string _, string _, string _, string[] words) in keywords) all.AddRange(words);
            return new Regex($"({string.Join("|", all)})(?:[이가을를은는의에](?= ))?");
        }
    }
}

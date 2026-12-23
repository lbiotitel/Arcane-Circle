using System.Collections.Generic;
using NUnit.Framework;
using Pvp;
using PvpStats;
using Sim;
using UnityEngine;

namespace Pvp.Tests
{
    // 런 탭 집계(묶음별 클리어율, 버틴 비율, 판별 평균, 성향끼리 승률)와 성향 섞기 설정 테스트
    public class RunBalanceTests
    {
        // 묶음마다 런 수·클리어율·평균 트로피를 낸다
        [Test]
        public void ByGroup_ClearRateAndAverages()
        {
            List<RunRow> runs = new List<RunRow> { Run("a", "Orc", 12, 10, true), Run("b", "Orc", 7, 3, false), Run("c", "Elf", 5, 0, false) };

            List<RunGroupStat> groups = RunBalance.ByGroup(runs, run => run.Faction);

            Assert.AreEqual(2, groups.Count);
            RunGroupStat orc = groups.Find(group => group.Name == "Orc");
            Assert.AreEqual(2, orc.Runs);
            Assert.AreEqual(0.5f, orc.ClearRate, 1e-5f);
            Assert.AreEqual(6.5f, orc.AvgTrophies, 1e-5f);
        }

        // 버틴 비율: 탈락한 판부터 줄고, 클리어한 런은 끝까지 버틴다
        [Test]
        public void Survival_DropsAtEliminationRound()
        {
            List<RunRow> runs = new List<RunRow> { Run("a", "Orc", 3, 1, false), Run("b", "Orc", 5, 10, true) };

            List<Vector2> points = RunBalance.Survival(runs, 5);

            Assert.AreEqual(1f, points[1].y, 1e-5f);
            Assert.AreEqual(0.5f, points[2].y, 1e-5f);
            Assert.AreEqual(0.5f, points[4].y, 1e-5f);
        }

        // 판별 평균: 같은 판 기록의 골드·승률을 평균 낸다
        [Test]
        public void ByRound_Averages()
        {
            List<RoundRow> rounds = new List<RoundRow> { Round(1, 3d, 3d, true), Round(1, 5d, 4d, false), Round(2, 4d, 4d, true) };

            List<RoundEconomy> economy = RunBalance.ByRound(rounds);

            Assert.AreEqual(2, economy.Count);
            Assert.AreEqual(4d, economy[0].GoldStart, 1e-9);
            Assert.AreEqual(3.5d, economy[0].GoldSpent, 1e-9);
            Assert.AreEqual(0.5f, economy[0].WinRate, 1e-5f);
        }

        // 성향끼리 승률: 양쪽 봇의 성향을 런 기록에서 찾고, 미리 만든 배치와 붙은 대결은 뺀다
        [Test]
        public void HeadToHead_UsesBothStyles()
        {
            List<RunRow> runs = new List<RunRow> { Run("s1", "Orc", 5, 0, false, "Score"), Run("g1", "Orc", 5, 0, false, "Grade") };
            List<DuelRow> duels = new List<DuelRow> { Duel("s1", "g1", true), Duel("s1", "g1", false), Duel("s1", "g1", true), Duel("g1", "s1", false), Duel("s1", "", true) };

            List<StyleMatchup> pairs = RunBalance.HeadToHead(duels, runs);

            StyleMatchup score = pairs.Find(pair => pair.Style == "Score");
            Assert.AreEqual(3, score.Games);
            Assert.AreEqual(2f / 3f, score.WinRate, 1e-5f);
            Assert.AreEqual(1, pairs.Find(pair => pair.Style == "Grade").Games);
        }

        // 성향은 런마다 번갈아 바뀌고, 종족은 성향을 한 바퀴 돈 뒤 바뀐다
        [Test]
        public void StyleOf_AlternatesEachRun()
        {
            SimSettings settings = new SimSettings();
            settings.Factions.AddRange(new[] { RunSystem.EFaction.Orc, RunSystem.EFaction.Elf, RunSystem.EFaction.Human });
            settings.Styles.Clear();
            settings.Styles.AddRange(new[] { EBotStyle.Score, EBotStyle.Grade });
            settings.RunsPerFaction = 2;

            Assert.AreEqual(12, settings.TotalRuns);
            Assert.AreEqual(EBotStyle.Score, settings.StyleOf(0));
            Assert.AreEqual(EBotStyle.Grade, settings.StyleOf(1));
            Assert.AreEqual(RunSystem.EFaction.Orc, settings.FactionOf(1));
            Assert.AreEqual(RunSystem.EFaction.Elf, settings.FactionOf(2));
            Assert.AreEqual(RunSystem.EFaction.Orc, settings.FactionOf(6));
        }

        // 명령줄로 성향 여러 개를 넘기고 다시 읽는다
        [Test]
        public void SimArgs_StylesRoundTrip()
        {
            SimSettings settings = new SimSettings { OutputPath = "C:/sim/0.json" };
            settings.Factions.Add(RunSystem.EFaction.Orc);
            settings.Styles.Clear();
            settings.Styles.AddRange(new[] { EBotStyle.Score, EBotStyle.Grade });

            string[] args = SimArgs.ToArgs(settings).Replace("\"", "").Split(' ');

            Assert.IsTrue(SimArgs.TryParse(args, out SimSettings back));
            CollectionAssert.AreEqual(settings.Styles, back.Styles);
        }

        /// <summary>테스트용 런 기록을 만든다.</summary>
        /// <param name="player">봇 아이디</param>
        /// <param name="faction">종족</param>
        /// <param name="rounds">판 수</param>
        /// <param name="trophies">트로피</param>
        /// <param name="cleared">클리어했는지</param>
        /// <param name="style">봇 성향</param>
        /// <returns>런 기록</returns>
        private static RunRow Run(string player, string faction, int rounds, int trophies, bool cleared, string style = "Grade")
        {
            return new RunRow(player, "0.1.0", style, faction, rounds, trophies, cleared ? 2 : 0, cleared, Vector2Int.one, new List<Vector2Int>(), "{}", "");
        }

        /// <summary>테스트용 판 기록을 만든다.</summary>
        /// <param name="round">판</param>
        /// <param name="goldStart">시작 골드</param>
        /// <param name="spent">쓴 골드 (가격 1 기물을 그만큼 산 셈)</param>
        /// <param name="won">이겼는지</param>
        /// <returns>판 기록</returns>
        private static RoundRow Round(int round, double goldStart, double spent, bool won)
        {
            PrepLog log = new PrepLog(goldStart);
            for (int i = 0; i < (int)spent; i++)
            {
                log.Reroll();
            }
            RoundRow row = new RoundRow("bot", "Grade", "Orc", round, log, goldStart - spent, 3, 2, 10d);
            row.Finish(0, won, 0, 5);
            return row;
        }

        /// <summary>테스트용 대결 기록을 만든다.</summary>
        /// <param name="player">우리 봇</param>
        /// <param name="opponent">상대 봇, 미리 만든 배치면 ""</param>
        /// <param name="won">이겼는지</param>
        /// <returns>대결 기록</returns>
        private static DuelRow Duel(string player, string opponent, bool won)
        {
            return new DuelRow(System.Guid.NewGuid().ToString("N"), player, opponent, "0.1.0", 1, 0, 5, "Orc", "Orc", new List<string>(), new List<string>(), new List<double>(), won, 10f, "");
        }
    }
}

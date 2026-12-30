using System;
using UnityEngine;

namespace Pvp
{
    // 서버의 플레이어 문서: 오늘 쓴 횟수와 진행 중인 도전의 승·패 (보안 규칙이 이 값으로 한도와 RP를 검사한다)
    [Serializable]
    public class PlayerState
    {
        public const int MAX_LOSSES = RunSystem.RunRecord.MAX_HEARTS;
        public const int GOAL_WINS = RunSystem.RunRecord.GOAL_TROPHIES;

        [SerializeField] private string day;    // 마지막으로 쓴 한국 날짜
        [SerializeField] private int count;     // 그날 쓴 횟수
        [SerializeField] private int season;    // 진행 중인 도전의 시즌
        [SerializeField] private int wins;
        [SerializeField] private int losses;

        public string Day => day;
        public int Count => count;
        public int Season => season;
        public int Wins => wins;
        public int Losses => losses;

        public bool IsRunning => Wins + Losses > 0;   // 정산하지 않은 도전이 있는지
        public bool IsFinished => Wins >= GOAL_WINS || Losses >= MAX_LOSSES;

        /// <summary>문서 값으로 만든다.</summary>
        /// <param name="day">마지막으로 쓴 한국 날짜, 처음이면 빈 문자열</param>
        /// <param name="count">그날 쓴 횟수</param>
        /// <param name="season">도전의 시즌</param>
        /// <param name="wins">승</param>
        /// <param name="losses">패</param>
        public PlayerState(string day, int count, int season, int wins, int losses)
        {
            this.day = day;
            this.count = count;
            this.season = season;
            this.wins = wins;
            this.losses = losses;
        }

        /// <summary>쓰기 횟수만 하나 늘린 다음 상태를 만든다 (날짜가 바뀌었으면 1부터).</summary>
        /// <param name="day">오늘 한국 날짜</param>
        /// <returns>다음 상태</returns>
        public PlayerState Touch(string day)
        {
            return Next(day, Season, Wins, Losses);
        }

        /// <summary>대결 결과를 더한 다음 상태를 만든다 (비기면 승·패는 그대로).</summary>
        /// <param name="day">오늘 한국 날짜</param>
        /// <param name="season">지금 시즌, 도전의 첫 결과일 때만 쓴다</param>
        /// <param name="won">이겼는지</param>
        /// <param name="lost">졌는지</param>
        /// <returns>다음 상태</returns>
        public PlayerState AddResult(string day, int season, bool won, bool lost)
        {
            return Next(day, IsRunning ? Season : season, Wins + (won ? 1 : 0), Losses + (lost ? 1 : 0));
        }

        /// <summary>도전을 정산해 승·패를 비운 다음 상태를 만든다.</summary>
        /// <param name="day">오늘 한국 날짜</param>
        /// <returns>다음 상태</returns>
        public PlayerState ClearRun(string day)
        {
            return Next(day, Season, 0, 0);
        }

        /// <summary>값이 모두 같은지 본다.</summary>
        /// <param name="other">비교할 상태</param>
        /// <returns>같은지</returns>
        public bool IsSame(PlayerState other)
        {
            return Day == other.Day && Count == other.Count && Season == other.Season && Wins == other.Wins && Losses == other.Losses;
        }

        /// <summary>쓰기 횟수를 올린 상태를 만든다.</summary>
        /// <param name="day">오늘 한국 날짜</param>
        /// <param name="season">시즌</param>
        /// <param name="wins">승</param>
        /// <param name="losses">패</param>
        /// <returns>다음 상태</returns>
        private PlayerState Next(string day, int season, int wins, int losses)
        {
            return new PlayerState(day, day == Day ? Count + 1 : 1, season, wins, losses);
        }
    }
}

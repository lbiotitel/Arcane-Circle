using System.Collections.Generic;
using Items;
using RunSystem;

namespace PvpStats
{
    // 통계에 넣을 대결과 보여 줄 기물을 고르는 조건 (빈 글자·빈 목록은 전체)
    public class StatsFilter
    {
        public string Version { get; set; } = "";
        public string Faction { get; set; } = "";
        public int MinRound { get; set; } = 1;
        public int MaxRound { get; set; } = 99;
        public int MinSamples { get; set; } = 10;   // 표본이 이보다 적은 기물은 흐리게, 산점도에서 뺀다
        public string Search { get; set; } = "";   // 기물 이름·id·초성 검색어
        public HashSet<EItemGrade> Grades { get; } = new HashSet<EItemGrade>();   // 보여 줄 기물 등급
        public HashSet<EFaction> PieceFactions { get; } = new HashSet<EFaction>();   // 보여 줄 기물 종족 (우리 종족 거르기와 다름)
        public bool ClearedOnly { get; set; }   // 배치 탭에서 클리어한 런만 볼지

        /// <summary>기물이 검색어·등급·기물 종족 조건에 맞는지 본다.</summary>
        /// <param name="id">기물 id</param>
        /// <param name="name">기물 이름</param>
        /// <param name="grade">기물 등급</param>
        /// <param name="faction">기물 종족</param>
        /// <returns>보여 줄지</returns>
        public bool MatchesPiece(string id, string name, EItemGrade grade, EFaction faction)
        {
            return PieceSearch.Matches(Search, name, id) && (Grades.Count == 0 || Grades.Contains(grade)) && (PieceFactions.Count == 0 || PieceFactions.Contains(faction));
        }
    }
}

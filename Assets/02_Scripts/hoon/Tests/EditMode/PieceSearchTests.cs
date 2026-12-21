using Items;
using NUnit.Framework;
using PvpStats;
using RunSystem;

namespace Pvp.Tests
{
    // 기물 검색(이름·id·초성)과 등급·기물 종족 거르기 테스트
    public class PieceSearchTests
    {
        // 빈 검색어는 모두 맞는다
        [Test]
        public void Matches_EmptyQuery_True()
        {
            Assert.IsTrue(PieceSearch.Matches("  ", "고블린 궁수", "goblin_archer"));
        }

        // 이름 일부와 id 일부(대소문자 무시)로 찾는다
        [Test]
        public void Matches_NameOrId()
        {
            Assert.IsTrue(PieceSearch.Matches("궁수", "고블린 궁수", "goblin_archer"));
            Assert.IsTrue(PieceSearch.Matches("ARCHER", "고블린 궁수", "goblin_archer"));
            Assert.IsFalse(PieceSearch.Matches("기사", "고블린 궁수", "goblin_archer"));
        }

        // 초성만으로, 초성과 글자를 섞어서도 찾는다
        [Test]
        public void Matches_Initials()
        {
            Assert.IsTrue(PieceSearch.Matches("ㄱㅂㄹ", "고블린 궁수", "goblin_archer"));
            Assert.IsTrue(PieceSearch.Matches("고ㅂ", "고블린 궁수", "goblin_archer"));
            Assert.IsTrue(PieceSearch.Matches("ㄱㅅ", "고블린 궁수", "goblin_archer"));
            Assert.IsFalse(PieceSearch.Matches("ㄴㅂ", "고블린 궁수", "goblin_archer"));
        }

        // 등급·기물 종족을 고르면 그 안에서만 맞는다 (안 고르면 전체)
        [Test]
        public void MatchesPiece_GradeAndFaction()
        {
            StatsFilter filter = new StatsFilter();
            Assert.IsTrue(filter.MatchesPiece("a", "가", EItemGrade.Rare, EFaction.Orc));

            filter.Grades.Add(EItemGrade.Normal);
            Assert.IsFalse(filter.MatchesPiece("a", "가", EItemGrade.Rare, EFaction.Orc));

            filter.Grades.Add(EItemGrade.Rare);
            filter.PieceFactions.Add(EFaction.Elf);
            Assert.IsFalse(filter.MatchesPiece("a", "가", EItemGrade.Rare, EFaction.Orc));
            Assert.IsTrue(filter.MatchesPiece("a", "가", EItemGrade.Rare, EFaction.Elf));
        }
    }
}

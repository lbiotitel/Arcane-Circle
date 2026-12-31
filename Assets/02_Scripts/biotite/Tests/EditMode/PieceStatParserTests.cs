using EditorTools.PieceSheet;
using NUnit.Framework;

namespace RunSystem.Tests
{
    // 시트 기본 수치 글 읽기
    public class PieceStatParserTests
    {
        // 포탑 글에서 공격력·속도·사거리를 읽는다
        [Test]
        public void Parse_Turret_ReadsAttackStats()
        {
            PieceStats stats = PieceStatParser.Parse("공격력 3, 초당 0.8회, 사거리 12.5m");
            Assert.AreEqual(3f, stats.Attack);
            Assert.AreEqual(0.8f, stats.AttackSpeed);
            Assert.AreEqual(12.5f, stats.Range);
        }

        // 막사 글에서 병사 수를 읽는다
        [Test]
        public void Parse_Barracks_ReadsSquad()
        {
            PieceStats stats = PieceStatParser.Parse("대결 시작 시 병사 13명");
            Assert.AreEqual(13, stats.UnitSquad);
        }

        // 이름 붙은 병사와 크기 배율을 읽는다
        [Test]
        public void Parse_NamedUnitWithScale_ReadsSquadAndScale()
        {
            PieceStats stats = PieceStatParser.Parse("대결 시작 시 골렘 1명 (크기 2배, 체력 18배)");
            Assert.AreEqual(1, stats.UnitSquad);
            Assert.AreEqual(2f, stats.UnitScale);
        }

        // 판자처럼 수치가 없는 글은 모두 null
        [Test]
        public void Parse_NoNumbers_AllNull()
        {
            PieceStats stats = PieceStatParser.Parse("성 바닥을 넓힌다");
            Assert.IsNull(stats.Attack);
            Assert.IsNull(stats.UnitSquad);
        }
    }
}

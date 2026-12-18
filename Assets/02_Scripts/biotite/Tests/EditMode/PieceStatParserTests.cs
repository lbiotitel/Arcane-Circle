using EditorTools.PieceSheet;
using NUnit.Framework;

namespace RunSystem.Tests
{
    // 시트 기본 수치 글 읽기
    public class PieceStatParserTests
    {
        // 포탑 글에서 공격력·속도·사거리·체력을 읽는다
        [Test]
        public void Parse_Turret_ReadsAttackStats()
        {
            PieceStats stats = PieceStatParser.Parse("공격력 3, 초당 0.8회, 사거리 14m, 체력 20");
            Assert.AreEqual(3f, stats.Attack);
            Assert.AreEqual(0.8f, stats.AttackSpeed);
            Assert.AreEqual(14f, stats.Range);
            Assert.AreEqual(20f, stats.Hp);
        }

        // 막사 글에서 간격·병사 수와 기물 체력을 읽는다
        [Test]
        public void Parse_Barracks_ReadsSquad()
        {
            PieceStats stats = PieceStatParser.Parse("12초마다 병사 4명, 체력 30");
            Assert.AreEqual(12f, stats.UnitCooldown);
            Assert.AreEqual(4, stats.UnitSquad);
            Assert.AreEqual(30f, stats.Hp);
        }

        // 괄호 안 병사 체력 배율(병사 스탯 시트로 옮김)을 기물 체력으로 읽지 않는다
        [Test]
        public void Parse_UnitHpScale_KeptApartFromHp()
        {
            PieceStats stats = PieceStatParser.Parse("15초마다 병사 3명 (체력 1.5배), 체력 35");
            Assert.AreEqual(35f, stats.Hp);
        }

        // 이름 붙은 병사와 크기 배율을 읽는다
        [Test]
        public void Parse_NamedUnitWithScale_ReadsSquadAndScale()
        {
            PieceStats stats = PieceStatParser.Parse("20초마다 오우거 1명 (크기 2배, 체력 3배), 체력 60");
            Assert.AreEqual(20f, stats.UnitCooldown);
            Assert.AreEqual(1, stats.UnitSquad);
            Assert.AreEqual(2f, stats.UnitScale);
            Assert.AreEqual(60f, stats.Hp);
        }

        // 판자처럼 수치가 없는 글은 모두 null
        [Test]
        public void Parse_NoNumbers_AllNull()
        {
            PieceStats stats = PieceStatParser.Parse("마차 바닥을 넓힌다");
            Assert.IsNull(stats.Hp);
            Assert.IsNull(stats.Attack);
            Assert.IsNull(stats.UnitSquad);
        }
    }
}

using System.Collections.Generic;
using EditorTools.PieceSheet;
using NUnit.Framework;
using UnityEngine;

namespace RunSystem.Tests
{
    // 기물 시트 한 줄의 별 자리 그림 읽기
    public class PieceSheetRowTests
    {
        private const string HEADER = "id,이름,등급,종류,출신,모양,별 자리\n";

        // 별은 그림 속 몸의 왼쪽 위 칸을 기준으로 읽는다
        [Test]
        public void Parse_Stars_ReadsRelativeToBody()
        {
            PieceSheetRow row = ParseRow("■■/■□", ".★../.■■./.■★./....", out List<string> warnings);
            CollectionAssert.AreEqual(new[] { new Vector2Int(0, -1), Vector2Int.one }, row.Stars);
            Assert.IsEmpty(warnings);
        }

        // 별 자리가 비었으면 지금 별을 그대로 두게 null이다
        [Test]
        public void Parse_EmptyStars_KeepsCurrent()
        {
            PieceSheetRow row = ParseRow("■", "", out List<string> warnings);
            Assert.IsNull(row.Stars);
            Assert.IsEmpty(warnings);
        }

        // 몸만 그리면 별이 없는 기물이다
        [Test]
        public void Parse_BodyOnly_ClearsStars()
        {
            Assert.IsEmpty(ParseRow("■", "■", out List<string> _).Stars);
        }

        // 그림의 몸이 모양과 다르면 경고하고 별을 바꾸지 않지만 나머지 값은 읽는다
        [Test]
        public void Parse_BodyDiffersFromShape_WarnsAndKeepsRow()
        {
            PieceSheetRow row = ParseRow("■■", "★■", out List<string> warnings);
            Assert.IsNull(row.Stars);
            Assert.AreEqual(2, row.Shape.Count);
            Assert.AreEqual(1, warnings.Count);
        }

        // 모양과 별 자리만 다른 한 줄을 읽는다
        private static PieceSheetRow ParseRow(string shape, string stars, out List<string> warnings)
        {
            warnings = new List<string>();
            return PieceSheetRow.Parse($"{HEADER}test_piece,시험,노말,지원 장치,공용,{shape},{stars}", warnings)[0];
        }
    }
}

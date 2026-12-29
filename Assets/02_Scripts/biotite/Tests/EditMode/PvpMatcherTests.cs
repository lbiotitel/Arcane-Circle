using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    // 서버 배치 받기와 로컬 배치로 대신하는 규칙
    public class PvpMatcherTests
    {
        private List<PieceData> pieces;
        private CastleSnapshot localCastle;
        private string serverJson;

        private string uploadedJson;
        private int uploadedRound;
        private int uploadedTrophies;

        // 실제 기물과 로컬 배치 하나를 준비한다
        [SetUp]
        public void SetUp()
        {
            pieces = new List<PieceData>();
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData")) pieces.Add(AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid)));
            localCastle = new CastleSnapshot { Name = "local", Faction = EFaction.Orc, Round = 3 };
            serverJson = null;
            uploadedJson = null;
        }

        // 서버가 준 배치를 쓴다
        [Test]
        public void Find_ServerCastle_UsesIt()
        {
            serverJson = Json(EFaction.Elf, RealId(), RealId());
            Assert.AreEqual(EFaction.Elf, Find().Faction);
        }

        // 서버가 null을 주면 로컬 배치를 쓴다
        [Test]
        public void Find_ServerNull_UsesLocal()
        {
            Assert.AreSame(localCastle, Find());
        }

        // 깨진 JSON이면 로컬 배치를 쓴다
        [Test]
        public void Find_BrokenJson_UsesLocal()
        {
            serverJson = "{not json";
            Assert.AreSame(localCastle, Find());
        }

        // 기물 절반 이상이 없는 id면 로컬 배치를 쓴다
        [Test]
        public void Find_HalfPiecesMissing_UsesLocal()
        {
            serverJson = Json(EFaction.Elf, RealId(), "no_such_piece");
            Assert.AreSame(localCastle, Find());
        }

        // 없는 기물이 절반보다 적으면 서버 배치를 쓴다
        [Test]
        public void Find_FewPiecesMissing_UsesServer()
        {
            serverJson = Json(EFaction.Elf, RealId(), RealId(), "no_such_piece");
            Assert.AreEqual(EFaction.Elf, Find().Faction);
        }

        // 기물이 없는 빈 배치도 서버 배치로 쓴다
        [Test]
        public void Find_EmptyServerCastle_UsesServer()
        {
            serverJson = Json(EFaction.Elf);
            Assert.AreEqual(EFaction.Elf, Find().Faction);
        }

        // 내 배치 JSON과 판 번호·트로피 수를 올린다
        [Test]
        public void Find_UploadsMineWithRoundAndTrophies()
        {
            Find();
            CastleSnapshot uploaded = JsonUtility.FromJson<CastleSnapshot>(uploadedJson);
            Assert.AreEqual(EFaction.Demon, uploaded.Faction);
            Assert.AreEqual(3, uploadedRound);
            Assert.AreEqual(4, uploadedTrophies);
        }

        // 가짜 서버로 3판 데몬 배치·트로피 4개로 찾는다
        private CastleSnapshot Find()
        {
            PvpMatcher matcher = new PvpMatcher(new EnemyMatcher(new List<CastleSnapshot> { localCastle }), pieces, Upload, (round, trophies, found) => found(serverJson));
            CastleSnapshot mine = new CastleSnapshot { Faction = EFaction.Demon, Round = 3 };
            CastleSnapshot result = null;
            matcher.Find(mine, 4, castle => result = castle);
            return result;
        }

        // 올린 값을 기억하는 가짜 올리기
        private void Upload(string json, int round, int trophies)
        {
            uploadedJson = json;
            uploadedRound = round;
            uploadedTrophies = trophies;
        }

        // 실제 기물 id 하나
        private string RealId()
        {
            return pieces[0].Id;
        }

        // 기물 id들로 서버 배치 JSON을 만든다
        private static string Json(EFaction faction, params string[] ids)
        {
            List<string> parts = new List<string>();
            foreach (string id in ids) parts.Add($"{{\"pieceId\":\"{id}\"}}");
            return $"{{\"name\":\"server\",\"faction\":{(int)faction},\"round\":3,\"parts\":[{string.Join(",", parts)}]}}";
        }
    }
}

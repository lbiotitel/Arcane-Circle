using System.Collections.Generic;
using NUnit.Framework;
using Stats;
using UnityEditor;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    // 적 배치 저장·복원과 매칭 규칙
    public class EnemyMatcherTests
    {
        private readonly List<CastleSnapshot> castles = new List<CastleSnapshot>();

        // 앞 테스트의 배치를 비운다
        [SetUp]
        public void SetUp()
        {
            castles.Clear();
        }

        // 같은 판 번호의 배치를 뽑는다
        [Test]
        public void Find_SameRound_PicksThatRound()
        {
            Add(2, EFaction.Orc);
            CastleSnapshot expected = Add(3, EFaction.Elf);
            Assert.AreSame(expected, Find(3));
        }

        // 그 판 배치가 없으면 가장 가까운 판에서 뽑는다
        [Test]
        public void Find_NoSameRound_PicksNearestRound()
        {
            Add(1, EFaction.Orc);
            CastleSnapshot expected = Add(6, EFaction.Orc);
            Assert.AreSame(expected, Find(9));
        }

        // 배치가 하나도 없으면 null을 준다
        [Test]
        public void Find_Empty_ReturnsNull()
        {
            Assert.IsNull(Find(1));
        }

        // 후보가 둘이면 같은 상대를 잇달아 뽑지 않는다
        [Test]
        public void Find_TwoCandidates_NeverRepeats()
        {
            Add(1, EFaction.Orc);
            Add(1, EFaction.Elf);
            EnemyMatcher matcher = new EnemyMatcher(castles);
            CastleSnapshot last = null;
            for (int i = 0; i < 20; i++)
            {
                CastleSnapshot found = null;
                matcher.Find(1, castle => found = castle);
                Assert.AreNotSame(last, found);
                last = found;
            }
        }

        // 저장된 배치 파일의 모든 기물이 지금 기물로 그대로 놓인다
        [Test]
        public void Restore_SavedFile_PlacesEveryPart()
        {
            List<PieceData> pieces = new List<PieceData>();
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData")) pieces.Add(AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid)));
            CastleData data = AssetDatabase.LoadAssetAtPath<CastleData>("Assets/05_ScriptableObjects/Castle/CastleData.asset");
            TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/04_Data/EnemyCastles.json");
            CastleSnapshotBook book = JsonUtility.FromJson<CastleSnapshotBook>(file.text);
            Assert.IsNotEmpty(book.Castles);
            foreach (CastleSnapshot castle in book.Castles)
            {
                CastleLayout layout = data.CreateLayout(new EffectBank());
                Assert.AreEqual(0, castle.Restore(layout, pieces), $"{castle.Round}판 {castle.Faction} {castle.Name}");
                foreach (PartSnapshot saved in castle.Parts)
                    Assert.IsTrue(Exists(layout, saved), $"{castle.Round}판 {castle.Faction} {saved.PieceId}");
            }
        }

        // 적으로 세우면 왼쪽 열 기물이 오른쪽 열로 가고 빠지는 기물이 없다
        [Test]
        public void Restore_Mirrored_FlipsColumnsWithoutLoss()
        {
            List<PieceData> pieces = new List<PieceData>();
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData")) pieces.Add(AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid)));
            CastleData data = AssetDatabase.LoadAssetAtPath<CastleData>("Assets/05_ScriptableObjects/Castle/CastleData.asset");
            foreach (CastleSnapshot castle in JsonUtility.FromJson<CastleSnapshotBook>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/04_Data/EnemyCastles.json").text).Castles)
            {
                CastleLayout normal = data.CreateLayout(new EffectBank());
                CastleLayout mirrored = data.CreateLayout(new EffectBank());
                castle.Restore(normal, pieces);
                Assert.AreEqual(0, castle.Restore(mirrored, pieces, true));
                foreach (PlacedPart part in normal.Placed)
                {
                    Vector2Int cell = part.Position + part.Cells[0];
                    cell.x = normal.GridSize.x - 1 - cell.x;
                    if (!part.Data.IsPlank) Assert.AreSame(part.Data, mirrored.Board.GetTopAt(cell)?.Data);
                }
            }
        }

        // 성장·강화가 JSON을 거쳐도 그대로 돌아온다
        [Test]
        public void Restore_AfterJson_KeepsGrownState()
        {
            PieceData tower = FindTower();
            CastleLayout layout = LoadCastleData().CreateLayout(new EffectBank());
            StatModifier boost = new StatModifier(EStatType.Damage, EStatModType.Flat, 2.5d);
            Assert.IsTrue(layout.TryRestore(tower, FindSpot(layout, tower), 0, 5, new[] { boost }));
            CastleSnapshot saved = new CastleSnapshot();
            saved.Capture(layout);
            EffectBank effectBank = new EffectBank();
            PlacedPart restored = RestoreTower(effectBank, JsonUtility.ToJson(saved), tower);
            Assert.AreEqual(5, restored.Growth);
            Assert.AreEqual(1, effectBank.Of(restored).StatBoosts.RunBoosts.Count);
            Assert.AreEqual(boost, effectBank.Of(restored).StatBoosts.RunBoosts[0]);
        }

        // 성장 정보가 없는 옛 JSON은 갓 놓은 기물로 돌아온다
        [Test]
        public void Restore_OldJson_StartsFresh()
        {
            PieceData tower = FindTower();
            Vector2Int spot = FindSpot(LoadCastleData().CreateLayout(new EffectBank()), tower);
            string json = $"{{\"parts\":[{{\"pieceId\":\"{tower.Id}\",\"position\":{{\"x\":{spot.x},\"y\":{spot.y}}},\"rotation\":0,\"level\":1}}]}}";
            EffectBank effectBank = new EffectBank();
            PlacedPart restored = RestoreTower(effectBank, json, tower);
            Assert.AreEqual(1, restored.Growth);
            Assert.IsEmpty(effectBank.Of(restored).StatBoosts.RunBoosts);
        }

        // 성 초기 데이터를 읽는다
        private static CastleData LoadCastleData()
        {
            return AssetDatabase.LoadAssetAtPath<CastleData>("Assets/05_ScriptableObjects/Castle/CastleData.asset");
        }

        // 타워 하나를 찾는다
        private static PieceData FindTower()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData"))
            {
                PieceData piece = AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.IsTower) return piece;
            }
            return null;
        }

        // 기물을 돌리지 않고 놓을 수 있는 첫 칸을 찾는다
        private static Vector2Int FindSpot(CastleLayout layout, PieceData piece)
        {
            for (int y = 0; y < layout.GridSize.y; y++)
                for (int x = 0; x < layout.GridSize.x; x++)
                    if (layout.CanPlace(piece, new Vector2Int(x, y), 0)) return new Vector2Int(x, y);
            Assert.Fail("놓을 자리가 없음");
            return default;
        }

        // JSON 배치를 빈 성에 펼쳐 타워를 돌려준다
        private static PlacedPart RestoreTower(EffectBank effectBank, string json, PieceData tower)
        {
            CastleLayout layout = LoadCastleData().CreateLayout(effectBank);
            Assert.AreEqual(0, JsonUtility.FromJson<CastleSnapshot>(json).Restore(layout, new[] { tower }));
            foreach (PlacedPart part in layout.Placed) if (part.Data == tower) return part;
            return null;
        }

        // 적힌 기물·자리·회전 그대로 놓인 기물이 있는지 본다
        private static bool Exists(CastleLayout layout, PartSnapshot saved)
        {
            foreach (PlacedPart part in layout.Placed)
                if (part.Data.Id == saved.PieceId && part.Position == saved.Position && part.Rotation == saved.Rotation) return true;
            return false;
        }

        // 배치 하나를 후보에 넣는다
        private CastleSnapshot Add(int round, EFaction faction)
        {
            CastleSnapshot castle = new CastleSnapshot { Round = round, Faction = faction };
            castles.Add(castle);
            return castle;
        }

        // 매칭 결과를 바로 돌려준다
        private CastleSnapshot Find(int round)
        {
            CastleSnapshot found = null;
            new EnemyMatcher(castles).Find(round, castle => found = castle);
            return found;
        }
    }
}

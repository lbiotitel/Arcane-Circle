using System.Collections.Generic;
using NUnit.Framework;
using Stats;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    // 적 배치 저장·복원과 매칭 규칙
    public class EnemyMatcherTests
    {
        private readonly List<WagonSnapshot> wagons = new List<WagonSnapshot>();

        // 앞 테스트의 배치를 비운다
        [SetUp]
        public void SetUp()
        {
            wagons.Clear();
        }

        // 같은 판 번호의 배치를 뽑는다
        [Test]
        public void Find_SameRound_PicksThatRound()
        {
            Add(2, EFaction.Orc);
            WagonSnapshot expected = Add(3, EFaction.Elf);
            Assert.AreSame(expected, Find(3));
        }

        // 그 판 배치가 없으면 가장 가까운 판에서 뽑는다
        [Test]
        public void Find_NoSameRound_PicksNearestRound()
        {
            Add(1, EFaction.Orc);
            WagonSnapshot expected = Add(6, EFaction.Orc);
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
            EnemyMatcher matcher = new EnemyMatcher(wagons);
            WagonSnapshot last = null;
            for (int i = 0; i < 20; i++)
            {
                WagonSnapshot found = null;
                matcher.Find(1, wagon => found = wagon);
                Assert.AreNotSame(last, found);
                last = found;
            }
        }

        // 저장된 배치 파일의 모든 기물이 지금 기물로 그대로 놓인다
        [Test]
        public void Restore_SavedFile_PlacesEveryPart()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            WagonData data = AssetDatabase.LoadAssetAtPath<WagonData>("Assets/05_ScriptableObjects/Wagon/WagonData.asset");
            TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/04_Data/EnemyWagons.json");
            WagonSnapshotBook book = JsonUtility.FromJson<WagonSnapshotBook>(file.text);
            Assert.IsNotEmpty(book.Wagons);
            foreach (WagonSnapshot wagon in book.Wagons)
            {
                WagonLayout layout = data.CreateLayout(new EffectBank());
                Assert.AreEqual(0, wagon.Restore(layout, pieces), $"{wagon.Round}판 {wagon.Faction} {wagon.Name}");
                foreach (PartSnapshot saved in wagon.Parts)
                    Assert.IsTrue(Exists(layout, saved), $"{wagon.Round}판 {wagon.Faction} {saved.PieceId}");
            }
        }

        // 적으로 세우면 왼쪽 열 기물이 오른쪽 열로 가고 빠지는 기물이 없다
        [Test]
        public void Restore_Mirrored_FlipsColumnsWithoutLoss()
        {
            List<WagonPartData> pieces = new List<WagonPartData>();
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData")) pieces.Add(AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid)));
            WagonData data = AssetDatabase.LoadAssetAtPath<WagonData>("Assets/05_ScriptableObjects/Wagon/WagonData.asset");
            foreach (WagonSnapshot wagon in JsonUtility.FromJson<WagonSnapshotBook>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/04_Data/EnemyWagons.json").text).Wagons)
            {
                WagonLayout normal = data.CreateLayout(new EffectBank());
                WagonLayout mirrored = data.CreateLayout(new EffectBank());
                wagon.Restore(normal, pieces);
                Assert.AreEqual(0, wagon.Restore(mirrored, pieces, true));
                foreach (PlacedPart part in normal.Placed)
                {
                    Vector2Int cell = part.Position + part.Cells[0];
                    cell.x = normal.GridSize.x - 1 - cell.x;
                    if (!part.Data.IsPlank) Assert.AreSame(part.Data, mirrored.Board.GetTopAt(cell)?.Data);
                }
            }
        }

        // 성장·보호막·강화가 JSON을 거쳐도 그대로 돌아온다
        [Test]
        public void Restore_AfterJson_KeepsGrownState()
        {
            WagonPartData tower = FindTower();
            WagonLayout layout = LoadWagonData().CreateLayout(new EffectBank());
            StatModifier boost = new StatModifier(EStatType.Damage, EStatModType.Flat, 2.5d);
            Assert.IsTrue(layout.TryRestore(tower, FindSpot(layout, tower), 0, 5, 30d, new[] { boost }));
            WagonSnapshot saved = new WagonSnapshot();
            saved.Capture(layout);
            EffectBank effectBank = new EffectBank();
            PlacedPart restored = RestoreTower(effectBank, JsonUtility.ToJson(saved), tower);
            Assert.AreEqual(5, restored.Growth);
            Assert.AreEqual(30d, restored.KeptShield);
            Assert.AreEqual(1, effectBank.Of(restored).StatBoosts.RunBoosts.Count);
            Assert.AreEqual(boost, effectBank.Of(restored).StatBoosts.RunBoosts[0]);
        }

        // 성장 정보가 없는 옛 JSON은 갓 놓은 기물로 돌아온다
        [Test]
        public void Restore_OldJson_StartsFresh()
        {
            WagonPartData tower = FindTower();
            Vector2Int spot = FindSpot(LoadWagonData().CreateLayout(new EffectBank()), tower);
            string json = $"{{\"parts\":[{{\"pieceId\":\"{tower.Id}\",\"position\":{{\"x\":{spot.x},\"y\":{spot.y}}},\"rotation\":0,\"level\":1}}]}}";
            EffectBank effectBank = new EffectBank();
            PlacedPart restored = RestoreTower(effectBank, json, tower);
            Assert.AreEqual(1, restored.Growth);
            Assert.AreEqual(0d, restored.KeptShield);
            Assert.IsEmpty(effectBank.Of(restored).StatBoosts.RunBoosts);
        }

        // 마차 초기 데이터를 읽는다
        private static WagonData LoadWagonData()
        {
            return AssetDatabase.LoadAssetAtPath<WagonData>("Assets/05_ScriptableObjects/Wagon/WagonData.asset");
        }

        // 타워 하나를 찾는다
        private static WagonPartData FindTower()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.IsTower) return piece;
            }
            return null;
        }

        // 기물을 돌리지 않고 놓을 수 있는 첫 칸을 찾는다
        private static Vector2Int FindSpot(WagonLayout layout, WagonPartData piece)
        {
            for (int y = 0; y < layout.GridSize.y; y++)
                for (int x = 0; x < layout.GridSize.x; x++)
                    if (layout.CanPlace(piece, new Vector2Int(x, y), 0)) return new Vector2Int(x, y);
            Assert.Fail("놓을 자리가 없음");
            return default;
        }

        // JSON 배치를 빈 마차에 펼쳐 타워를 돌려준다
        private static PlacedPart RestoreTower(EffectBank effectBank, string json, WagonPartData tower)
        {
            WagonLayout layout = LoadWagonData().CreateLayout(effectBank);
            Assert.AreEqual(0, JsonUtility.FromJson<WagonSnapshot>(json).Restore(layout, new[] { tower }));
            foreach (PlacedPart part in layout.Placed) if (part.Data == tower) return part;
            return null;
        }

        // 적힌 기물·자리·회전 그대로 놓인 기물이 있는지 본다
        private static bool Exists(WagonLayout layout, PartSnapshot saved)
        {
            foreach (PlacedPart part in layout.Placed)
                if (part.Data.Id == saved.PieceId && part.Position == saved.Position && part.Rotation == saved.Rotation) return true;
            return false;
        }

        // 배치 하나를 후보에 넣는다
        private WagonSnapshot Add(int round, EFaction faction)
        {
            WagonSnapshot wagon = new WagonSnapshot { Round = round, Faction = faction };
            wagons.Add(wagon);
            return wagon;
        }

        // 매칭 결과를 바로 돌려준다
        private WagonSnapshot Find(int round)
        {
            WagonSnapshot found = null;
            new EnemyMatcher(wagons).Find(round, wagon => found = wagon);
            return found;
        }
    }
}

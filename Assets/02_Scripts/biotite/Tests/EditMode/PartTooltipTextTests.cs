using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UISystem;
using UnityEditor;
using UnityEngine;
using WagonSystem;

namespace RunSystem.Tests
{
    public class PartTooltipTextTests
    {
        // 같은 범위에 같은 보너스를 주는 종류는 한 소제목으로 묶인다
        [Test]
        public void Effects_SameBonusForTwoKinds_MergesHeader()
        {
            Assert.AreEqual("★ 포탑·막사\n[attack] +50%\n\n대결 시작\n★ 기물 [hp] 30% 잃음", Write(PartTooltipText.Effects(Find("cursed_coin"))));
        }

        // 효과에는 상태이상 이름만 쓰고 설명은 따로 쓴다
        [Test]
        public void Statuses_BurnTurret_ExplainsSeparately()
        {
            WagonPartData piece = Find("fire_turret");
            Assert.AreEqual("명중\n[burn] 부여\n\n[burn] ×8\n즉시 발동", Write(PartTooltipText.Effects(piece)));
            Assert.AreEqual("화상: 초당 피해 40%", Plain(PartTooltipText.Statuses(piece)));
        }

        // 기본 수치는 적힌 값 그대로 쓴다
        [Test]
        public void BaseStats_Engine_UsesWrittenHp()
        {
            Assert.AreEqual("20", PartTooltipText.BaseStats(Find("engine")).Values);
        }

        // 이름과 값은 줄 수가 같다
        [Test]
        public void BaseStats_Turret_NamesMatchValues()
        {
            TooltipBlock block = PartTooltipText.BaseStats(Find("turret"));
            Assert.AreEqual(block.Body.Split('\n').Length, block.Values.Split('\n').Length);
        }

        // 재료인 조합마다 자기를 뺀 재료와 결과를 한 줄씩 쓴다
        [Test]
        public void Fusions_TwoAndThreeMaterials_ListsOthersAndResult()
        {
            WagonPartData piece = Find("turret"), other = Find("engine"), third = Find("goblincamp"), result = Find("fire_turret");
            FusionRecipe[] recipes = { new FusionRecipe(new[] { other, piece }, result), new FusionRecipe(new[] { piece, other, third }, result), new FusionRecipe(new[] { other, third }, result) };
            Assert.AreEqual($"+ {other.DisplayName} → {result.DisplayName}\n+ {other.DisplayName} + {third.DisplayName} → {result.DisplayName}", Plain(PartTooltipText.Fusions(piece, recipes)));
        }

        // 같은 기물이 두 번 들어가면 하나만 뺀다
        [Test]
        public void Fusions_SameMaterialTwice_KeepsOne()
        {
            WagonPartData piece = Find("turret"), result = Find("fire_turret");
            Assert.AreEqual($"+ {piece.DisplayName} → {result.DisplayName}", Plain(PartTooltipText.Fusions(piece, new[] { new FusionRecipe(new[] { piece, piece }, result) })));
        }

        // 결과인 조합은 재료를 모두 쓴다
        [Test]
        public void Sources_Result_ListsMaterials()
        {
            WagonPartData first = Find("turret"), second = Find("engine"), result = Find("fire_turret");
            Assert.AreEqual($"{first.DisplayName} + {second.DisplayName}", PartTooltipText.Sources(result, new[] { new FusionRecipe(new[] { first, second }, result) }));
        }

        // 조합에 없는 기물은 빈 글이다
        [Test]
        public void FusionsAndSources_NoRecipe_Empty()
        {
            WagonPartData piece = Find("goblincamp");
            FusionRecipe[] recipes = { new FusionRecipe(new[] { Find("turret"), Find("engine") }, Find("fire_turret")) };
            Assert.AreEqual(string.Empty, PartTooltipText.Fusions(piece, recipes));
            Assert.AreEqual(string.Empty, PartTooltipText.Sources(piece, recipes));
        }

        // 막사는 병사가 지상인지 공중인지, 포탑은 역할이 있으면 그 이름을 앞에 쓴다
        [Test]
        public void SubLine_Roles_ShownBeforeKind()
        {
            BarracksPieceData camp = (BarracksPieceData)Find("goblincamp");
            StringAssert.EndsWith(camp.UnitMove == EUnitMove.Ground ? "지상 막사" : "공중 막사", PartTooltipText.SubLine(camp));
            TurretPieceData turret = ScriptableObject.CreateInstance<TurretPieceData>();
            SerializedObject serialized = new SerializedObject(turret);
            serialized.FindProperty("kind").enumValueIndex = (int)EWagonPartKind.Turret;
            serialized.FindProperty("role").enumValueIndex = (int)ETurretRole.Siege;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.EndsWith("공성 포탑", PartTooltipText.SubLine(turret));
            Object.DestroyImmediate(turret);
        }

        // 포탑은 치명타가 0%여도 적는다
        [Test]
        public void BaseStats_Turret_AlwaysShowsCrit()
        {
            StringAssert.Contains("[crit] 치명타 0%", Rows(PartTooltipText.BaseStats(Find("fire_turret"))));
        }

        // 병사를 주기로 뽑지 않는 데몬 킹의 옥좌는 체력만 쓴다
        [Test]
        public void BaseStats_DemonKingThrone_ShowsOnlyHp()
        {
            Assert.AreEqual("[hp] 체력 80", Rows(PartTooltipText.BaseStats(Find("demon_king_throne"))));
        }

        // 포탑은 한 발, 막사는 부대 하나의 행동력을 쓰고 타워는 쓰지 않는다
        [Test]
        public void BaseStats_FightingPieces_ShowEnergyExceptTower()
        {
            StringAssert.Contains("[energy] 행동력 소모 0.8", Rows(PartTooltipText.BaseStats(Find("turret"))));
            StringAssert.Contains("[energy] 행동력 소모 3", Rows(PartTooltipText.BaseStats(Find("goblincamp"))));
            StringAssert.DoesNotContain("[energy]", Rows(PartTooltipText.BaseStats(Find("kingcastle"))));
        }

        // 모든 포탑과 막사에는 행동력 소모가 적혀 있다
        [Test]
        public void EnergyCost_EveryTurretAndBarracks_IsSet()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.Kind == EWagonPartKind.Turret && !piece.IsTower) Assert.Greater(((TurretPieceData)piece).EnergyCost, 0f, piece.Id);
                if (piece.Kind == EWagonPartKind.Barracks && ((BarracksPieceData)piece).IsCallingSquads) Assert.Greater(((BarracksPieceData)piece).EnergyCost, 0f, piece.Id);
            }
        }

        // 막사가 자기에게 거는 즉시 발동은 부대 즉시 출전으로 쓰고 설명을 붙인다
        [Test]
        public void Blocks_BarracksSelfActivate_SaysSquadDeploy()
        {
            string text = string.Join("\n", PartTooltipText.Blocks(Find("militia_tent")).Select(block => block.Title + block.Body));
            StringAssert.Contains("부대 즉시 출전", text);
            StringAssert.Contains("소환 간격을 기다리지 않고", text);
        }

        // 글에 나온 아이콘만 설명하고 상태이상은 수치를 덧붙인다
        [Test]
        public void Explain_BurnTurret_ListsOnlyShownIcons()
        {
            WagonPartData piece = Find("fire_turret");
            List<TooltipBlock> blocks = PartTooltipText.Blocks(piece);
            string text = Plain(blocks[blocks.Count - 1].Body);
            StringAssert.StartsWith("[burn] 화상  시간이 지나며 피해를 입는다 (초당 피해 40%)", text);
            StringAssert.DoesNotContain("[attack]", text);
        }

        // 능력치 칸에 이름이 있는 키워드도 효과에 나오면 설명한다
        [Test]
        public void Explain_KingCastle_IncludesSpeed()
        {
            StringAssert.Contains("[speed] 속도  하는 일이 빨라진다", Keywords(Find("kingcastle")));
        }

        // 이동 속도는 속도 아이콘으로 바꾸지 않는다
        [Test]
        public void WithIcons_MoveSpeed_KeepsWords()
        {
            Assert.AreEqual("이동 속도 +10%", KeywordText.WithIcons("이동 속도 +10%"));
            Assert.AreEqual("[speed] +10%", Plain(KeywordText.WithIcons("속도 +10%")));
        }

        // 빨라지는 효과는 모두 속도라고만 쓴다
        [Test]
        public void Effects_EveryPiece_SaysOnlySpeed()
        {
            foreach (WagonPartData piece in All()) StringAssert.DoesNotContain("공격 속도", Write(PartTooltipText.Effects(piece)), piece.Id);
        }

        // 막사는 병사 능력치를 따로 떼고, 건물 칸에는 소환과 건물 체력만 쓴다
        [Test]
        public void Blocks_Barracks_SplitsUnitStats()
        {
            List<TooltipBlock> blocks = PartTooltipText.Blocks(Find("goblincamp"));
            StringAssert.Contains("[hp] 체력", Rows(blocks.Single(block => block.Kind == ETooltipBlock.Unit)));
            StringAssert.DoesNotContain("공격력", Rows(blocks.Single(block => block.Kind == ETooltipBlock.Stat)));
            Assert.IsFalse(PartTooltipText.Blocks(Find("turret")).Exists(block => block.Kind == ETooltipBlock.Unit));
        }

        // 놓은 기물은 판마다 쌓인 지금 값을 함께 쓴다
        [Test]
        public void Effects_GrownRune_ShowsCurrentValue()
        {
            WagonLayout layout = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(4, 4), new EffectBank());
            Assert.IsTrue(layout.TryRestore(Find("swift_runestone"), Vector2Int.zero, 0, 3));
            PlacedPart rune = layout.Placed[0];
            StringAssert.Contains("+1.5% (판마다 누적, 지금 +4.5%)", Write(PartTooltipText.Effects(rune.Data, layout.EffectBank.Of(rune), layout.Board)));
            StringAssert.DoesNotContain("지금", Write(PartTooltipText.Effects(rune.Data)));
        }

        // 아이콘이 없는 상태이상은 데이터의 설명을 쓴다
        [Test]
        public void Explain_EveryInflictedStatus_IsDescribed()
        {
            foreach (WagonPartData piece in All())
            {
                string keywords = Keywords(piece);
                foreach (string line in PartTooltipText.Statuses(piece).Split('\n'))
                    if (line.Length > 0) StringAssert.Contains(line.Substring(0, line.IndexOf(": ")) + "  ", keywords, piece.Id);
            }
        }

        // 어떤 기물이든 효과에 나온 아이콘은 모두 설명한다
        [Test]
        public void Explain_EveryPiece_CoversAllShownIcons()
        {
            foreach (WagonPartData piece in All())
            {
                string keywords = Keywords(piece);
                foreach (Match icon in Regex.Matches(Write(PartTooltipText.Effects(piece)), @"\[\w+\]")) StringAssert.Contains(icon.Value, keywords, piece.Id);
            }
        }

        // 이웃이 주는 보너스는 준 기물 이름과 함께 쓴다
        [Test]
        public void Blocks_PlacedNextToGiver_ListsReceived()
        {
            string received = ReceivedFrom("cursed_coin");
            StringAssert.Contains("[attack] +50%", received);
        }

        // 별 칸에 놓은 기물이 능력으로 주는 회복도 받는 효과에 쓴다
        [Test]
        public void Blocks_PlacedNextToAbilityGiver_ListsReceivedAbility()
        {
            string received = ReceivedFrom("pilgrim_tent");
            StringAssert.Contains("순례자 천막", received);
            StringAssert.Contains("회복", received);
        }

        // 별 칸에 놓은 기물이 부서지면 되살리는 능력도 받는 효과에 쓴다
        [Test]
        public void Blocks_PlacedNextToReviver_ListsRevive()
        {
            string received = ReceivedFrom("undying_curse");
            StringAssert.Contains("불사의 저주", received);
            StringAssert.Contains("되살림", received);
        }

        // 첫 별 칸이 포탑에 오게 기물을 놓고, 포탑 툴팁의 받는 효과 글을 읽는다
        private static string ReceivedFrom(string giverId)
        {
            Vector2Int center = new Vector2Int(2, 2);
            WagonPartData giver = Find(giverId);
            WagonLayout layout = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(4, 4), new EffectBank());
            Assert.IsTrue(layout.TryRestore(Find("turret"), center, 0));
            Assert.IsTrue(layout.TryRestore(giver, center - giver.GetStars(0, false)[0], 0));
            return Plain(PartTooltipText.Blocks(layout, layout.Placed[0], null, 3d).First(block => block.Kind == ETooltipBlock.Received).Body);
        }

        // 기물 툴팁의 설명 구역 글
        private static string Keywords(WagonPartData piece)
        {
            return Plain(string.Concat(PartTooltipText.Blocks(piece).Where(block => block.Kind == ETooltipBlock.Keyword).Select(block => block.Body)));
        }

        // 모든 기물 에셋
        private static List<WagonPartData> All()
        {
            return AssetDatabase.FindAssets("t:WagonPartData").Select(guid => AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
        }

        // 구역을 "제목 줄바꿈 글"로 잇고 사이를 한 줄 띄운다
        private static string Write(List<TooltipBlock> blocks)
        {
            return Plain(string.Join("\n\n", blocks.Select(block => $"{block.Title}\n{block.Body}")));
        }

        // 이름과 값을 줄마다 잇는다
        private static string Rows(TooltipBlock block)
        {
            return Plain(string.Join("\n", block.Body.Split('\n').Zip(block.Values.Split('\n'), (name, value) => $"{name} {value}")));
        }

        // 아이콘 태그는 [이름]으로 바꾸고 색·정렬 태그를 뺀다
        private static string Plain(string text)
        {
            return Regex.Replace(Regex.Replace(text, "<sprite name=\"(\\w+)\">", "[$1]"), "<[^>]*>", string.Empty);
        }

        // 기물 번호로 기물 에셋을 찾는다
        private static WagonPartData Find(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.Id == id) return piece;
            }
            return null;
        }
    }
}

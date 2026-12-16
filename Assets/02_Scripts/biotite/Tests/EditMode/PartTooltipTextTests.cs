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
            Assert.AreEqual("맞닿은 포탑·막사\n[attack] +50%\n\n대결 시작\n맞닿은 기물 [hp] 30% 잃음", Write(PartTooltipText.Effects(Find("cursed_coin"), 1)));
        }

        // 효과에는 상태이상 이름만 쓰고 설명은 따로 쓴다
        [Test]
        public void Statuses_BurnTurret_ExplainsSeparately()
        {
            WagonPartData piece = Find("fire_turret");
            Assert.AreEqual("명중\n[burn] 부여\n\n[burn] ×5\n즉시 발동", Write(PartTooltipText.Effects(piece, 1)));
            Assert.AreEqual("화상: 초당 피해 40%", Plain(PartTooltipText.Statuses(piece, 1)));
        }

        // 레벨이 오르면 그 레벨의 수치를 쓴다
        [Test]
        public void BaseStats_HigherLevel_UsesLevelValues()
        {
            WagonPartData piece = Find("engine");
            Assert.AreEqual("20", PartTooltipText.BaseStats(piece, 1).Values);
            Assert.AreEqual("40", PartTooltipText.BaseStats(piece, 3).Values);
        }

        // 이름과 값은 줄 수가 같다
        [Test]
        public void BaseStats_Turret_NamesMatchValues()
        {
            TooltipBlock block = PartTooltipText.BaseStats(Find("turret"), 1);
            Assert.AreEqual(block.Body.Split('\n').Length, block.Values.Split('\n').Length);
        }

        // 병사를 주기로 뽑지 않는 용의 둥지는 체력만 쓴다
        [Test]
        public void BaseStats_DragonNest_ShowsOnlyHp()
        {
            Assert.AreEqual("[hp] 체력 50", Rows(PartTooltipText.BaseStats(Find("dragon_nest"), 1)));
        }

        // 포탑은 한 발, 막사는 부대 하나의 행동력을 쓰고 타워는 쓰지 않는다
        [Test]
        public void BaseStats_FightingPieces_ShowEnergyExceptTower()
        {
            StringAssert.Contains("[energy] 행동력 소모 0.8", Rows(PartTooltipText.BaseStats(Find("turret"), 1)));
            StringAssert.Contains("[energy] 행동력 소모 3", Rows(PartTooltipText.BaseStats(Find("goblincamp"), 1)));
            StringAssert.DoesNotContain("[energy]", Rows(PartTooltipText.BaseStats(Find("kingcastle"), 1)));
        }

        // 모든 포탑과 막사에는 행동력 소모가 적혀 있다
        [Test]
        public void EnergyCost_EveryTurretAndBarracks_IsSet()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.Kind == EWagonPartKind.Turret && !piece.IsTower) Assert.Greater(((TurretPieceData)piece).EnergyCost, 0f, piece.Id);
                if (piece.Kind == EWagonPartKind.Barracks) Assert.Greater(((BarracksPieceData)piece).EnergyCost, 0f, piece.Id);
            }
        }

        // 글에 나온 아이콘만 설명하고 상태이상은 수치를 덧붙인다
        [Test]
        public void Explain_BurnTurret_ListsOnlyShownIcons()
        {
            WagonPartData piece = Find("fire_turret");
            List<TooltipBlock> blocks = PartTooltipText.Blocks(piece, 1);
            string text = Plain(blocks[blocks.Count - 1].Body);
            Assert.AreEqual("[burn] 화상  시간이 지나며 피해를 입는다 (초당 피해 40%)", text);
        }

        // 이웃이 주는 보너스는 준 기물 이름과 함께 쓴다
        [Test]
        public void Blocks_PlacedNextToGiver_ListsReceived()
        {
            WagonLayout layout = new WagonLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(4, 4));
            Assert.IsTrue(layout.TryRestore(Find("turret"), Vector2Int.zero, 0, 1));
            Assert.IsTrue(layout.TryRestore(Find("cursed_coin"), new Vector2Int(Find("turret").GetSize(0).x, 0), 0, 1));
            TooltipBlock received = PartTooltipText.Blocks(layout, layout.Placed[0], null).First(block => block.Kind == ETooltipBlock.Received);
            StringAssert.Contains("[attack] +50%", Plain(received.Body));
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

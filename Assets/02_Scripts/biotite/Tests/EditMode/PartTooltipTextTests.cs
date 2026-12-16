using System.Text.RegularExpressions;
using NUnit.Framework;
using UISystem;
using UnityEditor;
using WagonSystem;

namespace RunSystem.Tests
{
    public class PartTooltipTextTests
    {
        // 같은 범위에 같은 보너스를 주는 종류는 한 소제목으로 묶인다
        [Test]
        public void Effects_SameBonusForTwoKinds_MergesHeader()
        {
            Assert.AreEqual("맞닿은 포탑·막사\n[attack]공격력 +50%\n\n대결 시작 시\n맞닿은 기물 [hp]체력 30% 잃음", Plain(PartTooltipText.Effects(Find("cursed_coin"), 1)));
        }

        // 효과에는 상태이상 이름만 쓰고 설명은 따로 쓴다
        [Test]
        public void Statuses_BurnTurret_ExplainsSeparately()
        {
            WagonPartData piece = Find("fire_turret");
            Assert.AreEqual("맞힌 적에게\n[burn]화상을 건다\n\n우리 기물이 [burn]화상을 5번 걸 때마다\n즉시 발동", Plain(PartTooltipText.Effects(piece, 1)));
            Assert.AreEqual("화상: 초당 피해 40%", Plain(PartTooltipText.Statuses(piece, 1)));
        }

        // 레벨이 오르면 그 레벨의 수치를 쓴다
        [Test]
        public void BaseStats_HigherLevel_UsesLevelValues()
        {
            WagonPartData piece = Find("engine");
            Assert.AreEqual("[hp] 20", Plain(PartTooltipText.BaseStats(piece, 1)));
            Assert.AreEqual("[hp] 40", Plain(PartTooltipText.BaseStats(piece, 3)));
        }

        // 병사를 주기로 뽑지 않는 용의 둥지는 체력만 쓴다
        [Test]
        public void BaseStats_DragonNest_ShowsOnlyHp()
        {
            Assert.AreEqual("[hp] 50", Plain(PartTooltipText.BaseStats(Find("dragon_nest"), 1)));
        }

        // 포탑은 한 발, 막사는 부대 하나의 행동력을 쓰고 성은 쓰지 않는다
        [Test]
        public void BaseStats_FightingPieces_ShowEnergyExceptCastle()
        {
            StringAssert.Contains("[energy] 0.8", Plain(PartTooltipText.BaseStats(Find("turret"), 1)));
            StringAssert.Contains("[energy] 3", Plain(PartTooltipText.BaseStats(Find("goblincamp"), 1)));
            StringAssert.DoesNotContain("[energy]", Plain(PartTooltipText.BaseStats(Find("kingcastle"), 1)));
        }

        // 모든 포탑과 막사에는 행동력 소모가 적혀 있다
        [Test]
        public void EnergyCost_EveryTurretAndBarracks_IsSet()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData piece = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.Kind == EWagonPartKind.Turret) Assert.Greater(((TurretPieceData)piece).EnergyCost, 0f, piece.Id);
                if (piece.Kind == EWagonPartKind.Barracks) Assert.Greater(((BarracksPieceData)piece).EnergyCost, 0f, piece.Id);
            }
        }

        // 글에 나온 아이콘만 설명하고 상태이상은 수치를 덧붙인다
        [Test]
        public void Explain_BurnTurret_ListsOnlyShownIcons()
        {
            WagonPartData piece = Find("fire_turret");
            string text = Plain(KeywordText.Explain(PartTooltipText.Effects(piece, 1), PartTooltipText.Statuses(piece, 1)));
            Assert.AreEqual("[burn] 화상  시간이 지나며 피해를 입는다 (초당 피해 40%)", text);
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

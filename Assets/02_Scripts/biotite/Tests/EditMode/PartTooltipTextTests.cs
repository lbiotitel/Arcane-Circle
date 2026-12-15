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
            Assert.AreEqual("맞닿은 포탑·막사\n공격력 +20%", Plain(PartTooltipText.Effects(Find("war_altar"), 1)));
        }

        // 효과에는 상태이상 이름만 쓰고 설명은 따로 쓴다
        [Test]
        public void Statuses_BurnTurret_ExplainsSeparately()
        {
            WagonPartData card = Find("fire_turret");
            Assert.AreEqual("맞힌 적에게\n화상을 건다", Plain(PartTooltipText.Effects(card, 1)));
            Assert.AreEqual("화상: 초당 피해 40%", Plain(PartTooltipText.Statuses(card, 1)));
        }

        // 레벨이 오르면 그 레벨의 수치를 쓴다
        [Test]
        public void BaseStats_HigherLevel_UsesLevelValues()
        {
            WagonPartData card = Find("engine");
            Assert.AreEqual("체력 20", Plain(PartTooltipText.BaseStats(card, 1)));
            Assert.AreEqual("체력 40", Plain(PartTooltipText.BaseStats(card, 3)));
        }

        // 병사를 주기로 뽑지 않는 용의 둥지는 체력만 쓴다
        [Test]
        public void BaseStats_DragonNest_ShowsOnlyHp()
        {
            Assert.AreEqual("체력 50", Plain(PartTooltipText.BaseStats(Find("dragon_nest"), 1)));
        }

        // 색·정렬 태그와 구역 사이 빈 줄을 뺀다
        private static string Plain(string text)
        {
            return Regex.Replace(text, "<[^>]*>", string.Empty);
        }

        // 카드 번호로 카드 에셋을 찾는다
        private static WagonPartData Find(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WagonPartData"))
            {
                WagonPartData card = AssetDatabase.LoadAssetAtPath<WagonPartData>(AssetDatabase.GUIDToAssetPath(guid));
                if (card.Id == id) return card;
            }
            return null;
        }
    }
}

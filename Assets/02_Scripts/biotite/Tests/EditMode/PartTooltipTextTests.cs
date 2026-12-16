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
            Assert.AreEqual("맞닿은 포탑·막사\n공격력 +50%\n\n대결 시작 시\n맞닿은 기물 체력 30% 잃음", Plain(PartTooltipText.Effects(Find("cursed_coin"), 1)));
        }

        // 효과에는 상태이상 이름만 쓰고 설명은 따로 쓴다
        [Test]
        public void Statuses_BurnTurret_ExplainsSeparately()
        {
            WagonPartData piece = Find("fire_turret");
            Assert.AreEqual("맞힌 적에게\n화상을 건다\n\n우리 기물이 화상을 5번 걸 때마다\n즉시 발동", Plain(PartTooltipText.Effects(piece, 1)));
            Assert.AreEqual("화상: 초당 피해 40%", Plain(PartTooltipText.Statuses(piece, 1)));
        }

        // 레벨이 오르면 그 레벨의 수치를 쓴다
        [Test]
        public void BaseStats_HigherLevel_UsesLevelValues()
        {
            WagonPartData piece = Find("engine");
            Assert.AreEqual("체력 20", Plain(PartTooltipText.BaseStats(piece, 1)));
            Assert.AreEqual("체력 40", Plain(PartTooltipText.BaseStats(piece, 3)));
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

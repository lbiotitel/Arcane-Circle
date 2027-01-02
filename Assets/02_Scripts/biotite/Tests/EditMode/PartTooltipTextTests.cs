using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UISystem;
using UnityEditor;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    public class PartTooltipTextTests
    {
        // 같은 때에 나오는 효과는 한 소제목으로 묶인다
        [Test]
        public void Effects_SameTrigger_MergesHeader()
        {
            Assert.AreEqual("대결 시작\n★ 포탑·막사 [attack] +50%\n우리 병사들 [hp] 10% 잃음", Write(PartTooltipText.Effects(Find("cursed_coin"))));
        }

        // 별 칸 막사를 보는 능력은 문구에 ★ 막사를 쓴다
        [TestCase("small_drum")]
        [TestCase("first_aid_tent")]
        [TestCase("battle_score")]
        [TestCase("black_altar")]
        [TestCase("deathblessing")]
        public void Line_StarBarracksAbility_ShowsStar(string id)
        {
            foreach (TriggerAbility ability in Find(id).Abilities) StringAssert.Contains("★", AbilityText.Line(ability));
        }

        // 후보 중 적에게 주는 효과가 섞인 무작위 능력은 받는 기물을 쓰지 않는다
        [Test]
        public void Line_MixedRandomAbility_HidesTarget()
        {
            string line = AbilityText.Line(Find("fortune_wheel").Abilities[0]);
            StringAssert.DoesNotContain("모든 포탑 3개", line);
        }

        // 부대가 나눠 받는 보호막은 우리 병사들이 받는다고 쓴다
        [Test]
        public void Line_SharedShield_NamesArmy()
        {
            StringAssert.Contains("우리 병사들 보호막 180", AbilityText.Line(Find("fortune_wheel").Abilities[0]));
        }

        // 누구를 고르는지 문구가 실제로 고르는 병사와 맞는다
        [TestCase("barrier_engineers", "맨 앞의 우리 병사 3명")]
        [TestCase("herbalists", "가장 많이 다친 우리 병사 1명")]
        [TestCase("rum_runners", "가장 많이 다친 우리 병사 2명")]
        [TestCase("mermaid_rifle", "가장 뒤의 적 병사")]
        public void Line_OrderedPick_NamesPickedUnits(string id, string expected)
        {
            StringAssert.Contains(expected, string.Join("\n", Find(id).AllAbilities.Select(ability => AbilityText.Line(ability))));
        }

        // 효과에는 상태이상 이름만 쓰고 설명은 따로 쓴다
        [Test]
        public void Statuses_BurnTurret_ExplainsSeparately()
        {
            PieceData piece = Find("fire_turret");
            Assert.AreEqual("명중\n[burn] 부여\n\n직접 [burn] ×8\n즉시 발동", Write(PartTooltipText.Effects(piece)));
            Assert.AreEqual("화상: 1초마다 최대 체력의 3%", Plain(PartTooltipText.Statuses(piece.Abilities)));
        }

        // 폭발은 고정 피해로 쓰고, 앞서 터진 폭발을 따르거나 병사가 자폭하면 비율로 쓴다
        [TestCase("firework_launcher", "(피해 50)")]
        [TestCase("fuse_line", "(피해 50%)")]
        [TestCase("suicide_imp_den", "(피해 300%)")]
        public void Line_Blast_ShowsFixedDamageOrRatio(string id, string expected)
        {
            StringAssert.Contains(expected, string.Join("\n", Find(id).AllAbilities.Select(ability => AbilityText.Line(ability))));
        }

        // 적을 수치가 없는 기물은 능력치 칸을 띄우지 않는다
        [Test]
        public void Blocks_Engine_HasNoStatBlock()
        {
            Assert.IsFalse(PartTooltipText.Blocks(Find("engine")).Exists(block => block.Kind == ETooltipBlock.Stat));
        }

        // 막사는 지원군이 몇 초마다 나오는지 적는다
        [Test]
        public void BaseStats_Barracks_ShowsReinforcement()
        {
            StringAssert.IsMatch(@"지원군 .*초마다 빈자리의 절반", Rows(PartTooltipText.BaseStats(Find("goblincamp"))));
        }

        // 지원군은 빈자리의 절반으로, 혼자 나오는 병사는 다시 나올 때까지의 시간으로 쓴다
        [TestCase(12f, 6, "12초마다 빈자리의 절반")]
        [TestCase(7.5f, 12, "7.5초마다 빈자리의 절반")]
        [TestCase(20f, 1, "쓰러지면 20~40초 뒤 다시")]
        public void Reinforcement_BySquad_WritesRule(float gap, int squad, string expected)
        {
            Assert.AreEqual(expected, PartTooltipText.Reinforcement(gap, squad));
        }

        // 평소에는 핵심 능력치만 보이고 나머지는 자세히 볼 때 나온다
        [TestCase("turret", ETooltipBlock.Stat, "공격력", "초당 공격")]
        [TestCase("goblincamp", ETooltipBlock.Stat, "병사")]
        [TestCase("goblincamp", ETooltipBlock.Unit, "체력", "공격력", "초당 공격")]
        public void Shorten_Stats_KeepsCoreRows(string id, ETooltipBlock kind, params string[] expected)
        {
            TooltipBlock block = PartTooltipText.Blocks(Find(id)).Single(found => found.Kind == kind);
            Assert.IsTrue(block.HasDetail);
            TooltipBlock brief = block.Shorten();
            string[] names = Plain(brief.Body).Split('\n').Select(name => Regex.Replace(name, @"\[\w+\]", string.Empty).Trim()).ToArray();
            CollectionAssert.AreEqual(expected, names);
            Assert.AreEqual(expected.Length, brief.Values.Split('\n').Length);
        }

        // 낱말 설명·받는 효과·합체는 자세히 볼 때만, 효과와 스킬은 늘 보인다
        [Test]
        public void Blocks_EveryPiece_HidesOnlyDetails()
        {
            ETooltipBlock[] details = { ETooltipBlock.Keyword, ETooltipBlock.Received, ETooltipBlock.Fusion };
            foreach (PieceData piece in All())
                foreach (TooltipBlock block in PartTooltipText.Blocks(piece)) Assert.AreEqual(!details.Contains(block.Kind) && !IsKeyword(block), block.IsShownBriefly, $"{piece.Id} {block.Title}");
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
            PieceData piece = Find("turret"), other = Find("engine"), third = Find("goblincamp"), result = Find("fire_turret");
            FusionRecipe[] recipes = { new FusionRecipe(new[] { other, piece }, result), new FusionRecipe(new[] { piece, other, third }, result), new FusionRecipe(new[] { other, third }, result) };
            Assert.AreEqual($"+ {other.DisplayName} → {result.DisplayName}\n+ {other.DisplayName} + {third.DisplayName} → {result.DisplayName}", Plain(PartTooltipText.Fusions(piece, recipes)));
        }

        // 같은 기물이 두 번 들어가면 하나만 뺀다
        [Test]
        public void Fusions_SameMaterialTwice_KeepsOne()
        {
            PieceData piece = Find("turret"), result = Find("fire_turret");
            Assert.AreEqual($"+ {piece.DisplayName} → {result.DisplayName}", Plain(PartTooltipText.Fusions(piece, new[] { new FusionRecipe(new[] { piece, piece }, result) })));
        }

        // 결과인 조합은 재료를 모두 쓴다
        [Test]
        public void Sources_Result_ListsMaterials()
        {
            PieceData first = Find("turret"), second = Find("engine"), result = Find("fire_turret");
            Assert.AreEqual($"{first.DisplayName} + {second.DisplayName}", PartTooltipText.Sources(result, new[] { new FusionRecipe(new[] { first, second }, result) }));
        }

        // 조합에 없는 기물은 빈 글이다
        [Test]
        public void FusionsAndSources_NoRecipe_Empty()
        {
            PieceData piece = Find("goblincamp");
            FusionRecipe[] recipes = { new FusionRecipe(new[] { Find("turret"), Find("engine") }, Find("fire_turret")) };
            Assert.AreEqual(string.Empty, PartTooltipText.Fusions(piece, recipes));
            Assert.AreEqual(string.Empty, PartTooltipText.Sources(piece, recipes));
        }

        // 막사는 병사가 지상인지 공중인지, 포탑은 때릴 수 있는 층을 앞에 쓴다
        [TestCase(EAttackLayer.Both, "혼합 포탑")]
        [TestCase(EAttackLayer.Ground, "대지 포탑")]
        [TestCase(EAttackLayer.Air, "대공 포탑")]
        public void SubLine_Layers_ShownBeforeKind(EAttackLayer layer, string expected)
        {
            BarracksPieceData camp = (BarracksPieceData)Find("goblincamp");
            StringAssert.EndsWith(camp.UnitData.Move == EUnitMove.Ground ? "지상 막사" : "공중 막사", PartTooltipText.SubLine(camp));
            TurretPieceData turret = ScriptableObject.CreateInstance<TurretPieceData>();
            SerializedObject serialized = new SerializedObject(turret);
            serialized.FindProperty("kind").intValue = (int)EPieceKind.Turret;
            serialized.FindProperty("attackLayer").enumValueIndex = (int)layer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.EndsWith(expected, PartTooltipText.SubLine(turret));
            Object.DestroyImmediate(turret);
        }

        // 포탑은 치명타가 0%여도 적는다
        [Test]
        public void BaseStats_Turret_AlwaysShowsCrit()
        {
            StringAssert.Contains("[crit] 치명타 0%", Rows(PartTooltipText.BaseStats(Find("fire_turret"))));
        }

        // 글에 나온 아이콘만 설명하고 상태이상은 수치를 덧붙인다
        [Test]
        public void Explain_BurnTurret_ListsOnlyShownIcons()
        {
            PieceData piece = Find("fire_turret");
            List<TooltipBlock> blocks = PartTooltipText.Blocks(piece);
            string text = Plain(blocks[blocks.Count - 1].Body);
            StringAssert.StartsWith("[burn] 화상  시간이 지나며 피해를 입는다 (1초마다 최대 체력의 3%)", text);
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
            foreach (PieceData piece in All()) StringAssert.DoesNotContain("공격 속도", Write(PartTooltipText.Effects(piece)) + SkillsOf(piece), piece.Id);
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

        // 병사가 하는 일은 병사 스킬에, 막사가 하는 일은 막사 효과에 쓴다
        [Test]
        public void Blocks_SpearBarracks_SplitsSkillFromPiece()
        {
            const string SKILL = "첫 공격";
            const string PIECE_EFFECT = "부대 +1명";
            List<TooltipBlock> blocks = PartTooltipText.Blocks(Find("spear_barracks"));
            string skill = Plain(blocks.First(block => block.Kind == ETooltipBlock.Skill).Body);
            string effects = Write(blocks.Where(block => block.Kind == ETooltipBlock.Effect).ToList());
            StringAssert.Contains(SKILL, skill);
            StringAssert.DoesNotContain(PIECE_EFFECT, skill);
            StringAssert.Contains(PIECE_EFFECT, effects);
            StringAssert.DoesNotContain(SKILL, effects);
        }

        // 막사 데이터에는 자기 병사가 일으키는 사건의 능력이 남아 있지 않다 (별 칸 기물에 거는 것은 뺀다)
        [Test]
        public void Abilities_EveryBarracks_KeepsNoUnitSkill()
        {
            ETrigger[] unitTriggers = { ETrigger.Fired, ETrigger.UnitDied, ETrigger.Hit, ETrigger.Killed, ETrigger.Charged, ETrigger.Clashed, ETrigger.UnitTick, ETrigger.UnitHalved };
            foreach (PieceData piece in All().Where(piece => piece is BarracksPieceData))
                foreach (TriggerAbility ability in piece.Abilities)
                    Assert.IsFalse(ability.TriggerSide == ETriggerSide.Ours && ability.TriggerArea == ENeighborArea.Self && ability.TargetArea != ENeighborArea.Star && unitTriggers.Contains(ability.Trigger), piece.Id);
        }

        // 놓은 기물은 판마다 쌓인 지금 값을 함께 쓴다
        [TestCase("swift_runestone", "+1.5% (판마다 누적, 지금 +4.5%)")]
        [TestCase("sprout_runestone", "+3% (판마다 누적, 지금 +9%)")]
        public void Effects_GrownRune_ShowsCurrentValue(string id, string expected)
        {
            CastleLayout layout = new CastleLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(4, 4), new EffectBank());
            Assert.IsTrue(layout.TryRestore(Find(id), Vector2Int.zero, 0, 3));
            PlacedPart rune = layout.Placed[0];
            StringAssert.Contains(expected, Write(PartTooltipText.Effects(rune.Data, layout.EffectBank.Of(rune), layout.Board)));
            StringAssert.DoesNotContain("지금", Write(PartTooltipText.Effects(rune.Data)));
        }

        // 개수를 세는 효과는 놓은 자리에서 센 지금 값을 함께 쓴다
        [Test]
        public void Effects_CountedBoost_ShowsCurrentValue()
        {
            CastleLayout layout = new CastleLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(4, 4), new EffectBank());
            Assert.IsTrue(layout.TryRestore(Find("smith_tongs"), new Vector2Int(2, 2), 0));
            PlacedPart tongs = layout.Placed[0];
            StringAssert.Contains("지금 0%", Write(PartTooltipText.Effects(tongs.Data, layout.EffectBank.Of(tongs), layout.Board)));
            Assert.IsTrue(layout.TryRestore(Find("fire_turret"), tongs.Position + tongs.Stars[0], 0));
            StringAssert.Contains("지금 +5%", Write(PartTooltipText.Effects(tongs.Data, layout.EffectBank.Of(tongs), layout.Board)));
        }

        // 골드는 몇 판마다인지와 이긴 대결만인지를 소제목에 쓴다
        [TestCase("Cargo", "매 판\n골드 +1")]
        [TestCase("CoinChest", "2판마다\n골드 +1")]
        [TestCase("MobileVault", "매 판 (이긴 대결만)\n골드 +2")]
        public void Effects_GoldPiece_ShowsWhenPaid(string asset, string expected)
        {
            PieceData piece = AssetDatabase.LoadAssetAtPath<PieceData>($"Assets/05_ScriptableObjects/Pieces/Part_{asset}.asset");
            StringAssert.Contains(expected, Write(PartTooltipText.Effects(piece)));
        }

        // 아이콘이 없는 상태이상은 데이터의 설명을 쓴다
        [Test]
        public void Explain_EveryInflictedStatus_IsDescribed()
        {
            foreach (PieceData piece in All())
            {
                string keywords = Keywords(piece);
                foreach (string line in PartTooltipText.Statuses(piece.AllAbilities.ToList()).Split('\n'))
                    if (line.Length > 0) StringAssert.Contains(line.Substring(0, line.IndexOf(": ")) + "  ", keywords, piece.Id);
            }
        }

        // 어떤 기물이든 효과에 나온 아이콘은 모두 설명한다
        [Test]
        public void Explain_EveryPiece_CoversAllShownIcons()
        {
            foreach (PieceData piece in All())
            {
                string keywords = Keywords(piece);
                foreach (Match icon in Regex.Matches(Write(PartTooltipText.Effects(piece)) + SkillsOf(piece), @"\[\w+\]")) StringAssert.Contains(icon.Value, keywords, piece.Id);
            }
        }

        // 이웃이 주는 보너스는 준 기물 이름과 함께 쓴다
        [Test]
        public void Blocks_PlacedNextToGiver_ListsReceived()
        {
            string received = ReceivedFrom("cursed_coin");
            StringAssert.Contains("[attack] +50%", received);
        }

        // 별 칸에 놓은 기물이 능력으로 주는 강화도 받는 효과에 쓴다
        [Test]
        public void Blocks_PlacedNextToAbilityGiver_ListsReceivedAbility()
        {
            string received = ReceivedFrom("flame_anvil");
            StringAssert.Contains("불꽃 모루", received);
            StringAssert.Contains("+6%", received);
        }

        // 막사의 병사에게 주는 효과는 별 칸 막사의 툴팁에만 나온다
        [TestCase("straw_wall")]
        [TestCase("ale_cellar")]
        public void Blocks_BarracksUnitsTarget_ListsOnlyOnStarBarracks(string giverId)
        {
            StringAssert.Contains(Find(giverId).DisplayName, ReceivedBy("shanty_singers", giverId, true));
            Assert.IsEmpty(ReceivedBy("shanty_singers", giverId, false));
        }

        // 막사의 병사에게만 주는 효과는 별 칸에 놓인 포탑의 툴팁에 나오지 않는다
        [Test]
        public void Blocks_BarracksUnitsTarget_SkipsStarTurret()
        {
            Assert.IsEmpty(ReceivedBy("turret", "straw_wall", true));
        }

        // 부대 전체가 받는 효과는 기물마다 적지 않는다
        [TestCase("turret")]
        [TestCase("shanty_singers")]
        public void Blocks_WholeArmyTarget_ListsNothing(string receiverId)
        {
            Assert.IsEmpty(ReceivedBy(receiverId, "flower_spring", true));
        }

        // 주는 기물의 첫 별 칸이나 먼 구석에 받는 기물을 놓고, 그 툴팁의 받는 효과 글을 읽는다 (없으면 빈 글)
        private static string ReceivedBy(string receiverId, string giverId, bool isOnStar)
        {
            const int SIZE = 15;   // 먼 구석이 별 칸에 닿지 않는 바닥판 크기 (칸)
            Vector2Int center = new Vector2Int(SIZE / 2, SIZE / 2);
            PieceData giver = Find(giverId);
            CastleLayout layout = new CastleLayout(new Vector2Int(SIZE, SIZE), new RectInt(0, 0, SIZE, SIZE), center, new EffectBank());
            Assert.IsTrue(layout.TryRestore(giver, center, 0));
            Vector2Int position = isOnStar ? center + giver.GetStars(0, false)[0] : Vector2Int.zero;
            PlacedPart receiver = new PlacedPart(Find(receiverId), position, 0);
            ((List<PlacedPart>)layout.Placed).Add(receiver);   // 큰 막사가 주는 기물과 겹쳐도 놓는다
            return Plain(string.Concat(PartTooltipText.Blocks(layout, receiver, null).Where(block => block.Kind == ETooltipBlock.Received).Select(block => block.Body)));
        }

        // 첫 별 칸이 포탑에 오게 기물을 놓고, 포탑 툴팁의 받는 효과 글을 읽는다
        private static string ReceivedFrom(string giverId)
        {
            Vector2Int center = new Vector2Int(2, 2);
            PieceData giver = Find(giverId);
            CastleLayout layout = new CastleLayout(new Vector2Int(5, 5), new RectInt(0, 0, 5, 5), new Vector2Int(4, 4), new EffectBank());
            Assert.IsTrue(layout.TryRestore(Find("turret"), center, 0));
            Assert.IsTrue(layout.TryRestore(giver, center - giver.GetStars(0, false)[0], 0));
            return Plain(PartTooltipText.Blocks(layout, layout.Placed[0], null).First(block => block.Kind == ETooltipBlock.Received).Body);
        }

        // 기물 툴팁의 설명 구역 글
        private static string Keywords(PieceData piece)
        {
            return Plain(string.Concat(PartTooltipText.Blocks(piece).Where(IsKeyword).Select(block => block.Body)));
        }

        // 기물이나 병사 스킬의 설명 구역인지
        private static bool IsKeyword(TooltipBlock block)
        {
            return block.Kind == ETooltipBlock.Keyword || (block.Kind == ETooltipBlock.Skill && block.Title.Length == 0);
        }

        // 막사의 병사 스킬 글, 막사가 아니면 빈 글
        private static string SkillsOf(PieceData piece)
        {
            return piece is BarracksPieceData { UnitData: UnitData unitData } ? Plain(PartTooltipText.Skills(unitData, piece)) : string.Empty;
        }

        // 모든 기물 에셋
        private static List<PieceData> All()
        {
            return AssetDatabase.FindAssets("t:PieceData").Select(guid => AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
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
        private static PieceData Find(string id)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData"))
            {
                PieceData piece = AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece.Id == id) return piece;
            }
            return null;
        }
    }
}

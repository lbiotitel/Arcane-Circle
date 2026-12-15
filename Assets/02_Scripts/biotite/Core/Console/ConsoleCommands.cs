using System;
using System.Collections.Generic;
using System.Globalization;
using Enemies;
using Currencies;
using Items;
using Relics;
using RunSystem;
using Skills;
using Stats;
using UnityEngine;
using WagonSystem;

// 콘솔 명령어 정의, 새 명령어는 Register에 한 줄 추가하고 실행 메서드를 만든다
public static class ConsoleCommands
{
    private const int MAX_SPAWN_COUNT = 20;      // 한 번에 생성할 수 있는 최대 수량
    private const float SPAWN_DISTANCE = 1.5f;   // 시점 앞 생성 거리 (m)
    private const float SPAWN_SPACING = 0.4f;    // 여러 개를 옆으로 늘어놓는 간격 (m)
    private const int MAX_LOOT_COUNT = 999;      // 한 번에 넣을 수 있는 최대 전리품 수량

    private static readonly Dictionary<EStatType, StatModifier> consoleModifiers = new Dictionary<EStatType, StatModifier>();   // 스탯별로 콘솔이 건 보정 모디파이어

    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    /// <param name="console">명령어를 등록할 콘솔</param>
    public static void Register(ConsoleSystem console)
    {
        console.Register("Add Gold", "Add Gold <수량>", AddGold);
        console.Register("Add Essence", "Add Essence <수량>", AddEssence);
        console.Register("Add Ticket", "Add Ticket <수량>", AddTicket);
        console.Register("Learn All Skills", "Learn All Skills", LearnAllSkills);
        console.Register("Learn Skill", "Learn Skill <스킬 id>", LearnSkill, SkillIds);
        console.Register("Spawn Item", "Spawn Item <아이템 id> [수량]", SpawnItem, ItemIds);
        console.Register("Add All Relics", "Add All Relics", AddAllRelics);
        console.Register("Remove Relic", "Remove Relic <유물 id>", RemoveRelic, OwnedRelicIds);
        console.Register("Remove All Relics", "Remove All Relics", RemoveAllRelics);
        console.Register("Set Stat", "Set Stat <스탯 이름> <값>", SetStat, StatNames);
        console.Register("Allocate All Nodes", "Allocate All Nodes", AllocateAllNodes);
        console.Register("Set Time", "Set Time <시각 0~24>", SetTime);
        console.Register("Skip Day", "Skip Day", SkipDay);
        console.Register("Add Loot", "Add Loot <전리품 id> [수량]", AddLoot, LootIds);
        console.Register("Add All Loot", "Add All Loot [수량]", AddAllLoot);
        console.Register("Add All Card", "Add All Card", AddAllCard);
    }

    /// <summary>하루 시각을 바꾼다.</summary>
    /// <param name="args">[시각 0~24]</param>
    /// <returns>결과 메시지</returns>
    private static string SetTime(string[] args)
    {
        if (args.Length != 1
            || !float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float hour)
            || hour < 0f || hour > 24f)
        {
            return "사용법: Set Time <시각 0~24>";
        }
        DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
        if (cycle == null) return "이 씬에 낮밤 주기가 없음";
        cycle.SetHour(hour);
        return $"시각 {hour:0.##}시로 바꿈";
    }

    /// <summary>하루를 넘긴다 (지난 날 수 +1, 하루 끝 이벤트 발생).</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string SkipDay(string[] args)
    {
        if (args.Length != 0) return "사용법: Skip Day";
        DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
        if (cycle == null) return "이 씬에 낮밤 주기가 없음";
        cycle.SkipDay();
        return $"하루를 넘김 (지난 날 {cycle.DaysPassed}일)";
    }

    /// <summary>자동완성용 전리품 id 목록을 만든다.</summary>
    /// <returns>로드된 전리품 id</returns>
    private static IEnumerable<string> LootIds()
    {
        foreach (LootData loot in Managers.Resource.GetAll<LootData>())
        {
            yield return loot.Id;
        }
    }

    /// <summary>수량 인자를 읽는다. 없으면 1이다.</summary>
    /// <param name="args">인자 목록</param>
    /// <param name="index">수량 인자 위치</param>
    /// <param name="count">읽은 수량</param>
    /// <returns>올바른 수량인지</returns>
    private static bool TryParseLootCount(string[] args, int index, out int count)
    {
        count = 1;
        if (args.Length <= index) return true;
        return int.TryParse(args[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) && count >= 1 && count <= MAX_LOOT_COUNT;
    }

    /// <summary>id가 같은 전리품을 정산된 보관함에 바로 넣는다.</summary>
    /// <param name="args">[전리품 id, 수량(생략하면 1)]</param>
    /// <returns>결과 메시지</returns>
    private static string AddLoot(string[] args)
    {
        if (args.Length < 1 || args.Length > 2 || !TryParseLootCount(args, 1, out int count))
        {
            return $"사용법: Add Loot <전리품 id> [수량 1~{MAX_LOOT_COUNT}]";
        }
        foreach (LootData loot in Managers.Resource.GetAll<LootData>())
        {
            if (!string.Equals(loot.Id, args[0], StringComparison.OrdinalIgnoreCase)) continue;
            Managers.Player.Loot.Add(loot, count);
            return $"{loot.DisplayName}({loot.Id}) +{count} → {Managers.Player.Loot.Get(loot)}개";
        }
        return $"'{args[0]}' id의 전리품이 없음";
    }

    /// <summary>모든 전리품을 정산된 보관함에 수량만큼 넣는다.</summary>
    /// <param name="args">[수량(생략하면 1)]</param>
    /// <returns>결과 메시지</returns>
    private static string AddAllLoot(string[] args)
    {
        if (args.Length > 1 || !TryParseLootCount(args, 0, out int count))
        {
            return $"사용법: Add All Loot [수량 1~{MAX_LOOT_COUNT}]";
        }
        int kinds = 0;
        foreach (LootData loot in Managers.Resource.GetAll<LootData>())
        {
            Managers.Player.Loot.Add(loot, count);
            kinds++;
        }
        return $"전리품 {kinds}종을 {count}개씩 넣음";
    }

    /// <summary>계약한 종족의 카드를 종류별로 한 장씩 창고에 넣는다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string AddAllCard(string[] args)
    {
        if (args.Length != 0) return "사용법: Add All Card";
        RunnerController runner = UnityEngine.Object.FindFirstObjectByType<RunnerController>();
        if (runner == null) return "판 진행 중이 아님 (RunScene에서만 쓸 수 있음)";
        RunContext context = runner.Context;
        HashSet<WagonPartData> given = new HashSet<WagonPartData>();
        foreach (WagonPartData card in context.Deck.Cards)
            if (card.Faction == context.Faction && given.Add(card)) context.Layout.AddToStorage(card);
        return $"{EquipmentText.FactionName(context.Faction)} 카드 {given.Count}장을 창고에 넣음";
    }

    /// <summary>남은 랭크 비용만큼 정수를 주고 시작 노드부터 연결 순서대로 모든 노드를 최대 랭크까지 찍는다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string AllocateAllNodes(string[] args)
    {
        if (args.Length != 0) return "사용법: Allocate All Nodes";
        InGameController game = UnityEngine.Object.FindFirstObjectByType<InGameController>();
        if (game == null || game.SkillTree == null) return "이 씬에 스킬 트리가 없음";
        SkillTree.SkillTreeRuntime tree = game.SkillTree;
        double cost = 0d;
        foreach (SkillTree.SkillTreeNode node in tree.Asset.nodes)
        {
            cost += tree.GetCostToMax(node.id);
        }
        Managers.Player.Currency.Add(ECurrencyType.Essence, cost);
        int count = 0;
        bool progressed = true;
        while (progressed)   // 더 올릴 랭크가 없을 때까지 반복
        {
            progressed = false;
            foreach (SkillTree.SkillTreeNode node in tree.Asset.nodes)
            {
                if (tree.TryAllocate(node.id))
                {
                    count++;
                    progressed = true;
                }
            }
        }
        return $"랭크 {count}번 올림 (정수 {NumberFormatter.ToKorean(cost)} 지급)";
    }

    /// <summary>자동완성용 스킬 id 목록을 만든다.</summary>
    /// <returns>로드된 스킬 id</returns>
    private static IEnumerable<string> SkillIds()
    {
        foreach (SkillData skill in Managers.Resource.GetAll<SkillData>())
        {
            yield return skill.Id;
        }
    }

    /// <summary>자동완성용 아이템 id 목록을 만든다.</summary>
    /// <returns>로드된 아이템 id와 전체 유물 id</returns>
    private static IEnumerable<string> ItemIds()
    {
        foreach (ItemData item in Managers.Resource.GetAll<ItemData>())
        {
            yield return item.Id;
        }
        foreach (RelicData relic in HoonManagers.Relics.All)
        {
            yield return relic.Id;
        }
    }

    /// <summary>자동완성용 가진 유물 id 목록을 만든다.</summary>
    /// <returns>가진 유물 id</returns>
    private static IEnumerable<string> OwnedRelicIds()
    {
        foreach (RelicData relic in HoonManagers.Relics.Owned)
        {
            yield return relic.Id;
        }
    }

    /// <summary>로드된 아이템과 유물에서 id가 같은 아이템을 찾는다.</summary>
    /// <param name="id">아이템 id (대소문자 무시)</param>
    /// <returns>찾은 아이템, 없으면 null</returns>
    private static ItemData FindItem(string id)
    {
        foreach (ItemData item in Managers.Resource.GetAll<ItemData>())
        {
            if (string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase)) return item;
        }
        foreach (RelicData relic in HoonManagers.Relics.All)   // 유물은 데이터베이스로만 로드된다
        {
            if (string.Equals(relic.Id, id, StringComparison.OrdinalIgnoreCase)) return relic;
        }
        return null;
    }

    /// <summary>아직 없는 유물을 모두 얻는다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string AddAllRelics(string[] args)
    {
        int count = 0;
        foreach (RelicData relic in HoonManagers.Relics.All)
        {
            if (HoonManagers.Relics.Acquire(relic)) count++;
        }
        return $"유물 {count}개를 새로 얻음 (총 {HoonManagers.Relics.Owned.Count}개)";
    }

    /// <summary>id가 같은 가진 유물을 지운다 (효과 해제·진열장에서 치움).</summary>
    /// <param name="args">[유물 id]</param>
    /// <returns>결과 메시지</returns>
    private static string RemoveRelic(string[] args)
    {
        if (args.Length != 1) return "사용법: Remove Relic <유물 id>";
        if (!(FindItem(args[0]) is RelicData relic)) return $"'{args[0]}' id의 유물이 없음";
        return HoonManagers.Relics.Remove(relic)
            ? $"{relic.DisplayName}({relic.Id})을(를) 지움"
            : $"{relic.DisplayName}({relic.Id})은(는) 가지고 있지 않은 유물";
    }

    /// <summary>가진 유물을 모두 지운다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string RemoveAllRelics(string[] args)
    {
        List<RelicData> owned = new List<RelicData>(HoonManagers.Relics.Owned);
        foreach (RelicData relic in owned)
        {
            HoonManagers.Relics.Remove(relic);
        }
        return $"유물 {owned.Count}개를 지움";
    }

    /// <summary>자동완성용 스탯 이름 목록을 만든다.</summary>
    /// <returns>None을 뺀 스탯 이름</returns>
    private static IEnumerable<string> StatNames()
    {
        foreach (string name in Enum.GetNames(typeof(EStatType)))
        {
            if (name != nameof(EStatType.None)) yield return name;
        }
    }

    /// <summary>플레이어 스탯의 최종값을 지정한 값으로 맞춘다. 마나는 현재값을, 그 외는 보정 모디파이어로 맞춘다.</summary>
    /// <param name="args">[스탯 이름, 값]</param>
    /// <returns>결과 메시지</returns>
    private static string SetStat(string[] args)
    {
        if (args.Length != 2
            || !Enum.TryParse(args[0], true, out EStatType type)
            || type == EStatType.None
            || !Enum.IsDefined(typeof(EStatType), type)
            || !double.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            || double.IsNaN(value)
            || double.IsInfinity(value))
        {
            string[] names = Enum.GetNames(typeof(EStatType));
            return $"사용법: Set Stat <스탯 이름> <값>\n스탯: {string.Join(", ", names, 1, names.Length - 1)}";
        }
        Player player = UnityEngine.Object.FindFirstObjectByType<Player>();
        if (player == null || player.Stats == null) return "플레이어가 없음";
        StatContainer stats = player.Stats;
        double before = stats.GetValue(type);
        if (consoleModifiers.TryGetValue(type, out StatModifier previous))
        {
            stats.RemoveModifier(type, previous);
            consoleModifiers.Remove(type);
        }
        double baseline = stats.GetValue(type);
        StatModifier probe = new StatModifier(1d, EStatModType.Flat);
        stats.AddModifier(type, probe);
        double slope = stats.GetValue(type) - baseline;   // Flat 1이 최종값을 바꾸는 양
        stats.RemoveModifier(type, probe);
        if (slope == 0d) return $"{type}은(는) 값을 바꿀 수 없음 (상한·하한에 걸렸거나 등록되지 않은 스탯, 현재 {stats.GetValue(type)})";
        StatModifier modifier = new StatModifier((value - baseline) / slope, EStatModType.Flat);
        stats.AddModifier(type, modifier);
        consoleModifiers[type] = modifier;
        return $"{type}: {before} → {stats.GetValue(type)}";
    }

    /// <summary>마법서에 연결된 모든 스킬을 익힌다 (적 전용 스킬은 제외).</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string LearnAllSkills(string[] args)
    {
        int count = 0;
        foreach (Items.SpellBookData book in Managers.Resource.GetAll<Items.SpellBookData>())
        {
            if (Managers.Player.Skills.TryLearn(book.Skill))
            {
                count++;
            }
        }
        return $"스킬 {count}개를 새로 익힘 (총 {Managers.Player.Skills.Learned.Count}개)";
    }

    /// <summary>id가 같은 스킬 데이터를 찾아 익힌다.</summary>
    /// <param name="args">[스킬 id]</param>
    /// <returns>결과 메시지</returns>
    private static string LearnSkill(string[] args)
    {
        if (args.Length != 1)
        {
            return "사용법: Learn Skill <스킬 id>";
        }
        foreach (SkillData skill in Managers.Resource.GetAll<SkillData>())
        {
            if (string.Equals(skill.Id, args[0], StringComparison.OrdinalIgnoreCase))
            {
                return Managers.Player.Skills.TryLearn(skill)
                    ? $"{skill.DisplayName}({skill.Id})을(를) 익힘"
                    : $"{skill.DisplayName}({skill.Id})은(는) 이미 익힌 스킬";
            }
        }
        return $"'{args[0]}' id의 스킬이 없음";
    }

    /// <summary>id가 같은 아이템을 수량만큼 플레이어 앞에 옆으로 늘어놓아 생성한다. 유물은 생성하지 않고 바로 얻는다.</summary>
    /// <param name="args">[아이템 id, 수량(생략하면 1)]</param>
    /// <returns>결과 메시지</returns>
    private static string SpawnItem(string[] args)
    {
        int count = 1;
        if (args.Length < 1 || args.Length > 2
            || (args.Length == 2 && (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out count)
                                     || count < 1 || count > MAX_SPAWN_COUNT)))
        {
            return $"사용법: Spawn Item <아이템 id> [수량 1~{MAX_SPAWN_COUNT}]";
        }
        ItemData item = FindItem(args[0]);
        if (item == null)
        {
            return $"'{args[0]}' id의 아이템이 없음";
        }
        if (item is RelicData relic)   // 유물은 월드 물건이 아니라 보유로 얻는다
        {
            return HoonManagers.Relics.Acquire(relic)
                ? $"{relic.DisplayName}({relic.Id}) 획득"
                : $"{relic.DisplayName}({relic.Id})은(는) 이미 가진 유물";
        }
        if (item.Prefab == null)
        {
            return $"{item.DisplayName}({item.Id})에 프리팹이 없음";
        }
        Player player = UnityEngine.Object.FindFirstObjectByType<Player>();
        if (player == null)
        {
            return "플레이어가 없음";
        }
        Transform view = player.PlayerCamera.CameraTransform;
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;   // 위아래를 봐도 수평 앞에 둔다
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 center = view.position + forward * SPAWN_DISTANCE;
        for (int i = 0; i < count; i++)
        {
            Vector3 position = center + right * ((i - (count - 1) * 0.5f) * SPAWN_SPACING);
            GameObject spawned = UnityEngine.Object.Instantiate(item.Prefab, position, Quaternion.LookRotation(forward));
            if (spawned.TryGetComponent(out PickableItem pickable))
            {
                pickable.Init(item);
            }
        }
        return $"{item.DisplayName}({item.Id}) {count}개 생성";
    }

    /// <summary>골드를 더한다.</summary>
    /// <param name="args">[수량]</param>
    /// <returns>결과 메시지</returns>
    private static string AddGold(string[] args)
    {
        return AddCurrency(ECurrencyType.Gold, args);
    }

    /// <summary>정수를 더한다.</summary>
    /// <param name="args">[수량]</param>
    /// <returns>결과 메시지</returns>
    private static string AddEssence(string[] args)
    {
        return AddCurrency(ECurrencyType.Essence, args);
    }

    /// <summary>슬롯머신 티켓을 더한다.</summary>
    /// <param name="args">[수량]</param>
    /// <returns>결과 메시지</returns>
    private static string AddTicket(string[] args)
    {
        return AddCurrency(ECurrencyType.Ticket, args);
    }

    /// <summary>수량을 파싱해 재화를 더한다. 0 이하나 숫자가 아니면 사용법을 반환한다.</summary>
    /// <param name="type">더할 재화 종류</param>
    /// <param name="args">[수량]</param>
    /// <returns>결과 메시지</returns>
    private static string AddCurrency(ECurrencyType type, string[] args)
    {
        if (args.Length != 1
            || !double.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double amount)
            || amount <= 0d
            || double.IsInfinity(amount))
        {
            return $"사용법: Add {type} <0보다 큰 수량>";
        }
        Managers.Player.Currency.Add(type, amount);
        return $"{type} +{amount} → {Managers.Player.Currency.Get(type)}";
    }
}

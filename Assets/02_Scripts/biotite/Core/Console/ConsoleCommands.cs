using System;
using System.Globalization;
using Breakables;
using Currencies;
using Items;
using Skills;
using UnityEngine;

// 콘솔 명령어 정의, 새 명령어는 Register에 한 줄 추가하고 실행 메서드를 만든다
public static class ConsoleCommands
{
    private const int MAX_SPAWN_COUNT = 20;      // 한 번에 생성할 수 있는 최대 수량
    private const float SPAWN_DISTANCE = 1.5f;   // 시점 앞 생성 거리 (m)
    private const float SPAWN_SPACING = 0.4f;    // 여러 개를 옆으로 늘어놓는 간격 (m)

    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    /// <param name="console">명령어를 등록할 콘솔</param>
    public static void Register(ConsoleSystem console)
    {
        console.Register("Add Gold", "Add Gold <수량>", AddGold);
        console.Register("Add Essence", "Add Essence <수량>", AddEssence);
        console.Register("Learn All Skills", "Learn All Skills", LearnAllSkills);
        console.Register("Learn Skill", "Learn Skill <스킬 id>", LearnSkill);
        console.Register("Spawn Item", "Spawn Item <아이템 id> [수량]", SpawnItem);
        console.Register("Next", "Next", NextStage);
        console.Register("Prev", "Prev", PrevStage);
    }

    /// <summary>부술 대상을 다음 단계로 바꾼다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string NextStage(string[] args)
    {
        return ChangeStage(1);
    }

    /// <summary>부술 대상을 이전 단계로 바꾼다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string PrevStage(string[] args)
    {
        return ChangeStage(-1);
    }

    /// <summary>스포너의 단계를 delta만큼 옮긴다.</summary>
    /// <param name="delta">옮길 칸 수 (+1 다음, -1 이전)</param>
    /// <returns>결과 메시지</returns>
    private static string ChangeStage(int delta)
    {
        BreakableSpawner spawner = UnityEngine.Object.FindFirstObjectByType<BreakableSpawner>();
        if (spawner == null)
        {
            return "이 씬에 BreakableSpawner가 없습니다";
        }
        int stage = spawner.CurrentStage + delta;
        if (!spawner.SetStage(stage))
        {
            return delta > 0 ? "마지막 단계입니다" : "첫 단계입니다";
        }
        return $"{stage}단계: {spawner.CurrentData.DisplayName}";
    }

    /// <summary>로드된 모든 스킬 데이터를 익힌다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string LearnAllSkills(string[] args)
    {
        int count = 0;
        foreach (SkillData skill in Managers.Resource.GetAll<SkillData>())
        {
            if (Managers.Player.Skills.TryLearn(skill))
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

    /// <summary>id가 같은 아이템을 수량만큼 플레이어 앞에 옆으로 늘어놓아 생성한다.</summary>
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
        ItemData item = null;
        foreach (ItemData candidate in Managers.Resource.GetAll<ItemData>())
        {
            if (string.Equals(candidate.Id, args[0], StringComparison.OrdinalIgnoreCase))
            {
                item = candidate;
                break;
            }
        }
        if (item == null)
        {
            return $"'{args[0]}' id의 아이템이 없음";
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

using System;
using System.Globalization;
using Currencies;
using Skills;

// 콘솔 명령어 정의, 새 명령어는 Register에 한 줄 추가하고 실행 메서드를 만든다
public static class ConsoleCommands
{
    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    /// <param name="console">명령어를 등록할 콘솔</param>
    public static void Register(ConsoleSystem console)
    {
        console.Register("Add Gold", "Add Gold <수량>", AddGold);
        console.Register("Add Essence", "Add Essence <수량>", AddEssence);
        console.Register("Learn All Skills", "Learn All Skills", LearnAllSkills);
        console.Register("Learn Skill", "Learn Skill <스킬 id>", LearnSkill);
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

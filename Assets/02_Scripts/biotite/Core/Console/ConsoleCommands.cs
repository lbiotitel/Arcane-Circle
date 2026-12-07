using System.Globalization;
using Currencies;

// 콘솔 명령어 정의, 새 명령어는 Register에 한 줄 추가하고 실행 메서드를 만든다
public static class ConsoleCommands
{
    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    /// <param name="console">명령어를 등록할 콘솔</param>
    public static void Register(ConsoleSystem console)
    {
        console.Register("Add Gold", "Add Gold <수량>", AddGold);
        console.Register("Add Essence", "Add Essence <수량>", AddEssence);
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
        Managers.Currency.Add(type, amount);
        return $"{type} +{amount} → {Managers.Currency.Get(type)}";
    }
}

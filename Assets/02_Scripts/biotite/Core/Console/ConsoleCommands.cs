using System.Collections.Generic;
using System.Globalization;
using Currencies;
using RunSystem;
using UnityEngine;
using WagonSystem;

// 콘솔 명령어 정의, 새 명령어는 Register에 한 줄 추가하고 실행 메서드를 만든다
public static class ConsoleCommands
{
    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    /// <param name="console">명령어를 등록할 콘솔</param>
    public static void Register(ConsoleSystem console)
    {
        console.Register("Add Gold", "Add Gold <수량>", AddGold);
        console.Register("Add Ticket", "Add Ticket <수량>", AddTicket);
        console.Register("Add All Piece", "Add All Piece", AddAllPiece);
    }

    /// <summary>계약한 종족의 기물을 종류별로 하나씩 창고에 넣는다.</summary>
    /// <param name="args">없음</param>
    /// <returns>결과 메시지</returns>
    private static string AddAllPiece(string[] args)
    {
        if (args.Length != 0) return "사용법: Add All Piece";
        RunnerController runner = UnityEngine.Object.FindFirstObjectByType<RunnerController>();
        if (runner == null) return "판 진행 중이 아님 (RunScene에서만 쓸 수 있음)";
        RunContext context = runner.Context;
        HashSet<WagonPartData> given = new HashSet<WagonPartData>();
        foreach (WagonPartData piece in context.Deck.Pieces)
            if (piece.Faction == context.Faction && given.Add(piece)) context.Layout.AddToStorage(piece);
        return $"{EquipmentText.FactionName(context.Faction)} 기물 {given.Count}개를 창고에 넣음";
    }

    /// <summary>골드를 더한다.</summary>
    /// <param name="args">[수량]</param>
    /// <returns>결과 메시지</returns>
    private static string AddGold(string[] args)
    {
        return AddCurrency(ECurrencyType.Gold, args);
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

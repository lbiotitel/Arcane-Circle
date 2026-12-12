using System;
using Stats;
using Stats.UI;
using UnityEngine;

// 스탯 컨테이너와 스탯 패널을 잇는다: 클래스와 스탯 줄을 정해 그리고, 스탯 변경 → 값 글자 갱신
public class StatPresenter : IDisposable
{
    // 패널 한 줄: 스탯, 표시 이름, 값 글자 형식
    private readonly struct Row
    {
        public readonly EStatType Type;
        public readonly string Label;
        public readonly Func<double, string> Format;

        /// <summary>줄 정보를 만든다.</summary>
        /// <param name="type">스탯</param>
        /// <param name="label">표시 이름</param>
        /// <param name="format">값 글자 형식</param>
        public Row(EStatType type, string label, Func<double, string> format)
        {
            Type = type;
            Label = label;
            Format = format;
        }
    }

    private static readonly Func<double, string> Plain = value => $"{value:0.##}";
    private static readonly Func<double, string> Multiplier = value => $"×{value:0.00}";
    private static readonly Func<double, string> Percent = value => $"{value * 100d:0.#}%";

    private static readonly (string title, Row[] rows)[] Groups =
    {
        ("생존", new[]
        {
            new Row(EStatType.MaxHp, "최대 체력", Plain),
            new Row(EStatType.HpRegen, "체력 재생", value => $"{value:0.##}/초"),
        }),
        ("공격", new[]
        {
            new Row(EStatType.Attack, "공격력", Plain),
            new Row(EStatType.Damage, "피해", Multiplier),
            new Row(EStatType.AttackSpeed, "공격 속도", value => $"{value:0.##}회/초"),
            new Row(EStatType.CooldownAcceleration, "평타당 스킬 충전", Multiplier),
            new Row(EStatType.CritChance, "치명타 확률", Percent),
            new Row(EStatType.CritDamage, "치명타 피해", Multiplier),
        }),
        ("속성", new[]
        {
            new Row(EStatType.AllElementDamage, "전 속성", Multiplier),
            new Row(EStatType.FireDamage, "불", Multiplier),
            new Row(EStatType.WaterDamage, "물", Multiplier),
            new Row(EStatType.EarthDamage, "땅", Multiplier),
            new Row(EStatType.LightDamage, "빛", Multiplier),
            new Row(EStatType.DarkDamage, "어둠", Multiplier),
        }),
        ("보상 · 기타", new[]
        {
            new Row(EStatType.EssenceGain, "정수 획득", Multiplier),
            new Row(EStatType.GoldGain, "골드 획득", Multiplier),
            new Row(EStatType.PrismChance, "프리즘 확률", Percent),
            new Row(EStatType.TicketChance, "티켓 확률", Percent),
            new Row(EStatType.MoveSpeed, "이동 속도", value => $"{value:0.#} m/s"),
            new Row(EStatType.SkillSlotCount, "스킬 슬롯", value => $"{value:0}칸"),
        }),
    };

    private readonly StatContainer stats;
    private readonly StatPanel view;

    /// <summary>클래스를 그리고, 플레이어가 가진 스탯만 그룹별 줄로 만들어 값을 채운 뒤 변경을 구독한다.</summary>
    /// <param name="stats">표시할 스탯 컨테이너</param>
    /// <param name="className">클래스 이름</param>
    /// <param name="classIcon">클래스 아이콘</param>
    /// <param name="view">스탯을 그리는 패널</param>
    public StatPresenter(StatContainer stats, string className, Sprite classIcon, StatPanel view)
    {
        this.stats = stats;
        this.view = view;
        view.SetClass(className, classIcon);
        foreach ((string title, Row[] rows) in Groups)
        {
            view.AddGroup(title);
            foreach (Row row in rows)
            {
                if (!stats.Contains(row.Type)) continue;
                view.AddRow(row.Type, row.Label);
                view.SetValue(row.Type, row.Format(stats.GetValue(row.Type)));
            }
        }
        stats.OnStatChanged += HandleStatChanged;
    }

    /// <summary>스탯 변경 구독을 해제한다.</summary>
    public void Dispose()
    {
        stats.OnStatChanged -= HandleStatChanged;
    }

    /// <summary>바뀐 스탯이 패널에 있으면 값 글자를 바꾼다.</summary>
    /// <param name="type">바뀐 스탯 종류</param>
    /// <param name="oldValue">이전 값</param>
    /// <param name="newValue">새 값</param>
    private void HandleStatChanged(EStatType type, double oldValue, double newValue)
    {
        foreach ((string _, Row[] rows) in Groups)
        {
            foreach (Row row in rows)
            {
                if (row.Type == type) view.SetValue(type, row.Format(newValue));
            }
        }
    }
}

using Stats;
using UnityEngine;

// 플레이어, 스탯은 StatContainer를 합성으로 소유한다
public class Player : MonoBehaviour
{
    public StatContainer Stats { get; private set; }

    private void Awake()
    {
        Stats = new StatContainer();
        InitializeStats();
    }

    private void OnDestroy()
    {
        Stats?.Dispose();
        Stats = null;
    }

    // 기본 스탯 등록 (배율 스탯은 기본값 1.0)
    private void InitializeStats()
    {
        // 마나
        ModifierStat maxMana = new ModifierStat(EStatType.MaxMana, 50f, 0f);
        Stats.AddStat(maxMana);
        Stats.AddStat(new ResourceStat(EStatType.Mana, maxMana));
        Stats.AddStat(new ModifierStat(EStatType.ManaPerClick, 4f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.ManaRegen, 1.5f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.ManaCostMultiplier, 1f, 0.2f));

        // 공격
        Stats.AddStat(new ModifierStat(EStatType.SpellPower, 2f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.Damage, 1f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.CritChance, 0f, 0f, 1f));
        Stats.AddStat(new ModifierStat(EStatType.CritDamage, 2.5f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.CooldownAcceleration, 1f, 0f));

        // 속성 (각 속성은 전 속성 모디파이어를 합산)
        ModifierStat allElement = new ModifierStat(EStatType.AllElementDamage, 1f, 0f);
        Stats.AddStat(allElement);
        Stats.AddStat(new ModifierStat(EStatType.FireDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.WaterDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.EarthDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.LightDamage, 1f, 0f, parent: allElement));
        Stats.AddStat(new ModifierStat(EStatType.DarkDamage, 1f, 0f, parent: allElement));

        // 보상
        Stats.AddStat(new ModifierStat(EStatType.GoldGain, 1f, 0f));
        Stats.AddStat(new ModifierStat(EStatType.EssenceGain, 1f, 0f));
    }
}

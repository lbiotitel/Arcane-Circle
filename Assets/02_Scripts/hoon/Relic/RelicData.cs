using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Relics
{
    // 유물 데이터, 효과와 획득처를 다형성 목록으로 가진다
    [CreateAssetMenu(fileName = "NewRelicData", menuName = "Items/Relic Data")]
    public class RelicData : ItemData
    {
        [SerializeReference] private List<RelicEffect> effects = new List<RelicEffect>();
        [SerializeReference] private List<RelicSource> sources = new List<RelicSource>();

        public IReadOnlyList<RelicEffect> Effects => effects;
        public IReadOnlyList<RelicSource> Sources => sources;

        /// <summary>효과 문구를 한 줄씩 이어 붙인다.</summary>
        /// <returns>효과 설명 여러 줄</returns>
        public string DescribeEffects()
        {
            List<string> lines = new List<string>();
            foreach (RelicEffect effect in effects)
            {
                if (effect != null)
                {
                    lines.Add(effect.Describe());
                }
            }
            return string.Join("\n", lines);
        }

        /// <summary>인스펙터 메뉴: 스탯 효과를 하나 추가한다.</summary>
        [ContextMenu("효과 추가/스탯")]
        private void AddStatEffect()
        {
            effects.Add(new StatEffect(Stats.EStatType.SpellPower, Stats.EStatModType.PercentAdd, 0.1d));
        }

        /// <summary>인스펙터 메뉴: 확률형 획득처를 하나 추가한다.</summary>
        [ContextMenu("획득처 추가/시설 확률")]
        private void AddChanceSource()
        {
            sources.Add(new ChanceSource(ERelicSource.Pot, 0.05f));
        }

        /// <summary>인스펙터 메뉴: 보스 획득처를 하나 추가한다.</summary>
        [ContextMenu("획득처 추가/보스 처치")]
        private void AddBossSource()
        {
            sources.Add(new BossSource(string.Empty));
        }

        /// <summary>그 시설에서 이 유물이 나올 확률을 더해 돌려준다.</summary>
        /// <param name="source">굴리는 시설</param>
        /// <returns>확률 합 (없으면 0)</returns>
        public float GetChance(ERelicSource source)
        {
            float total = 0f;
            foreach (RelicSource entry in sources)
            {
                if (entry is ChanceSource chance && chance.Source == source)
                {
                    total += chance.Chance;
                }
            }
            return total;
        }
    }
}

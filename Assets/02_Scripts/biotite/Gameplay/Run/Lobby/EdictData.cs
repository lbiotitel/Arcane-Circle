using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using UnityEngine;

namespace RunSystem
{
    // 칙령 하나: 판 도중에 골라 판이 끝날 때까지 대결마다 걸리는 능력 (대전쟁에서 종족 패시브를 대신한다)
    [CreateAssetMenu(fileName = "NewEdict", menuName = "Run/Edict Data")]
    public class EdictData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private EFaction faction;   // 이 종족에게만 나온다, Common이면 누구에게나
        [SerializeField] private List<TriggerAbility> abilities = new List<TriggerAbility>();

        public string DisplayName => displayName;
        public EFaction Faction => faction;
        public IReadOnlyList<TriggerAbility> Abilities => abilities;
        public string Description => string.Join("\n", abilities.Select(ability => AbilityText.Line(ability)));
    }
}

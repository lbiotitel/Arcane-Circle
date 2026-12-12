using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SkillTree
{
    public enum StatModType
    {
        Flat,       // +10
        Increased,  // 10% 증가 (합연산)
        More,       // 10% 더 (곱연산)
    }

    [Serializable]
    public class StatModifier
    {
        public string stat = "Strength";
        public StatModType modType = StatModType.Flat;
        public double value = 10d;

        /// <summary>수정치를 툴팁용 문자열로 만든다.</summary>
        /// <returns>예: "+10 Strength", "10% increased Strength"</returns>
        public override string ToString() => modType switch
        {
            StatModType.Increased => $"{value:0.##}% increased {stat}",
            StatModType.More => $"{value:0.##}% more {stat}",
            _ => $"{(value >= 0 ? "+" : "")}{value:0.##} {stat}",
        };
    }

    /// <summary>
    /// 스킬 노드의 게임플레이 데이터. 트리(SkillTreeAsset)는 배치/연결만 갖고 이 에셋을 참조한다.
    /// 여러 노드가 같은 NodeData를 공유할 수 있다 (예: "+10 Strength" 마이너 노드들).
    ///
    /// 확장: 이 클래스를 상속해 필드를 추가하면 에디터의 NodeData 생성 메뉴에 자동으로 나타나고,
    ///       런타임에서는 SkillTreeNode.data를 하위 타입으로 캐스팅해 쓴다.
    ///   public class ActiveSkillNodeData : NodeData { public string skillId; public float cooldown; }
    /// </summary>
    [CreateAssetMenu(fileName = "NewNodeData", menuName = "Skill Tree/Node Data")]
    public class NodeData : ScriptableObject
    {
        [Tooltip("이 데이터를 식별하는 고유 키 (세이브/조회용)")]
        public string id;
        public Sprite icon;   // 트리 노드에 그릴 아이콘
        [TextArea(2, 5)] public string description = "";
        [Min(0)] public double cost = 1d;   // 1랭크 비용
        [Min(1)] public int maxRank = 1;
        [Min(1)] public double costGrowth = 2d;   // 랭크가 하나 오를 때마다 곱하는 비용 배수

        public List<StatModifier> stats = new List<StatModifier>();   // 1랭크마다 한 번씩 거는 수정치
        public List<string> tags = new List<string>();

        /// <summary>해당 랭크로 올리는 비용을 반환한다.</summary>
        /// <param name="rank">올릴 랭크 (1부터)</param>
        /// <returns>1랭크 비용 × 배수^(랭크 - 1)</returns>
        public double GetCost(int rank)
        {
            return cost * Math.Pow(costGrowth, rank - 1);
        }

        /// <summary>툴팁 본문을 붙인다. 하위 클래스에서 override해 정보를 더할 수 있다.</summary>
        /// <param name="sb">본문을 붙일 StringBuilder</param>
        public virtual void BuildTooltip(StringBuilder sb)
        {
            foreach (var s in stats) sb.Append(s).Append('\n');
            if (!string.IsNullOrEmpty(description)) sb.Append(description).Append('\n');
            if (tags.Count > 0) sb.Append('[').Append(string.Join(", ", tags)).Append("]\n");
        }

        /// <summary>완성된 툴팁 문자열을 반환한다.</summary>
        /// <returns>툴팁 문자열</returns>
        public string GetTooltip()
        {
            var sb = new StringBuilder();
            BuildTooltip(sb);
            return sb.ToString().TrimEnd();
        }

#if UNITY_EDITOR
        /// <summary>id가 비어 있으면 에셋 이름으로 채운다.</summary>
        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name)) id = name;
        }
#endif
    }
}

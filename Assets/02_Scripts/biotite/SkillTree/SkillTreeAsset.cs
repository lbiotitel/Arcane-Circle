using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkillTree
{
    public enum SkillNodeType
    {
        Start,      // 시작 지점 (클래스 시작 노드)
        Minor,      // 작은 패시브
        Notable,    // 주요 패시브
        Keystone,   // 키스톤
        Mastery,    // 마스터리
    }

    /// <summary>트리 위의 노드. 화면 표시/배치 정보만 갖고, 게임 데이터는 NodeData를 참조한다.</summary>
    [Serializable]
    public class SkillTreeNode
    {
        public int id;
        public string name = "New Node";
        public SkillNodeType type = SkillNodeType.Minor;
        public Vector2 position;
        public Sprite icon;
        public NodeData data;

        public SkillTreeNode Clone() => (SkillTreeNode)MemberwiseClone(); // data는 공유 참조
    }

    /// <summary>양방향(무방향) 연결. a와 b는 노드 id.</summary>
    [Serializable]
    public class SkillConnection
    {
        public int a;
        public int b;

        public SkillConnection(int a, int b) { this.a = a; this.b = b; }

        public bool Connects(int x, int y) => (a == x && b == y) || (a == y && b == x);
        public bool Touches(int id) => a == id || b == id;
        public int Other(int id) => a == id ? b : a;
    }

    /// <summary>에디터에서 작성하는 스킬 트리 레이아웃. 게임에서는 이 에셋을 SkillTreeRuntime에 넘겨 사용한다.</summary>
    [CreateAssetMenu(fileName = "NewSkillTree", menuName = "Skill Tree/Skill Tree Asset")]
    public class SkillTreeAsset : ScriptableObject
    {
        public string treeName = "Skill Tree";
        public int nextId = 1;
        public List<SkillTreeNode> nodes = new List<SkillTreeNode>();
        public List<SkillConnection> connections = new List<SkillConnection>();

        public SkillTreeNode GetNode(int id) => nodes.Find(n => n.id == id);
        public int IndexOf(int id) => nodes.FindIndex(n => n.id == id);

        public SkillTreeNode AddNode(SkillNodeType type, Vector2 position)
        {
            int id = nextId++;
            var node = new SkillTreeNode
            {
                id = id,
                type = type,
                position = position,
                name = type + " " + id,
            };
            nodes.Add(node);
            return node;
        }

        public void RemoveNode(int id)
        {
            nodes.RemoveAll(n => n.id == id);
            connections.RemoveAll(c => c.Touches(id));
        }

        public bool HasConnection(int a, int b) => connections.Exists(c => c.Connects(a, b));

        public bool Connect(int a, int b)
        {
            if (a == b || HasConnection(a, b) || GetNode(a) == null || GetNode(b) == null) return false;
            connections.Add(new SkillConnection(a, b));
            return true;
        }

        public void Disconnect(int a, int b) => connections.RemoveAll(c => c.Connects(a, b));
    }
}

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

        /// <summary>노드를 얕은 복사한다 (data는 공유 참조).</summary>
        /// <returns>복사된 노드</returns>
        public SkillTreeNode Clone() => (SkillTreeNode)MemberwiseClone(); // data는 공유 참조
    }

    /// <summary>양방향(무방향) 연결. a와 b는 노드 id.</summary>
    [Serializable]
    public class SkillConnection
    {
        public int a;
        public int b;

        /// <summary>두 노드를 잇는 연결을 생성한다.</summary>
        /// <param name="a">한쪽 노드 id</param>
        /// <param name="b">다른 쪽 노드 id</param>
        public SkillConnection(int a, int b) { this.a = a; this.b = b; }

        /// <summary>두 노드를 잇는 연결인지 검사한다 (순서 무관).</summary>
        /// <param name="x">노드 id</param>
        /// <param name="y">노드 id</param>
        /// <returns>두 노드를 잇는지</returns>
        public bool Connects(int x, int y) => (a == x && b == y) || (a == y && b == x);
        /// <summary>노드가 이 연결의 한쪽 끝인지 검사한다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>연결에 포함되는지</returns>
        public bool Touches(int id) => a == id || b == id;
        /// <summary>연결의 반대쪽 노드 id를 반환한다.</summary>
        /// <param name="id">한쪽 노드 id</param>
        /// <returns>반대쪽 노드 id</returns>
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

        /// <summary>id로 노드를 찾는다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>노드, 없으면 null</returns>
        public SkillTreeNode GetNode(int id) => nodes.Find(n => n.id == id);
        /// <summary>노드 목록에서의 인덱스를 찾는다.</summary>
        /// <param name="id">노드 id</param>
        /// <returns>인덱스, 없으면 -1</returns>
        public int IndexOf(int id) => nodes.FindIndex(n => n.id == id);

        /// <summary>새 id로 노드를 추가한다.</summary>
        /// <param name="type">노드 종류</param>
        /// <param name="position">에디터 배치 위치</param>
        /// <returns>추가된 노드</returns>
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

        /// <summary>노드와 그 노드에 붙은 연결을 제거한다.</summary>
        /// <param name="id">노드 id</param>
        public void RemoveNode(int id)
        {
            nodes.RemoveAll(n => n.id == id);
            connections.RemoveAll(c => c.Touches(id));
        }

        /// <summary>두 노드가 연결돼 있는지 검사한다.</summary>
        /// <param name="a">노드 id</param>
        /// <param name="b">노드 id</param>
        /// <returns>연결돼 있는지</returns>
        public bool HasConnection(int a, int b) => connections.Exists(c => c.Connects(a, b));

        /// <summary>두 노드를 연결한다. 같은 노드, 중복, 없는 노드면 실패한다.</summary>
        /// <param name="a">노드 id</param>
        /// <param name="b">노드 id</param>
        /// <returns>연결했는지</returns>
        public bool Connect(int a, int b)
        {
            if (a == b || HasConnection(a, b) || GetNode(a) == null || GetNode(b) == null) return false;
            connections.Add(new SkillConnection(a, b));
            return true;
        }

        /// <summary>두 노드의 연결을 끊는다.</summary>
        /// <param name="a">노드 id</param>
        /// <param name="b">노드 id</param>
        public void Disconnect(int a, int b) => connections.RemoveAll(c => c.Connects(a, b));
    }
}

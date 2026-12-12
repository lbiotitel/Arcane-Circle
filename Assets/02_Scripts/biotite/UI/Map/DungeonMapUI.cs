using System;
using System.Collections.Generic;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Maps.UI
{
    // 던전 지도 시트: 던전을 지도 위 위치에 아이콘으로 놓고(잠긴 던전은 자물쇠), 열린 던전을 클릭하면 이벤트로 내보낸다
    public class DungeonMapUI : UIBase
    {
        [SerializeField] private Button closeButton;

        [SerializeField] private RectTransform mapRoot;   // 던전 아이콘 부모, 가운데 기준
        [SerializeField] private Button nodeTemplate;     // 꺼 둔 던전 아이콘 템플릿 (자식 Icon·Name·Lock)
        private readonly List<Button> nodes = new List<Button>();

        public event Action<DungeonData> OnDungeonSelected;

        /// <summary>닫기 버튼을 연결하고 템플릿을 끈다.</summary>
        private void Awake()
        {
            closeButton.onClick.AddListener(CloseSelf);
            nodeTemplate.gameObject.SetActive(false);
        }

        /// <summary>닫기 버튼 연결을 해제한다.</summary>
        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(CloseSelf);
        }

        /// <summary>기존 아이콘을 지우고 던전마다 지도 위치에 아이콘을 놓는다. 잠긴 던전은 누를 수 없다.</summary>
        /// <param name="entries">던전과 열렸는지</param>
        public void Show(IReadOnlyList<(DungeonData dungeon, bool open)> entries)
        {
            foreach (Button node in nodes) Destroy(node.gameObject);
            nodes.Clear();
            foreach ((DungeonData dungeon, bool open) in entries) nodes.Add(CreateNode(dungeon, open));
        }

        /// <summary>던전 아이콘 하나를 만들어 그리고 클릭을 잇는다.</summary>
        /// <param name="dungeon">던전</param>
        /// <param name="open">갈 수 있는지</param>
        /// <returns>만든 아이콘 버튼</returns>
        private Button CreateNode(DungeonData dungeon, bool open)
        {
            Button node = Instantiate(nodeTemplate, mapRoot);
            node.gameObject.SetActive(true);
            ((RectTransform)node.transform).anchoredPosition = dungeon.MapPosition;
            node.transform.Find("Icon").GetComponent<Image>().sprite = dungeon.Icon;
            node.transform.Find("Name").GetComponent<TMP_Text>().text = dungeon.DisplayName;
            node.transform.Find("Lock").gameObject.SetActive(!open);
            node.interactable = open;
            node.onClick.AddListener(() => OnDungeonSelected?.Invoke(dungeon));
            return node;
        }
    }
}

using System;
using DG.Tweening;
using RunStates;
using StateMachineSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 참가자 목록 서랍: 준비 때는 왼쪽, 전투 때는 아래쪽에 놓이고 손잡이를 누르면 화면 밖으로 들어간다
    public class LobbyDrawer : MonoBehaviour
    {
        // 서랍을 놓는 자리 하나
        [Serializable]
        private class Side
        {
            public RectTransform place;         // 펼쳤을 때 자리와 크기를 정하는 표식
            public RectTransform handlePlace;   // 그때 손잡이 자리를 정하는 표식
            public Vector2 closedOffset;        // 닫으면 옮겨 갈 거리
            public int columns = 1;             // 한 줄에 놓을 칸 수
            public Vector2 cellSize;
            public string openArrow;            // 펼쳤을 때 손잡이 글자
            public string closedArrow;          // 닫았을 때 손잡이 글자
        }

        private const float SLIDE_SECONDS = 0.25f;

        [SerializeField] private RectTransform drawer;
        [SerializeField] private GridLayoutGroup slots;

        [SerializeField] private Button handle;
        [SerializeField] private TMP_Text arrowText;

        [SerializeField] private Side prepSide;
        [SerializeField] private Side battleSide;
        private Side current;

        private StateMachine machine;
        private bool isOpen = true;

        /// <summary>판 상태를 구독하고 지금 단계의 자리에 놓는다.</summary>
        /// <param name="machine">판 상태 머신</param>
        public void Show(StateMachine machine)
        {
            this.machine = machine;
            machine.OnChanged += Refresh;
            handle.onClick.AddListener(Toggle);
            Refresh();
        }

        /// <summary>구독을 풀고 움직임을 멈춘다.</summary>
        private void OnDestroy()
        {
            if (machine != null) machine.OnChanged -= Refresh;
            handle.onClick.RemoveListener(Toggle);
            DOTween.Kill(this);
        }

        /// <summary>대결부터 결과까지는 아래쪽, 나머지는 왼쪽에 놓는다.</summary>
        private void Refresh()
        {
            bool isBattle = machine.Current is DuelState || machine.Current is ResultState || machine.Current is RunEndState;
            Side next = isBattle ? battleSide : prepSide;
            if (next == current) return;
            current = next;
            Place();
        }

        /// <summary>서랍과 손잡이를 지금 자리로 옮기고 칸을 다시 늘어놓는다, 여닫은 것은 그대로 둔다.</summary>
        private void Place()
        {
            DOTween.Kill(this);
            Copy(current.place, drawer);
            Copy(current.handlePlace, (RectTransform)handle.transform);
            slots.constraintCount = current.columns;
            slots.cellSize = current.cellSize;
            drawer.anchoredPosition = FindPosition();
            ShowArrow();
        }

        /// <summary>클릭 소리를 내고 서랍을 밀어 넣거나 꺼낸다.</summary>
        private void Toggle()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            isOpen = !isOpen;
            ShowArrow();
            DOTween.Kill(this);
            DOTween.To(() => drawer.anchoredPosition, value => drawer.anchoredPosition = value, FindPosition(), SLIDE_SECONDS).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(this);
        }

        /// <summary>손잡이에 움직일 쪽을 보인다.</summary>
        private void ShowArrow()
        {
            arrowText.text = isOpen ? current.openArrow : current.closedArrow;
        }

        /// <summary>지금 여닫은 상태의 서랍 자리를 구한다.</summary>
        /// <returns>서랍 자리</returns>
        private Vector2 FindPosition()
        {
            Vector2 opened = current.place.anchoredPosition;
            return isOpen ? opened : opened + current.closedOffset;
        }

        /// <summary>표식의 자리와 크기를 옮겨 적는다.</summary>
        /// <param name="from">표식</param>
        /// <param name="to">옮길 것</param>
        private static void Copy(RectTransform from, RectTransform to)
        {
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.sizeDelta = from.sizeDelta;
            to.anchoredPosition = from.anchoredPosition;
        }
    }
}

using System;
using System.Collections.Generic;
using TMPro;
using UISystem;
using UnityEngine;

namespace Prototype.Runner
{
    // 마차 부품 창, 부품 5칸·부품 창고·마우스를 올린 부품 정보를 그리고 창고 클릭을 이벤트로 내보낸다
    public class RunnerEquipmentPanel : MonoBehaviour
    {
        [SerializeField] private EquipmentCellView[] slotCells;    // EEquipSlot 순서 (바퀴·덮개·엔진·차체·짐칸)
        [SerializeField] private EquipmentCellView[] queueCells;   // 대기열 칸, 앞에서부터 채운다
        [SerializeField] private TMP_Text queueTitle;

        [SerializeField] private TMP_Text infoName;
        [SerializeField] private TMP_Text infoStats;

        private readonly EquipmentData[] equipped = new EquipmentData[5];
        private readonly List<EquipmentData> queued = new List<EquipmentData>();

        public event Action<int> OnQueueLeftClicked;    // 대기열 칸 번호
        public event Action<int> OnQueueRightClicked;

        /// <summary>칸 번호를 매기고 클릭·마우스 올림을 구독한 뒤 정보 상자를 비운다.</summary>
        private void Awake()
        {
            for (int i = 0; i < slotCells.Length; i++)
            {
                slotCells[i].Index = i;
                slotCells[i].OnHoverEntered += HandleSlotHovered;
                slotCells[i].OnHoverExited += HandleHoverExited;
            }
            for (int i = 0; i < queueCells.Length; i++)
            {
                queueCells[i].Index = i;
                queueCells[i].OnLeftClicked += HandleQueueLeftClicked;
                queueCells[i].OnRightClicked += HandleQueueRightClicked;
                queueCells[i].OnHoverEntered += HandleQueueHovered;
                queueCells[i].OnHoverExited += HandleHoverExited;
            }
            ClearInfo();
        }

        /// <summary>끼운 장비와 대기열을 그린다.</summary>
        /// <param name="equippedBySlot">EEquipSlot 순서의 끼운 장비 (빈칸은 null)</param>
        /// <param name="queue">대기열 장비</param>
        /// <param name="capacity">대기열 최대 칸 수</param>
        public void Show(IReadOnlyList<EquipmentData> equippedBySlot, IReadOnlyList<EquipmentData> queue, int capacity)
        {
            for (int i = 0; i < slotCells.Length; i++)
            {
                equipped[i] = equippedBySlot[i];
                slotCells[i].Show(equipped[i]);
            }
            queued.Clear();
            queued.AddRange(queue);
            for (int i = 0; i < queueCells.Length; i++) queueCells[i].Show(i < queued.Count ? queued[i] : null);
            queueTitle.text = $"◆ 부품 창고 ({queued.Count}/{capacity})";
            ClearInfo();
        }

        /// <summary>대기열 칸 좌클릭을 알린다 (빈칸은 무시).</summary>
        /// <param name="cell">누른 칸</param>
        private void HandleQueueLeftClicked(EquipmentCellView cell)
        {
            if (cell.Index < queued.Count) OnQueueLeftClicked?.Invoke(cell.Index);
        }

        /// <summary>대기열 칸 우클릭을 알린다 (빈칸은 무시).</summary>
        /// <param name="cell">누른 칸</param>
        private void HandleQueueRightClicked(EquipmentCellView cell)
        {
            if (cell.Index < queued.Count) OnQueueRightClicked?.Invoke(cell.Index);
        }

        /// <summary>대기열 장비 스탯을 같은 칸에 끼운 장비와 비교한 증감으로 보여 준다.</summary>
        /// <param name="cell">마우스를 올린 칸</param>
        private void HandleQueueHovered(EquipmentCellView cell)
        {
            if (cell.Index >= queued.Count) return;
            EquipmentData data = queued[cell.Index];
            EquipmentData current = equipped[(int)data.Slot];
            ShowInfo(data);
            infoStats.text = $"{EquipmentText.Compare(data, current)}\n<color=#999999>지금: {(current != null ? current.DisplayName : "비어 있음")}</color>";
        }

        /// <summary>끼운 부품 정보를 보여 준다.</summary>
        /// <param name="cell">마우스를 올린 칸</param>
        private void HandleSlotHovered(EquipmentCellView cell)
        {
            EquipmentData data = equipped[cell.Index];
            if (data != null) ShowInfo(data);
            else
            {
                infoName.text = $"{EquipmentText.SlotName((EEquipSlot)cell.Index)} (비어 있음)";
                infoName.color = Color.gray;
                infoStats.text = string.Empty;
            }
        }

        /// <summary>마우스가 나가면 정보 상자를 비운다.</summary>
        /// <param name="cell">나간 칸</param>
        private void HandleHoverExited(EquipmentCellView cell)
        {
            ClearInfo();
        }

        /// <summary>장비 이름(등급 색)·칸·스탯을 정보 상자에 쓴다.</summary>
        /// <param name="data">보여 줄 장비</param>
        private void ShowInfo(EquipmentData data)
        {
            infoName.text = $"{data.DisplayName} ({EquipmentText.SlotName(data.Slot)})";
            infoName.color = GradeStyle.GetColor(data.Grade);
            infoStats.text = EquipmentText.Stats(data);
        }

        /// <summary>정보 상자에 사용법을 쓴다.</summary>
        private void ClearInfo()
        {
            infoName.text = "부품에 마우스를 올려 보세요";
            infoName.color = Color.gray;
            infoStats.text = "창고 부품 좌클릭 교체 · 우클릭 버리기";
        }
    }
}

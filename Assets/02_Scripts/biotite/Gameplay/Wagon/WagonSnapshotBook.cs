using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // JSON 파일 하나에 담는 마차 배치 전체
    [Serializable]
    public class WagonSnapshotBook
    {
        [SerializeField] private List<WagonSnapshot> wagons = new List<WagonSnapshot>();

        public List<WagonSnapshot> Wagons => wagons;
    }
}

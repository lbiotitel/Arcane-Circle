using System;
using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // JSON 파일 하나에 담는 성 배치 전체
    [Serializable]
    public class CastleSnapshotBook
    {
        [SerializeField] private List<CastleSnapshot> castles = new List<CastleSnapshot>();

        public List<CastleSnapshot> Castles => castles;
    }
}

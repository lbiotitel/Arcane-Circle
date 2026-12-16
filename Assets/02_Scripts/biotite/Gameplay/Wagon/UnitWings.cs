using System;
using System.Collections.Generic;
using RunSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 유닛 등에 붙는 픽셀 날개, 종족에 맞는 그림을 위·가운데·아래로 오가며 갈아 끼워 퍼덕인다 (유닛마다 박자가 다르다)
    public class UnitWings : MonoBehaviour
    {
        // 종족 하나의 날개 그림 묶음
        [Serializable]
        private class WingSet
        {
            [SerializeField] private EFaction faction;
            [SerializeField] private Sprite[] frames;   // 위 → 가운데 → 아래 순서

            public EFaction Faction => faction;
            public Sprite[] Frames => frames;
        }

        [SerializeField] private SpriteRenderer wings;
        [SerializeField] private List<WingSet> sets = new List<WingSet>();   // 종족별 날개, 첫 묶음이 기본
        private Sprite[] frames;

        [SerializeField, Min(0.1f)] private float framesPerSecond = 12f;
        private float phase;

        public SpriteRenderer Renderer => wings;

        /// <summary>기본 날개를 달고 퍼덕이는 박자를 유닛마다 다르게 시작한다.</summary>
        private void Awake()
        {
            frames = sets[0].Frames;
            phase = Random.value * frames.Length * 2f;
        }

        /// <summary>시간에 맞는 날개 그림으로 바꾼다.</summary>
        private void Update()
        {
            wings.sprite = frames[(int)Mathf.PingPong(phase + Time.time * framesPerSecond, frames.Length - 0.01f)];
        }

        /// <summary>종족에 맞는 날개로 바꾼다 (묶음이 없는 종족은 그대로 둔다).</summary>
        /// <param name="faction">유닛의 종족</param>
        public void SetFaction(EFaction faction)
        {
            foreach (WingSet set in sets) if (set.Faction == faction) frames = set.Frames;
        }
    }
}

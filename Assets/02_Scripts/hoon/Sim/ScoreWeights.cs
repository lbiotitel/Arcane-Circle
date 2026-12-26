using System;
using UnityEngine;

namespace Sim
{
    // 배치 점수 가중치: 이웃 효과 연결·합체 짝·골드 기물·빈 칸의 값과 다시 뽑을 기준
    [Serializable]
    public class ScoreWeights
    {
        [SerializeField] private float link = 1f;          // 이웃 효과 연결 하나 (보통 기물 가치 2의 절반)
        [SerializeField] private float fusion = 1.5f;      // 맞닿은 합체 짝 하나
        [SerializeField] private float economy = 0.8f;     // 남은 판에 받을 골드 1
        [SerializeField] private float space = 1f;         // 빈 바닥 칸 하나 (spaceCap칸까지만)
        [SerializeField] private int spaceCap = 6;         // 이만큼 넘게 빈 칸은 값이 없다 (꽉 찰 때만 판자를 산다)
        [SerializeField] private float rerollBelow = 0.6f; // 가장 좋은 행동이 골드 1당 이만큼도 안 오르면 다시 뽑는다

        public float Link => link;
        public float Fusion => fusion;
        public float Economy => economy;
        public float Space => space;
        public int SpaceCap => spaceCap;
        public float RerollBelow => rerollBelow;

        public static ScoreWeights Default => new ScoreWeights();
    }
}

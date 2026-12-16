using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 합체 하나: 맞닿은 채로 대결을 마치면 결과 기물이 되는 두 재료
    [Serializable]
    public class FusionRecipe
    {
        [SerializeField] private WagonPartData first;
        [SerializeField] private WagonPartData second;
        [SerializeField] private WagonPartData result;

        public WagonPartData First => first;
        public WagonPartData Second => second;
        public WagonPartData Result => result;

        /// <summary>재료와 결과를 정해 만든다.</summary>
        /// <param name="first">재료</param>
        /// <param name="second">다른 재료</param>
        /// <param name="result">결과</param>
        public FusionRecipe(WagonPartData first, WagonPartData second, WagonPartData result)
        {
            this.first = first;
            this.second = second;
            this.result = result;
        }

        /// <summary>두 기물이 이 합체의 재료인지 확인한다.</summary>
        /// <param name="a">기물</param>
        /// <param name="b">다른 기물</param>
        /// <returns>맞는지</returns>
        public bool Matches(WagonPartData a, WagonPartData b)
        {
            return (a == first && b == second) || (a == second && b == first);
        }
    }
}

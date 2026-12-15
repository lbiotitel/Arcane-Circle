using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 능력이 한 번 발동할 때 효과가 쓰는 정보
    public readonly struct AbilityContext
    {
        public readonly RunnerWagon Wagon;                    // 능력을 가진 마차
        public readonly RunnerWagon Hostile;                  // 상대 마차
        public readonly PlacedPart Owner;                     // 능력을 가진 부품
        public readonly PlacedPart Source;                    // 사건을 일으킨 부품, 대결 시작이면 null
        public readonly IReadOnlyList<PlacedPart> Targets;    // 효과를 받을 남은 부품
        public readonly Vector3 Position;                     // 사건이 일어난 자리
        public readonly IStatusTarget Target;                 // 맞은 병사나 부품, 명중이 아니면 null
        public readonly double Scale;                         // 레벨 배율

        /// <summary>발동 정보를 담아 만든다.</summary>
        /// <param name="wagon">능력을 가진 마차</param>
        /// <param name="hostile">상대 마차</param>
        /// <param name="owner">능력을 가진 부품</param>
        /// <param name="source">사건을 일으킨 부품, 없으면 null</param>
        /// <param name="targets">효과를 받을 부품</param>
        /// <param name="position">사건이 일어난 자리</param>
        /// <param name="target">맞은 병사나 부품</param>
        /// <param name="scale">레벨 배율</param>
        public AbilityContext(RunnerWagon wagon, RunnerWagon hostile, PlacedPart owner, PlacedPart source, IReadOnlyList<PlacedPart> targets, Vector3 position, IStatusTarget target, double scale)
        {
            Wagon = wagon;
            Hostile = hostile;
            Owner = owner;
            Source = source;
            Targets = targets;
            Position = position;
            Target = target;
            Scale = scale;
        }
    }
}

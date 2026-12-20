using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 능력이 한 번 발동할 때 효과가 쓰는 정보
    public readonly struct AbilityContext
    {
        public readonly AbilityRunner Runner;
        public readonly DuelTeam Team;                        // 능력을 가진 쪽
        public readonly DuelTeam Rival;                       // 상대 쪽
        public readonly PlacedPart Owner;                     // 능력을 가진 기물
        public readonly DuelEvent Event;                      // 발동시킨 사건
        public readonly IReadOnlyList<RunnerPart> Targets;    // 효과를 받을 남은 기물
        public readonly IReadOnlyList<IStatusTarget> Receivers;   // 기물과 병사 모두에게 줄 수 있는 효과를 받을 것, Targets이거나 때린 병사
        public readonly double Scale;                         // 수치 배율 (개수마다면 개수까지 곱한 값)

        public DuelEvents Events => Runner.Events;            // 효과가 일으킨 사건을 넣을 줄
        public RunnerWagon Wagon => Team.Wagon;
        public RunnerWagon Hostile => Rival.Wagon;
        public RunnerPart OwnerBody => Team.FindBody(Owner);
        public PlacedPart Source => Event.Part;               // 사건을 일으킨 기물, 없으면 null
        public Vector3 Position => Event.Position;
        public IStatusTarget Target => Event.Target;          // 맞은 병사나 기물, 없으면 null

        /// <summary>발동 정보를 담아 만든다.</summary>
        /// <param name="runner">발동을 맡은 실행기</param>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="rival">상대 쪽</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="targets">효과를 받을 기물</param>
        /// <param name="receivers">효과를 받을 기물이나 병사</param>
        /// <param name="scale">수치 배율</param>
        public AbilityContext(AbilityRunner runner, DuelTeam team, DuelTeam rival, PlacedPart owner, DuelEvent duelEvent, IReadOnlyList<RunnerPart> targets, IReadOnlyList<IStatusTarget> receivers, double scale)
        {
            Runner = runner;
            Team = team;
            Rival = rival;
            Owner = owner;
            Event = duelEvent;
            Targets = targets;
            Receivers = receivers;
            Scale = scale;
        }

        /// <summary>배율에 개수를 더 곱한 정보를 만든다.</summary>
        /// <param name="multiplier">곱할 값</param>
        /// <returns>바꾼 정보</returns>
        public AbilityContext Times(double multiplier)
        {
            return new AbilityContext(Runner, Team, Rival, Owner, Event, Targets, Receivers, Scale * multiplier);
        }
    }
}

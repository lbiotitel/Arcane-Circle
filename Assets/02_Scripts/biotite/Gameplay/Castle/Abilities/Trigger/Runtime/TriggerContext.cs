using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 능력이 한 번 발동할 때 효과가 쓰는 정보
    public readonly struct TriggerContext
    {
        private readonly TriggerEventQueue triggerEventQueue;                   // 효과가 일으킨 사건을 넣을 줄
        public readonly TriggerList TriggerList;                // 이번 대결의 능력, 대결 시작 능력을 다시 내는 효과가 쓴다
        public readonly DuelTeam Team;                        // 능력을 가진 쪽
        public readonly DuelTeam Rival;                       // 상대 쪽
        public readonly PlacedPart Owner;                     // 능력을 가진 기물
        public readonly TriggerEvent Event;                      // 발동시킨 사건
        public readonly IReadOnlyList<PartBody> Targets;    // 효과를 받을 남은 기물
        public readonly IReadOnlyList<IEffectTarget> Receivers;   // 기물과 병사 모두에게 줄 수 있는 효과를 받을 것, Targets이거나 때린 병사
        public readonly int FiredCount;                       // 이번까지 발동한 횟수
        public readonly double Scale;                         // 수치 배율 (개수마다면 개수까지 곱한 값)
        public readonly double Count;                         // 센 개수, 배율을 받지 않는 효과가 쓴다

        public float Clock => triggerEventQueue.Clock;                   // 대결이 시작되고 지난 시간 (초)
        public CastleController CastleController => Team.CastleController;
        public CastleController Hostile => Rival.CastleController;
        public PartBody OwnerBody => Team.FindBody(Owner);
        public EffectAccount OwnerAccount => Team.Layout.EffectBank.Of(Owner);   // 능력을 가진 기물의 효과 통장
        public PlacedPart Source => Event.Part;               // 사건을 일으킨 기물, 없으면 null
        public Vector3 Position => Event.Position;
        public IStatusTarget Target => Event.Target;          // 맞은 병사, 없으면 null

        /// <summary>발동 정보를 담아 만든다.</summary>
        /// <param name="triggerEventQueue">사건 줄</param>
        /// <param name="triggerList">이번 대결의 능력</param>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="rival">상대 쪽</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="triggerEvent">발동시킨 사건</param>
        /// <param name="targets">효과를 받을 기물</param>
        /// <param name="receivers">효과를 받을 기물이나 병사</param>
        /// <param name="firedCount">이번까지 발동한 횟수</param>
        /// <param name="scale">수치 배율</param>
        /// <param name="count">센 개수</param>
        public TriggerContext(TriggerEventQueue triggerEventQueue, TriggerList triggerList, DuelTeam team, DuelTeam rival, PlacedPart owner, TriggerEvent triggerEvent, IReadOnlyList<PartBody> targets, IReadOnlyList<IEffectTarget> receivers, int firedCount, double scale, double count = 1d)
        {
            this.triggerEventQueue = triggerEventQueue;
            TriggerList = triggerList;
            Team = team;
            Rival = rival;
            Owner = owner;
            Event = triggerEvent;
            Targets = targets;
            Receivers = receivers;
            FiredCount = firedCount;
            Scale = scale;
            Count = count;
        }

        /// <summary>능력을 가진 기물이 일으킨 사건을 알린다.</summary>
        /// <param name="trigger">사건 종류</param>
        /// <param name="position">일어난 자리</param>
        /// <param name="target">받은 병사, 없으면 null</param>
        /// <param name="amount">사건의 크기</param>
        /// <param name="status">건 상태이상</param>
        /// <param name="unit">그 사건으로 나온 병사, 없으면 null</param>
        public void EnqueueEvent(ETrigger trigger, Vector3 position, IStatusTarget target = null, double amount = 1d, EStatus status = default, Unit unit = null)
        {
            triggerEventQueue.Enqueue(new TriggerEvent(trigger, Team.Side, Owner, position, target, amount, status, unit));
        }

        /// <summary>하나만 받게 한 정보를 만든다.</summary>
        /// <param name="receiver">받을 기물이나 병사</param>
        /// <returns>바꾼 정보</returns>
        public TriggerContext For(IEffectTarget receiver)
        {
            return new TriggerContext(triggerEventQueue, TriggerList, Team, Rival, Owner, Event, Targets, new[] { receiver }, FiredCount, Scale, Count);
        }

        /// <summary>배율에 개수를 더 곱한 정보를 만든다.</summary>
        /// <param name="multiplier">곱할 값</param>
        /// <returns>바꾼 정보</returns>
        public TriggerContext Times(double multiplier)
        {
            return new TriggerContext(triggerEventQueue, TriggerList, Team, Rival, Owner, Event, Targets, Receivers, FiredCount, Scale * multiplier, Count * multiplier);
        }
    }
}

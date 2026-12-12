using System;
using GameEvents;

namespace Relics
{
    // 가진 유물 효과를 플레이어 스탯에 건다, 플레이어가 새로 생기면(PlayerSpawnedEvent) 전부 다시 건다
    public class RelicEffectApplier : IDisposable
    {
        private readonly RelicCollection relics;
        private readonly EventManager events;
        private Player player;   // 효과를 건 플레이어

        /// <summary>유물 획득·제거와 플레이어 생성을 구독하고, 이미 있는 플레이어가 있으면 효과를 건다.</summary>
        /// <param name="relics">가진 유물 컬렉션</param>
        /// <param name="events">이벤트 매니저</param>
        /// <param name="current">구독 전에 이미 생성된 플레이어, 없으면 null</param>
        public RelicEffectApplier(RelicCollection relics, EventManager events, Player current)
        {
            this.relics = relics;
            this.events = events;
            relics.OnAcquired += HandleAcquired;
            relics.OnRemoved += HandleRemoved;
            events.Subscribe<PlayerSpawnedEvent>(HandlePlayerSpawned);
            if (current != null)
            {
                SetPlayer(current);
            }
        }

        /// <summary>구독을 해제한다.</summary>
        public void Dispose()
        {
            relics.OnAcquired -= HandleAcquired;
            relics.OnRemoved -= HandleRemoved;
            events.Unsubscribe<PlayerSpawnedEvent>(HandlePlayerSpawned);
        }

        /// <summary>새로 생긴 플레이어에 가진 유물 효과를 전부 건다.</summary>
        /// <param name="e">플레이어 생성 이벤트</param>
        private void HandlePlayerSpawned(PlayerSpawnedEvent e)
        {
            SetPlayer(e.Player);
        }

        /// <summary>효과를 걸 플레이어를 바꾸고 가진 유물 효과를 전부 건다.</summary>
        /// <param name="target">새 플레이어</param>
        private void SetPlayer(Player target)
        {
            player = target;
            foreach (RelicData relic in relics.Owned)
            {
                Apply(relic);
            }
        }

        /// <summary>새로 얻은 유물 효과를 지금 플레이어에 건다.</summary>
        /// <param name="relic">얻은 유물</param>
        private void HandleAcquired(RelicData relic)
        {
            if (player != null && player.Stats != null)
            {
                Apply(relic);
            }
        }

        /// <summary>지운 유물이 건 수정치를 뗀다.</summary>
        /// <param name="relic">지운 유물</param>
        private void HandleRemoved(RelicData relic)
        {
            if (player != null && player.Stats != null)
            {
                player.Stats.RemoveModifier(relic);
            }
        }

        /// <summary>유물의 효과를 모두 건다 (source = 유물).</summary>
        /// <param name="relic">적용할 유물</param>
        private void Apply(RelicData relic)
        {
            foreach (RelicEffect effect in relic.Effects)
            {
                effect?.Apply(player.Stats, relic);
            }
        }
    }
}

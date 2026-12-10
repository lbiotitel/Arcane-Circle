using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Relics
{
    // 가진 유물 효과를 플레이어 스탯에 건다, 플레이어가 새로 생기면 전부 다시 건다
    public class RelicEffectApplier : IDisposable
    {
        private readonly RelicCollection relics;
        private Player player;   // 효과를 건 플레이어, 없거나 파괴되면 다시 찾는다

        /// <summary>유물 획득을 구독한다.</summary>
        /// <param name="relics">가진 유물 컬렉션</param>
        public RelicEffectApplier(RelicCollection relics)
        {
            this.relics = relics;
            relics.OnAcquired += HandleAcquired;
            relics.OnRemoved += HandleRemoved;
        }

        /// <summary>획득 구독을 해제한다.</summary>
        public void Dispose()
        {
            relics.OnAcquired -= HandleAcquired;
            relics.OnRemoved -= HandleRemoved;
        }

        /// <summary>플레이어가 없으면 찾아서 가진 유물 효과를 전부 건다. (임시: PlayerSpawnedEvent가 생기면 교체)</summary>
        public void Tick()
        {
            if (player != null)
            {
                return;
            }
            Player found = Object.FindFirstObjectByType<Player>();
            if (found == null || found.Stats == null)
            {
                return;
            }
            player = found;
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

using System;
using System.Collections.Generic;

namespace Relics
{
    // 가진 유물 목록, 획득·중복 방지·시설별 확률 굴림을 맡는다
    public class RelicCollection
    {
        private readonly IReadOnlyList<RelicData> database;
        private readonly List<RelicData> owned = new List<RelicData>();

        public IReadOnlyList<RelicData> All => database;   // 전체 유물 (진열 순서)
        public IReadOnlyList<RelicData> Owned => owned;

        // 새 유물을 얻었을 때 (복원은 제외)
        public event Action<RelicData> OnAcquired;

        // 가진 유물을 지웠을 때 (디버그용)
        public event Action<RelicData> OnRemoved;

        /// <summary>전체 유물 목록으로 만든다.</summary>
        /// <param name="database">굴림 후보와 복원에 쓰는 전체 유물</param>
        public RelicCollection(IReadOnlyList<RelicData> database)
        {
            this.database = database;
        }

        /// <summary>유물을 가졌는지 확인한다.</summary>
        /// <param name="relic">확인할 유물</param>
        /// <returns>가졌으면 true</returns>
        public bool Has(RelicData relic)
        {
            return owned.Contains(relic);
        }

        /// <summary>처음 얻는 유물이면 보유하고 OnAcquired를 발생시킨다.</summary>
        /// <param name="relic">얻을 유물</param>
        /// <returns>새로 얻었으면 true, null이거나 이미 있으면 false</returns>
        public bool Acquire(RelicData relic)
        {
            if (relic == null || Has(relic))
            {
                return false;
            }
            owned.Add(relic);
            OnAcquired?.Invoke(relic);
            return true;
        }

        /// <summary>가진 유물을 지우고 OnRemoved를 발생시킨다 (디버그용).</summary>
        /// <param name="relic">지울 유물</param>
        /// <returns>지웠으면 true, 없던 유물이면 false</returns>
        public bool Remove(RelicData relic)
        {
            if (!owned.Remove(relic))
            {
                return false;
            }
            OnRemoved?.Invoke(relic);
            return true;
        }

        /// <summary>그 시설에서 나올 수 있는 미보유 유물의 확률을 차례로 쌓아 굴림값이 든 구간의 유물을 고른다. 지급은 하지 않는다.</summary>
        /// <param name="source">굴리는 시설</param>
        /// <param name="roll">0~1 굴림값</param>
        /// <returns>당첨 유물, 꽝이면 null</returns>
        public RelicData TryRoll(ERelicSource source, float roll)
        {
            float cumulative = 0f;
            foreach (RelicData relic in database)
            {
                if (Has(relic))
                {
                    continue;
                }
                cumulative += relic.GetChance(source);
                if (roll < cumulative)
                {
                    return relic;
                }
            }
            return null;
        }

        /// <summary>저장된 id로 보유 목록을 복원한다. OnAcquired는 발생시키지 않고 모르는 id는 무시한다.</summary>
        /// <param name="ids">저장된 유물 id 목록</param>
        public void LoadOwned(IEnumerable<string> ids)
        {
            foreach (string id in ids)
            {
                RelicData relic = Find(id);
                if (relic != null && !Has(relic))
                {
                    owned.Add(relic);
                }
            }
        }

        /// <summary>전체 목록에서 id로 유물을 찾는다.</summary>
        /// <param name="id">유물 id</param>
        /// <returns>찾은 유물, 없으면 null</returns>
        public RelicData Find(string id)
        {
            foreach (RelicData relic in database)
            {
                if (relic.Id == id)
                {
                    return relic;
                }
            }
            return null;
        }
    }
}

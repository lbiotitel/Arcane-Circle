using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Relics
{
    // 유물 진열장, 데이터베이스 순서대로 받침대에 가진 유물만 놓는다
    public class RelicCabinet : MonoBehaviour
    {
        [SerializeField] private RelicDisplay[] displays;   // 받침대, 순서 = 데이터베이스 순서

        private RelicCollection relics;

        /// <summary>데이터 라벨 로드를 기다려 진열한다.</summary>
        private void Start()
        {
            SetupAsync().Forget();
        }

        /// <summary>가진 유물을 놓고 새로 얻는 유물을 구독한다.</summary>
        /// <returns>준비가 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            if (this == null)
            {
                return;
            }
            relics = HoonManagers.Relics;
            if (relics.All.Count > displays.Length)
            {
                Logger.LogWarning($"[RelicCabinet] {relics.All.Count} relics but {displays.Length} displays.");
            }
            foreach (RelicData relic in relics.Owned)
            {
                HandleAcquired(relic);
            }
            relics.OnAcquired += HandleAcquired;
            relics.OnRemoved += HandleRemoved;
        }

        /// <summary>획득 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            if (relics != null)
            {
                relics.OnAcquired -= HandleAcquired;
                relics.OnRemoved -= HandleRemoved;
            }
        }

        /// <summary>얻은 유물을 제 받침대에 놓는다.</summary>
        /// <param name="relic">얻은 유물</param>
        private void HandleAcquired(RelicData relic)
        {
            int index = IndexOf(relic);
            if (index >= 0 && index < displays.Length)
            {
                displays[index].Show(relic);
            }
        }

        /// <summary>지운 유물의 받침대를 비운다.</summary>
        /// <param name="relic">지운 유물</param>
        private void HandleRemoved(RelicData relic)
        {
            int index = IndexOf(relic);
            if (index >= 0 && index < displays.Length)
            {
                displays[index].Clear();
            }
        }

        /// <summary>데이터베이스에서 유물의 순번을 찾는다.</summary>
        /// <param name="relic">찾을 유물</param>
        /// <returns>순번, 없으면 -1</returns>
        private int IndexOf(RelicData relic)
        {
            for (int i = 0; i < relics.All.Count; i++)
            {
                if (relics.All[i] == relic)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}

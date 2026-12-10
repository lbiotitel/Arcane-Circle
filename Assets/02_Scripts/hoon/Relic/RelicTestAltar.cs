using UnityEngine;

namespace Relics
{
    // 테스트용 제단, F를 누르면 아직 없는 유물을 목록 순서대로 하나 지급한다
    public class RelicTestAltar : MonoBehaviour, IInteractable
    {
        public string PromptText => "유물 받기 (테스트)";

        /// <summary>아직 없는 첫 유물을 지급한다.</summary>
        public void Interact()
        {
            RelicCollection relics = HoonManagers.Relics;
            foreach (RelicData relic in relics.All)
            {
                if (relics.Acquire(relic))
                {
                    return;
                }
            }
            Logger.Log("[RelicTestAltar] All relics owned.");
        }
    }
}

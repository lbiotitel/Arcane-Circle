using UnityEngine;
using CastleSystem;

namespace RunSystem
{
    // 타이틀 배경: 무작위 종족의 땅에 그 종족의 왕성을 세운다 (TitleController가 직접 부른다)
    public class TitleBackdrop : MonoBehaviour
    {
        [SerializeField] private RunnerScenery scenery;
        [SerializeField] private Camera view;   // 하늘을 안개색으로 채울 카메라

        /// <summary>그 종족의 배경을 꾸미고 성을 세운다.</summary>
        /// <param name="faction">성을 보일 종족</param>
        public void Show(FactionData faction)
        {
            CastleModel.Build(faction, transform);
            scenery.SetTheme(faction.Theme);
            view.backgroundColor = faction.Theme.FogColor;
        }
    }
}

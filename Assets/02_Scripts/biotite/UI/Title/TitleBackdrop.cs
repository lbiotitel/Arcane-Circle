using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 타이틀 배경: 무작위 종족의 땅에 그 종족의 작은 성을 세운다 (TitleController가 직접 부른다)
    public class TitleBackdrop : MonoBehaviour
    {
        [SerializeField] private RunnerScenery scenery;
        [SerializeField] private Camera view;   // 하늘을 안개색으로 채울 카메라

        /// <summary>땅을 꾸미고 그 종족의 성을 세운다.</summary>
        /// <param name="faction">성을 보일 종족</param>
        /// <param name="theme">꾸밀 땅</param>
        public void Show(FactionData faction, MapThemeData theme)
        {
            CastleModel.Build(faction, transform);
            scenery.SetTheme(theme);
            view.backgroundColor = theme.FogColor;
        }
    }
}

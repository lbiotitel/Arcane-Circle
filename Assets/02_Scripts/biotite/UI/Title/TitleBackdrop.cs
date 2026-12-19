using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 타이틀 배경: 무작위 종족의 이동 요새를 타워 하나만 태워 세우고, 길을 흘려 보내 걸어가는 것처럼 보이게 한다 (TitleController가 직접 부른다)
    public class TitleBackdrop : MonoBehaviour
    {
        [SerializeField] private RunnerTreadmill treadmill;
        [SerializeField] private RunnerScenery scenery;
        [SerializeField] private Camera view;   // 하늘을 안개색으로 채울 카메라
        [SerializeField, Min(0f)] private float walkSpeed = 1.6f;   // 걷는 속도 (m/초)
        private FortressModel model;

        /// <summary>배경이 흐른 거리를 구독한다.</summary>
        private void Awake()
        {
            treadmill.OnScrolled += Walk;
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= Walk;
        }

        /// <summary>땅을 꾸미고 그 종족의 요새를 세워 걷게 한다.</summary>
        /// <param name="faction">요새를 보일 종족</param>
        /// <param name="theme">지나갈 땅</param>
        public void Show(FactionData faction, MapThemeData theme)
        {
            model = gameObject.AddComponent<FortressModel>();
            model.Build(faction);
            model.PlaceTower(faction.Starters[0].Model);
            scenery.SetTheme(theme, true);
            view.backgroundColor = theme.FogColor;
            treadmill.Speed = walkSpeed;
        }

        /// <summary>흐른 거리만큼 요새를 걷게 한다.</summary>
        /// <param name="step">흐른 거리 (m)</param>
        private void Walk(float step)
        {
            if (model != null) model.Advance(step);
        }
    }
}

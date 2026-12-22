using Sim;
using UnityEditor;
using UnityEngine;

namespace PvpStats
{
    // 통계 창에서 시뮬레이션을 시작한다: 설정을 SessionState에 두고 Bootstrap부터 Play한 뒤 SimRunner를 띄우고, 다 돌면 Play를 끈다
    [InitializeOnLoad]
    public static class SimLauncher
    {
        private const string PENDING_KEY = "Hoon.Sim.Pending";   // Play로 넘길 설정 (도메인이 다시 올라와도 남는다)

        public static SimRunner Current { get; private set; }   // 돌고 있는 시뮬레이션, 없으면 null

        /// <summary>Play 상태 변화를 구독한다.</summary>
        static SimLauncher()
        {
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        /// <summary>설정을 넘기고 Bootstrap부터 Play한다 (Start From Bootstrap이 꺼져 있으면 켠다).</summary>
        /// <param name="settings">시뮬레이션 설정</param>
        public static void Start(SimSettings settings)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || settings.TotalRuns <= 0)
            {
                return;
            }
            if (!BootstrapPlayModeStarter.IsEnabled)
            {
                BootstrapPlayModeStarter.SetEnabled(true);
            }
            SessionState.SetString(PENDING_KEY, JsonUtility.ToJson(settings));
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Play에 들어가면 기다리던 설정으로 SimRunner를 띄우고, 다 돌면 Play를 끈다.</summary>
        /// <param name="change">Play 상태 변화</param>
        private static void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Current = null;
                return;
            }
            string pending = SessionState.GetString(PENDING_KEY, "");
            if (change != PlayModeStateChange.EnteredPlayMode || pending == "")
            {
                return;
            }
            SessionState.EraseString(PENDING_KEY);
            Current = new GameObject(nameof(SimRunner)).AddComponent<SimRunner>();
            Current.OnFinished += EditorApplication.ExitPlaymode;
            Current.Begin(JsonUtility.FromJson<SimSettings>(pending));
        }
    }
}

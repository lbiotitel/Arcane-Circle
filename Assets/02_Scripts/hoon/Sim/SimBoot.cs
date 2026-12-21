#if ARCANE_SIM
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sim
{
    // 시뮬 전용 빌드의 시작점: 첫 씬보다 먼저 명령줄 설정으로 SimRunner를 띄우고, 다 돌면 프로그램을 끈다
    public static class SimBoot
    {
        /// <summary>명령줄 설정을 읽어 시뮬레이션을 시작하고 씬마다 소리를 끈다 (설정이 없으면 바로 끈다).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (!SimArgs.TryParse(Environment.GetCommandLineArgs(), out SimSettings settings))
            {
                Debug.LogError("[Sim] 명령줄에 시뮬레이션 설정이 없음: " + Environment.CommandLine);
                Application.Quit(1);
                return;
            }
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SimRunner runner = new GameObject(nameof(SimRunner)).AddComponent<SimRunner>();
            runner.OnFinished += HandleFinished;
            runner.Begin(settings);
        }

        /// <summary>씬이 올라오면 소리를 끈다 (Managers.Awake가 저장된 볼륨을 적용한 뒤라서 덮어쓰이지 않는다, 오디오 자체를 끄면 여러 프로세스의 로딩이 몇 분씩 느려진다).</summary>
        /// <param name="scene">올라온 씬</param>
        /// <param name="mode">올리는 방식</param>
        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AudioListener.volume = 0f;
        }

        /// <summary>정한 런을 다 돌면 프로그램을 끈다.</summary>
        private static void HandleFinished()
        {
            Application.Quit(0);
        }
    }
}
#endif

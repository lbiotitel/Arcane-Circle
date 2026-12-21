using System;
using System.Diagnostics;
using Sim;
using UnityEditor;
using UnityEngine;

namespace PvpStats
{
    // 시뮬 빌드 프로세스 하나: 프로세스 번호와 기록 파일을 기억해 진행을 읽고, 오래 멈추면 끈다 (도메인이 다시 올라와도 남는다)
    [Serializable]
    public class SimWorker
    {
        private const string PROCESS_NAME = "ArcaneSim";
        private const double STUCK_SECONDS = 300d;   // 이만큼 진행이 없으면 멈춘 것으로 보고 끈다

        [SerializeField] private int processId;
        [SerializeField] private string path;
        [SerializeField] private int runsTotal;
        [SerializeField] private int runsDone;
        [SerializeField] private double lastChange;   // 마지막으로 진행이 바뀐 에디터 시각
        [SerializeField] private bool exited;
        [SerializeField] private bool stuck;

        public string Path => path;
        public int RunsTotal => runsTotal;
        public int RunsDone => runsDone;
        public bool Exited => exited;
        public bool Stuck => stuck;
        public string LogPath => System.IO.Path.ChangeExtension(path, ".log");

        /// <summary>띄운 프로세스를 기억한다.</summary>
        /// <param name="processId">프로세스 번호</param>
        /// <param name="path">기록 파일 경로</param>
        /// <param name="runsTotal">맡은 런 수</param>
        public SimWorker(int processId, string path, int runsTotal)
        {
            this.processId = processId;
            this.path = path;
            this.runsTotal = runsTotal;
            lastChange = EditorApplication.timeSinceStartup;
        }

        /// <summary>진행 파일을 읽고, 프로세스가 끝났는지 보며, 오래 멈췄으면 끈다.</summary>
        public void Poll()
        {
            if (exited)
            {
                return;
            }
            int read = SimStore.ReadProgress(path);
            if (read > runsDone)
            {
                runsDone = read;
                lastChange = EditorApplication.timeSinceStartup;
            }
            Process process = Find();
            if (process == null)
            {
                runsDone = Mathf.Max(runsDone, SimStore.ReadProgress(path));
                exited = true;
                return;
            }
            if (EditorApplication.timeSinceStartup - lastChange > STUCK_SECONDS)
            {
                stuck = true;
                Kill();
            }
        }

        /// <summary>프로세스를 끈다 (런마다 저장하므로 돌던 런 하나만 잃는다).</summary>
        public void Kill()
        {
            Process process = Find();
            if (process != null)
            {
                process.Kill();
            }
            exited = true;
        }

        /// <summary>기억한 번호의 시뮬 프로세스를 찾는다.</summary>
        /// <returns>살아 있는 프로세스, 끝났거나 다른 프로그램이 번호를 이어 받았으면 null</returns>
        private Process Find()
        {
            try
            {
                Process process = Process.GetProcessById(processId);
                return !process.HasExited && process.ProcessName == PROCESS_NAME ? process : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Sim;
using UnityEditor;
using UnityEngine;

namespace PvpStats
{
    // 시뮬 빌드를 씨앗만 달리해 여러 개 동시에 돌리고, 묶음 폴더에 모이는 기록의 진행을 1초마다 읽는다
    [Serializable]
    public class SimBatch
    {
        private const double POLL_SECONDS = 1d;
        private const int SEED_STEP = 7919;   // 프로세스마다 씨앗 간격

        [SerializeField] private string folder = "";
        [SerializeField] private List<SimWorker> workers = new List<SimWorker>();
        private double lastPoll;

        public string Folder => folder;   // 지금(마지막) 묶음 폴더, 없으면 ""
        public IReadOnlyList<SimWorker> Workers => workers;
        public bool IsRunning => workers.Exists(worker => !worker.Exited);
        public int RunsDone => Sum(worker => worker.RunsDone);
        public int RunsTotal => Sum(worker => worker.RunsTotal);

        /// <summary>종족마다 런 수를 프로세스에 나눠 시뮬 빌드를 띄우고, 빌드의 밸런스 지문을 묶음 정보로 남긴다 (묶음 폴더는 시각_성향).</summary>
        /// <param name="settings">묶음 전체 설정</param>
        /// <param name="processCount">동시에 띄울 프로세스 수</param>
        public void Start(SimSettings settings, int processCount)
        {
            folder = $"{SimStore.BATCH_FOLDER}/{DateTime.Now:yyyyMMdd_HHmmss}_{string.Join("+", settings.Styles)}";
            Directory.CreateDirectory(folder);
            BatchInfo build = BatchInfo.Load(BalancePrint.BUILD_PRINT_PATH);
            new BatchInfo(string.Join("+", settings.Styles), settings.TotalRuns, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), build?.BalanceHash ?? "", build?.Commit ?? "")
                .Save(BatchInfo.PathIn(folder));
            workers.Clear();
            int seed = Environment.TickCount;
            for (int i = 0; i < processCount; i++)
            {
                int runs = settings.RunsPerFaction / processCount + (i < settings.RunsPerFaction % processCount ? 1 : 0);
                if (runs == 0)
                {
                    continue;
                }
                SimSettings part = JsonUtility.FromJson<SimSettings>(JsonUtility.ToJson(settings));
                part.RunsPerFaction = runs;
                part.Seed = seed + i * SEED_STEP;
                part.OutputPath = Path.GetFullPath($"{folder}/{i}.json");
                part.ValuesPath = settings.ValuesPath != "" ? Path.GetFullPath(settings.ValuesPath) : "";
                string log = Path.ChangeExtension(part.OutputPath, ".log");
                ProcessStartInfo info = new ProcessStartInfo(Path.GetFullPath(SimBuilder.EXE_PATH), $"-batchmode -nographics -logFile \"{log}\" {SimArgs.ToArgs(part)}")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                Process process = Process.Start(info);
                workers.Add(new SimWorker(process.Id, part.OutputPath, part.TotalRuns));
            }
            lastPoll = 0d;
        }

        /// <summary>1초가 지났으면 모든 프로세스의 진행을 읽는다.</summary>
        /// <returns>읽었는지 (창을 다시 그릴 때)</returns>
        public bool Poll()
        {
            if (EditorApplication.timeSinceStartup - lastPoll < POLL_SECONDS)
            {
                return false;
            }
            lastPoll = EditorApplication.timeSinceStartup;
            foreach (SimWorker worker in workers)
            {
                worker.Poll();
            }
            return true;
        }

        /// <summary>모든 프로세스를 끈다.</summary>
        public void Stop()
        {
            foreach (SimWorker worker in workers)
            {
                worker.Kill();
            }
        }

        /// <summary>프로세스마다의 값을 더한다.</summary>
        /// <param name="value">더할 값</param>
        /// <returns>합</returns>
        private int Sum(Func<SimWorker, int> value)
        {
            int sum = 0;
            foreach (SimWorker worker in workers)
            {
                sum += value(worker);
            }
            return sum;
        }
    }
}

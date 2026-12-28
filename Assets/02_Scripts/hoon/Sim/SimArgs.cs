using System;
using System.Collections.Generic;
using System.Globalization;
using RunSystem;

namespace Sim
{
    // 시뮬 빌드에 넘기는 명령줄과 SimSettings를 서로 바꾼다
    public static class SimArgs
    {
        private const string FLAG = "-sim";
        private const string STYLE = "-simStyle";
        private const string FACTIONS = "-simFactions";
        private const string RUNS = "-simRuns";
        private const string STEP = "-simStep";
        private const string SEED = "-simSeed";
        private const string OUT = "-simOut";
        private const string VALUES = "-simValues";

        /// <summary>설정을 명령줄 인자 글로 바꾼다.</summary>
        /// <param name="settings">시뮬레이션 설정</param>
        /// <returns>명령줄 인자</returns>
        public static string ToArgs(SimSettings settings)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            return $"{FLAG} {STYLE} {string.Join(",", settings.Styles)} {FACTIONS} {string.Join(",", settings.Factions)} {RUNS} {settings.RunsPerFaction.ToString(culture)} "
                + $"{STEP} {settings.StepSeconds.ToString("R", culture)} {SEED} {settings.Seed.ToString(culture)} {OUT} \"{settings.OutputPath}\""
                + (settings.ValuesPath != "" ? $" {VALUES} \"{settings.ValuesPath}\"" : "");
        }

        /// <summary>명령줄에서 설정을 읽는다.</summary>
        /// <param name="args">명령줄 인자</param>
        /// <param name="settings">읽은 설정</param>
        /// <returns>-sim이 있고 모든 값을 읽었는지 (배운 가치 성향이면 가치표 경로도)</returns>
        public static bool TryParse(string[] args, out SimSettings settings)
        {
            settings = new SimSettings();
            settings.Styles.Clear();
            Dictionary<string, string> values = new Dictionary<string, string>();
            bool found = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == FLAG)
                {
                    found = true;
                }
                else if (args[i].StartsWith(FLAG, StringComparison.Ordinal) && i + 1 < args.Length)
                {
                    values[args[i]] = args[++i];
                }
            }
            if (!found || !values.TryGetValue(STYLE, out string style) || !values.TryGetValue(FACTIONS, out string factions) || !values.TryGetValue(RUNS, out string runs)
                || !values.TryGetValue(STEP, out string step) || !values.TryGetValue(SEED, out string seed) || !values.TryGetValue(OUT, out string output))
            {
                return false;
            }
            CultureInfo culture = CultureInfo.InvariantCulture;
            if (!int.TryParse(runs, NumberStyles.Integer, culture, out int parsedRuns)
                || !float.TryParse(step, NumberStyles.Float, culture, out float parsedStep) || !int.TryParse(seed, NumberStyles.Integer, culture, out int parsedSeed))
            {
                return false;
            }
            foreach (string name in style.Split(','))
            {
                if (!Enum.TryParse(name, out EBotStyle parsedStyle))
                {
                    return false;
                }
                settings.Styles.Add(parsedStyle);
            }
            foreach (string name in factions.Split(','))
            {
                if (!Enum.TryParse(name, out EFaction faction))
                {
                    return false;
                }
                settings.Factions.Add(faction);
            }
            settings.RunsPerFaction = parsedRuns;
            settings.StepSeconds = parsedStep;
            settings.Seed = parsedSeed;
            settings.OutputPath = output;
            settings.ValuesPath = values.TryGetValue(VALUES, out string valuesPath) ? valuesPath : "";
            if (settings.Styles.Contains(EBotStyle.Learned) && settings.ValuesPath == "")
            {
                return false;
            }
            return settings.Styles.Count > 0 && settings.Factions.Count > 0 && parsedRuns > 0 && parsedStep > 0f && output != "";
        }
    }
}

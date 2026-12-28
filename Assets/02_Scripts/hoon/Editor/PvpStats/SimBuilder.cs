using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PvpStats
{
    // 화면 없는 시뮬 전용 Windows 빌드를 만든다: ARCANE_SIM 정의를 이 빌드에만 넣고, 빌드하는 동안만 제품 이름을 바꿔 실제 게임과 PlayerPrefs가 섞이지 않게 한다
    public static class SimBuilder
    {
        public const string EXE_PATH = "Builds/SimBuild/ArcaneSim.exe";   // Library 안에는 빌드할 수 없어 git 제외 폴더인 Builds에 둔다
        private const string DEFINE = "ARCANE_SIM";
        private const string PRODUCT_NAME = "Arcane Circle Sim";

        public static bool Exists => File.Exists(EXE_PATH);
        public static string BuiltAt => Exists ? File.GetLastWriteTime(EXE_PATH).ToString("MM-dd HH:mm") : "";   // 마지막 빌드 시각, 없으면 ""

        /// <summary>Addressables 콘텐츠와 시뮬 빌드를 만들고, 빌드에 들어간 밸런스 지문을 빌드 옆에 남긴다.</summary>
        /// <returns>둘 다 성공했는지</returns>
        public static bool Build()
        {
            BatchInfo print = new BatchInfo("", 0, System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"), BalancePrint.Current(), BalancePrint.Commit());
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult content);
            if (!string.IsNullOrEmpty(content.Error))
            {
                Debug.LogError("[Sim] Addressables 빌드 실패: " + content.Error);
                return false;
            }
            string productName = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = PRODUCT_NAME;
                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    locationPathName = EXE_PATH,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    extraScriptingDefines = new[] { DEFINE },
                    options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"[Sim] 시뮬 빌드 실패: {report.summary.result}, 에러 {report.summary.totalErrors}개");
                    return false;
                }
                print.Save(BalancePrint.BUILD_PRINT_PATH);
                Debug.Log($"[Sim] 시뮬 빌드 끝: {EXE_PATH} ({report.summary.totalTime.TotalMinutes:0.0}분, 밸런스 {print.BalanceHash})");
                return true;
            }
            finally
            {
                PlayerSettings.productName = productName;
                AssetDatabase.SaveAssets();   // 빌드가 바꾼 값으로 디스크에 저장한 설정 파일을 되돌린 값으로 다시 쓴다
            }
        }
    }
}

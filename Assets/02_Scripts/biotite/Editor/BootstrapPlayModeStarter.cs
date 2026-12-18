using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

[assembly: PrebuildSetup(typeof(BootstrapPlayModeStarter.TestRunGuard))]

// Tools 메뉴 토글, 켜면 어느 씬에서 플레이해도 Bootstrap 씬부터 시작하고 끄면 현재 씬부터 시작한다
[InitializeOnLoad]
public static class BootstrapPlayModeStarter
{
    private const string MENU_PATH = "Tools/Start From Bootstrap";
    private const string PREF_KEY = "ArcaneCircle.StartFromBootstrap";
    private const string TEST_RUN_KEY = "ArcaneCircle.StartFromBootstrap.TestRun";
    private const string BOOTSTRAP_SCENE_PATH = "Assets/01_Scenes/Bootstrap.unity";
    private const string MODEL_SCENE_PATH = "Assets/01_Scenes/ModelScene.unity";   // 혼자 도는 확인용 씬, 열려 있으면 그 씬부터 시작

    public static bool IsEnabled => EditorPrefs.GetBool(PREF_KEY, true);

    // 테스트 실행 중인지, 도메인 리로드에도 유지되도록 SessionState에 둔다
    private static bool IsTestRunning
    {
        get => SessionState.GetBool(TEST_RUN_KEY, false);
        set => SessionState.SetBool(TEST_RUN_KEY, value);
    }

    /// <summary>테스트 종료 콜백과 Play 종료 이벤트를 구독하고 현재 설정을 적용한다.</summary>
    static BootstrapPlayModeStarter()
    {
        ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new TestRunCallbacks());
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        EditorSceneManager.activeSceneChangedInEditMode += HandleActiveSceneChanged;
        EditorApplication.delayCall += Apply;
    }

    /// <summary>켜짐/꺼짐 설정을 저장하고 바로 적용한다.</summary>
    /// <param name="enabled">true면 Bootstrap부터, false면 현재 씬부터 시작</param>
    public static void SetEnabled(bool enabled)
    {
        EditorPrefs.SetBool(PREF_KEY, enabled);
        Apply();
    }

    /// <summary>Play를 시작할 씬을 정한다.</summary>
    /// <param name="enabled">토글이 켜져 있는지</param>
    /// <param name="isTestRun">테스트 실행 중인지</param>
    /// <returns>Bootstrap 씬, 지정하지 않으면 null (현재 씬부터 시작)</returns>
    public static SceneAsset ResolveStartScene(bool enabled, bool isTestRun)
    {
        if (!enabled || isTestRun)
        {
            return null;
        }

        SceneAsset bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(BOOTSTRAP_SCENE_PATH);
        if (bootstrap == null)
        {
            Logger.LogWarning($"[BootstrapPlayModeStarter] '{BOOTSTRAP_SCENE_PATH}' not found. Play mode starts from the current scene.");
        }
        return bootstrap;
    }

    /// <summary>메뉴를 누르면 켜짐/꺼짐을 바꾼다.</summary>
    [MenuItem(MENU_PATH, false)]
    private static void Toggle()
    {
        SetEnabled(!IsEnabled);
    }

    /// <summary>메뉴에 현재 켜짐 상태를 체크 표시한다.</summary>
    /// <returns>메뉴를 누를 수 있는지 (항상 true)</returns>
    [MenuItem(MENU_PATH, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MENU_PATH, IsEnabled);
        return true;
    }

    /// <summary>에디트 모드일 때 설정과 테스트 실행 여부에 맞춰 플레이 시작 씬을 지정한다 (모델 씬이 열려 있으면 그 씬부터).</summary>
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }
        bool modelScene = SceneManager.GetActiveScene().path == MODEL_SCENE_PATH;
        EditorSceneManager.playModeStartScene = modelScene ? null : ResolveStartScene(IsEnabled, IsTestRunning);
    }

    /// <summary>열린 씬이 바뀌면 시작 씬을 다시 정한다.</summary>
    /// <param name="previous">닫힌 씬</param>
    /// <param name="next">새로 연 씬</param>
    private static void HandleActiveSceneChanged(Scene previous, Scene next)
    {
        Apply();
    }

    /// <summary>에디트 모드로 돌아오면 설정을 다시 적용한다.</summary>
    /// <param name="state">바뀐 Play 모드 상태</param>
    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            Apply();
        }
    }

    // 테스트가 Play 모드에 들어가기 전에 호출되어 시작 씬 지정을 해제한다
    public class TestRunGuard : IPrebuildSetup
    {
        /// <summary>테스트 실행으로 표시하고 플레이 시작 씬을 비운다.</summary>
        public void Setup()
        {
            IsTestRunning = true;
            EditorSceneManager.playModeStartScene = null;
        }
    }

    // 테스트 실행이 끝나면 표시를 지우고 설정을 다시 적용한다
    private class TestRunCallbacks : ICallbacks
    {
        /// <summary>테스트 실행 시작, 할 일 없음.</summary>
        /// <param name="testsToRun">실행할 테스트</param>
        public void RunStarted(ITestAdaptor testsToRun)
        {
        }

        /// <summary>테스트 실행 표시를 지우고 설정을 다시 적용한다.</summary>
        /// <param name="result">실행 결과</param>
        public void RunFinished(ITestResultAdaptor result)
        {
            IsTestRunning = false;
            Apply();
        }

        /// <summary>테스트 하나 시작, 할 일 없음.</summary>
        /// <param name="test">시작한 테스트</param>
        public void TestStarted(ITestAdaptor test)
        {
        }

        /// <summary>테스트 하나 종료, 할 일 없음.</summary>
        /// <param name="result">테스트 결과</param>
        public void TestFinished(ITestResultAdaptor result)
        {
        }
    }
}

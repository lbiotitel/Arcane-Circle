using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Bootstrap 씬 경유 흐름 검증
public class BootstrapTests
{
    private const float TIMEOUT_SECONDS = 5f;
    private const string EMPTY_SCENE = "BootstrapTestsEmpty";

    // 빈 씬으로 바꾸고 연 씬을 나중 것부터 내린다 (Title이 남으면 Managers를 찾다 다음 테스트를 깨뜨린다)
    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Scene emptyScene = SceneManager.CreateScene(EMPTY_SCENE);
        SceneManager.SetActiveScene(emptyScene);
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene != emptyScene) yield return SceneManager.UnloadSceneAsync(scene);
        }

        foreach (Managers managers in Object.FindObjectsByType<Managers>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(managers.gameObject);
        }
    }

    // Bootstrap 씬을 로드하면 Title이 additive로 쌓여 활성 씬이 되고 Bootstrap과 Managers는 그대로 남는다
    [UnityTest]
    public IEnumerator LoadBootstrap_StacksTitleAdditively()
    {
        SceneManager.LoadScene("Bootstrap");

        float elapsed = 0f;
        while (SceneManager.GetActiveScene().name != "Title" && elapsed < TIMEOUT_SECONDS)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.AreEqual("Title", SceneManager.GetActiveScene().name);
        Assert.IsTrue(SceneManager.GetSceneByName("Bootstrap").isLoaded);
        Assert.AreEqual("Bootstrap", Object.FindFirstObjectByType<Managers>().gameObject.scene.name);
        Assert.IsNotNull(Managers.Scene);
    }
}

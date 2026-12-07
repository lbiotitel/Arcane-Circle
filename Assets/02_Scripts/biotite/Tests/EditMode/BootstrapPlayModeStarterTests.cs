using NUnit.Framework;
using UnityEditor;

// Bootstrap부터 시작 토글의 설정 저장과 시작 씬 결정 규칙 검증
public class BootstrapPlayModeStarterTests
{
    private bool originalEnabled;

    [SetUp]
    public void SetUp()
    {
        originalEnabled = BootstrapPlayModeStarter.IsEnabled;
    }

    [TearDown]
    public void TearDown()
    {
        BootstrapPlayModeStarter.SetEnabled(originalEnabled);
    }

    // SetEnabled로 바꾼 켜짐/꺼짐 상태가 저장된다
    [TestCase(true)]
    [TestCase(false)]
    public void SetEnabled_SavesState(bool enabled)
    {
        BootstrapPlayModeStarter.SetEnabled(enabled);

        Assert.AreEqual(enabled, BootstrapPlayModeStarter.IsEnabled);
    }

    // 켜져 있고 테스트 실행이 아니면 Bootstrap 씬부터 시작한다
    [Test]
    public void ResolveStartScene_EnabledAndNotTestRun_ReturnsBootstrap()
    {
        SceneAsset scene = BootstrapPlayModeStarter.ResolveStartScene(true, false);

        Assert.AreEqual("Assets/01_Scenes/Bootstrap.unity", AssetDatabase.GetAssetPath(scene));
    }

    // 꺼져 있으면 시작 씬을 지정하지 않아 현재 씬부터 시작한다
    [Test]
    public void ResolveStartScene_Disabled_ReturnsNull()
    {
        Assert.IsNull(BootstrapPlayModeStarter.ResolveStartScene(false, false));
    }

    // 켜져 있어도 PlayMode 테스트 실행이면 시작 씬을 지정하지 않는다
    [Test]
    public void ResolveStartScene_TestRun_ReturnsNull()
    {
        Assert.IsNull(BootstrapPlayModeStarter.ResolveStartScene(true, true));
    }
}

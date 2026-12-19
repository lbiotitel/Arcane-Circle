using Stats;
using UnityEditor;

namespace RunSystem.Tests
{
    // 테스트에서 쓸 공용 기본 스탯
    public static class TestStats
    {
        // 기본값만 가진 스탯을 만든다
        public static StatContainer Create()
        {
            return new StatBlock().CreateStats(AssetDatabase.LoadAssetAtPath<DefaultStats>("Assets/05_ScriptableObjects/Stats/DefaultStats.asset").Stats);
        }
    }
}

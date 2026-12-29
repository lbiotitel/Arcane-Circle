using System;
using System.Linq;
using UnityEditor;
using CastleSystem;

// 플레이하지 않을 때(기물 에디터·EditMode 테스트)도 상태이상 데이터를 읽도록 팩토리를 채운다
public class StatusFactoryEditorLoader : AssetPostprocessor
{
    private const string STATUS_FOLDER = "Assets/05_ScriptableObjects/Status";

    /// <summary>스크립트를 다시 읽었거나 상태이상 에셋이 바뀌면 다시 채운다 (플레이 중에는 게임이 직접 불러온다).</summary>
    /// <param name="imported">들여온 에셋 경로</param>
    /// <param name="deleted">지운 에셋 경로</param>
    /// <param name="moved">옮긴 뒤 경로</param>
    /// <param name="movedFrom">옮기기 전 경로</param>
    /// <param name="didDomainReload">스크립트를 다시 읽었는지</param>
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom, bool didDomainReload)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!didDomainReload && !imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(path => path.StartsWith(STATUS_FOLDER, StringComparison.Ordinal))) return;
        StatusFactory.Init(AssetDatabase.FindAssets($"t:{nameof(StatusData)}", new[] { STATUS_FOLDER })
            .Select(guid => AssetDatabase.LoadAssetAtPath<StatusData>(AssetDatabase.GUIDToAssetPath(guid))));
    }
}

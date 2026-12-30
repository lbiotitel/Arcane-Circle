using System.IO;
using Pvp;
using UnityEngine;

namespace RunSaving
{
    // 저장한 도전 하나를 들고 파일과 맞춘다
    public static class RunSaveStore
    {
        // 에디터 Play는 빌드의 저장과 섞이지 않게 따로 둔다
        private static readonly RunSaveFile file = new RunSaveFile(Path.Combine(Application.persistentDataPath, Application.isEditor ? "run_editor.json" : "run.json"));
        private static bool isLoaded;
        private static RunSave current;

        public static RunSave Current   // 저장한 도전, 없으면 null
        {
            get
            {
                if (!isLoaded)
                {
                    isLoaded = true;
                    current = file.Read();
                }
                return current;
            }
        }

        public static bool HasSave => Current != null && !Current.IsOver;   // 이어할 수 있는 도전이 있는지
        public static RunSave Resuming { get; set; }   // 다음에 열 게임 씬에서 이어할 도전, 새 도전이면 null

        /// <summary>도전을 저장한다.</summary>
        /// <param name="save">저장할 도전</param>
        public static void Save(RunSave save)
        {
            isLoaded = true;
            current = save;
            file.Write(save);
        }

        /// <summary>서버와 맞춰 볼 값이 바뀌었으면 그 도전을 다시 쓴다 (지금 저장한 도전의 값이 아니면 넘어간다).</summary>
        /// <param name="server">바뀐 값</param>
        public static void Refresh(PvpRun server)
        {
            if (Current != null && Current.Server == server)
            {
                file.Write(Current);
            }
        }

        /// <summary>저장한 도전을 지운다.</summary>
        public static void Delete()
        {
            isLoaded = true;
            current = null;
            file.Delete();
        }
    }
}

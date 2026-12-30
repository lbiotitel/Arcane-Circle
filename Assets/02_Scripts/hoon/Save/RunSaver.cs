using CastleSystem;
using Cysharp.Threading.Tasks;
using Pvp;
using RunSystem;

namespace RunSaving
{
    // 도전 중 자동 저장: 준비 중 성이나 상점이 바뀔 때, 상대를 찾았을 때, 결과가 나왔을 때 저장한다
    public class RunSaver
    {
        private readonly RunContext context;
        private bool isPreparing;   // 준비 중인지, 이때만 성과 상점이 바뀔 때마다 저장한다
        private bool isRoundOver;   // 결과까지 반영했는지
        private bool isResumed;     // 이어한 준비라 새 판으로 넘기지 않을지
        private bool isDirty;       // 이번 프레임 끝에 저장할지
        private bool isClosed;      // 저장하고 나갔거나 포기해서 더 저장하지 않는지

        public bool IsSaved { get; }   // 저장하는 모드인지, 아니면 아무것도 쓰지 않는다
        public CastleSnapshot Opponent { get; private set; }   // 이번 판에 찾은 상대, 찾기 전이면 null
        public bool IsOver => context.Record.IsOver;
        public int ForfeitCost => RunSaveStore.Current != null ? RunSaveStore.Current.ForfeitCost : 0;

        /// <summary>판 묶음을 받고 성과 상점이 바뀌는 것을 구독한다 (둘 다 판과 함께 사라져 풀지 않는다).</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="isSaved">저장하는 모드인지</param>
        public RunSaver(RunContext context, bool isSaved)
        {
            this.context = context;
            IsSaved = isSaved;
            context.Layout.OnChanged += HandleChanged;
            context.Shop.OnChanged += HandleChanged;
        }

        /// <summary>저장한 도전을 되살린다 (대결 중에 나갔으면 그 판의 준비로 돌아가고 상대는 그대로다).</summary>
        /// <param name="save">저장한 도전</param>
        public void Restore(RunSave save)
        {
            save.Restore(context);
            isResumed = !save.IsRoundOver;
            Opponent = save.Opponent;
        }

        /// <summary>이어한 준비인지 한 번만 알려 준다.</summary>
        /// <returns>이어한 준비인지 (판·골드·상점을 새로 주지 않는다)</returns>
        public bool TakeResumed()
        {
            bool wasResumed = isResumed;
            isResumed = false;
            return wasResumed;
        }

        /// <summary>준비가 시작되면 저장한다.</summary>
        public void BeginPrep()
        {
            isPreparing = true;
            isRoundOver = false;
            Save();
        }

        /// <summary>상대를 찾으면 대결이 시작되기 전에 저장한다 (대결 중에 나가면 이 저장으로 돌아온다).</summary>
        /// <param name="opponent">상대 배치</param>
        public void BeginDuel(CastleSnapshot opponent)
        {
            isPreparing = false;
            Opponent = opponent;
            Save();
        }

        /// <summary>대결 결과를 반영한 판을 저장한다.</summary>
        public void EndDuel()
        {
            isRoundOver = true;
            Opponent = null;
            Save();
        }

        /// <summary>저장하고, 나가는 동안 바뀌는 것은 더 저장하지 않는다 (준비 중이 아니면 이미 저장해 두었다).</summary>
        public void SaveAndClose()
        {
            if (isPreparing)
            {
                Save();
            }
            isClosed = true;
        }

        /// <summary>도전을 포기해 저장을 지우고 정산한다.</summary>
        public void Forfeit()
        {
            isClosed = true;
            PvpServer.Forfeit();
        }

        /// <summary>준비 중에 성이나 상점이 바뀌면 이번 프레임 끝에 한 번 저장한다.</summary>
        private void HandleChanged()
        {
            if (!isPreparing || isDirty)
            {
                return;
            }
            isDirty = true;
            SaveLater().Forget();
        }

        /// <summary>프레임 끝까지 기다렸다가 아직 준비 중이면 저장한다.</summary>
        private async UniTaskVoid SaveLater()
        {
            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            isDirty = false;
            if (isPreparing)
            {
                Save();
            }
        }

        /// <summary>지금 판을 저장한다 (저장하지 않는 모드나 밸런스 시뮬레이션이면 하지 않는다).</summary>
        private void Save()
        {
            if (IsSaved && !isClosed && !PvpServer.Offline)
            {
                RunSaveStore.Save(new RunSave(context, isRoundOver, Opponent, PvpServer.Run));
            }
        }
    }
}

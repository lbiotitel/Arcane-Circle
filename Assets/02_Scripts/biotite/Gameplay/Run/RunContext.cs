using Currencies;
using Items;
using StateMachineSystem;
using Stats;
using UISystem;
using WagonSystem;

namespace RunSystem
{
    // 판 진행 상태들이 함께 쓰는 판 데이터·월드·창 묶음, RunnerController가 채운다
    public class RunContext
    {
        public StateMachine Machine { get; set; }
        public EFaction Faction { get; set; }   // 계약한 종족
        public int Day { get; set; }             // 이번 판 몇째 날 (출발할 때 오른다)

        public float DayLength { get; set; }    // 하루에 달리는 거리 (m)
        public float NightHeal { get; set; }    // 밤에 채우는 체력 (최대 체력 비율)

        public RunDeck Deck { get; set; }
        public RegionRoute Route { get; set; }
        public KillRewards Rewards { get; set; }
        public WagonLayout Layout { get; set; }
        public BattleRun Run { get; set; }      // 짐 더미와 판 동안 들고 다니는 가방
        public CurrencyContainer Wallet { get; set; }
        public double StartEssence { get; set; }   // 판을 시작할 때의 정수, 정산에서 얻은 양을 구한다
        public MorningShop Shop { get; set; }

        public Wagon WagonEntity { get; set; }   // 적이 노리는 마차 (체력·스탯)
        public float WalkSpeedScale { get; set; }   // 이동 속도 스탯에 곱할 배율
        public RunnerSpawner Spawner { get; set; }
        public RunnerTreadmill Treadmill { get; set; }
        public RunnerWagon Wagon { get; set; }
        public RunCamera Camera { get; set; }    // 준비 중 내려다보는 시점으로 바꾼다

        public RunnerHUD HUD { get; set; }
        public RunnerPrepPanel PrepPanel { get; set; }
        public RunScreenLayout ScreenLayout { get; set; }   // 준비 중엔 옆 패널을 빼고 화면을 넓힌다
        public PartUpgradeUI UpgradeUI { get; set; }
        public PartCardUI CardUI { get; set; }
        public BackpackUI BackpackUI { get; set; }
        public MorningShopUI ShopUI { get; set; }

        /// <summary>이동 속도 스탯에 배율을 곱한 달리는 속도를 구한다.</summary>
        /// <returns>달리는 속도 (m/초)</returns>
        public float WalkSpeed()
        {
            return (float)WagonEntity.Stats.GetValue(EStatType.MoveSpeed) * WalkSpeedScale;
        }

        /// <summary>가방 칸 수(짐칸으로 오르는 스탯)를 구한다.</summary>
        /// <returns>열린 칸 수</returns>
        public int BagSlots()
        {
            return (int)WagonEntity.Stats.GetValue(EStatType.BackpackSlots);
        }

        /// <summary>마차·적·포탑·호위병을 멈춘다.</summary>
        public void StopWorld()
        {
            Treadmill.Speed = 0f;
            Spawner.ClearAlive();
            Spawner.enabled = false;
            Wagon.SetFiring(false);
        }
    }
}

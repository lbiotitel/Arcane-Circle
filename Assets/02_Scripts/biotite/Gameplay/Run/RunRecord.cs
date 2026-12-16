namespace RunSystem
{
    // 판 하나의 성적: 몇 번째 판인지, 남은 하트, 모은 트로피 (트로피를 다 모으거나 하트를 다 잃으면 끝난다)
    public class RunRecord
    {
        public const int MAX_HEARTS = 5;
        public const int GOAL_TROPHIES = 10;

        public int Round { get; private set; }      // 지금 준비하거나 싸우는 판 (1부터)
        public int Hearts { get; private set; } = MAX_HEARTS;
        public int Trophies { get; private set; }

        public bool IsCleared => Trophies >= GOAL_TROPHIES;   // 트로피를 다 모아 이긴 채 끝났는지
        public bool IsOver => IsCleared || Hearts <= 0;

        /// <summary>다음 판을 시작한다.</summary>
        public void NextRound()
        {
            Round++;
        }

        /// <summary>이겨서 트로피를 하나 얻는다.</summary>
        public void Win()
        {
            Trophies++;
        }

        /// <summary>져서 하트를 하나 잃는다.</summary>
        public void Lose()
        {
            Hearts--;
        }
    }
}

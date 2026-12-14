using System;
using System.Collections.Generic;
using Currencies;
using Items;

namespace RunSystem
{
    // 적이 죽으면 처치 수를 세고 정수를 지갑에, 굴린 전리품을 짐 더미에 넣는다
    public class KillRewards : IDisposable
    {
        private readonly RunnerSpawner spawner;
        private readonly CurrencyContainer wallet;
        private readonly LootContainer pile;   // 낮에 쌓이는 짐 더미
        private readonly List<(LootData loot, int count)> rolled = new List<(LootData loot, int count)>();
        private readonly System.Random random = new System.Random();

        public int Kills { get; private set; }   // 이번 판 처치 수

        /// <summary>스포너의 처치 이벤트를 구독한다.</summary>
        /// <param name="spawner">적 스포너</param>
        /// <param name="wallet">정수를 넣을 지갑</param>
        /// <param name="pile">전리품을 쌓을 짐 더미</param>
        public KillRewards(RunnerSpawner spawner, CurrencyContainer wallet, LootContainer pile)
        {
            this.spawner = spawner;
            this.wallet = wallet;
            this.pile = pile;
            spawner.OnEnemyKilled += HandleKilled;
        }

        /// <summary>처치 수를 0으로 되돌린다.</summary>
        public void Reset()
        {
            Kills = 0;
        }

        /// <summary>처치 수를 세고 정수와 전리품을 준다.</summary>
        /// <param name="enemy">죽은 적</param>
        private void HandleKilled(RunnerEnemy enemy)
        {
            Kills++;
            wallet.Add(ECurrencyType.Essence, enemy.Data.EssenceReward);
            enemy.Data.LootTable.Roll(random, rolled);
            foreach ((LootData loot, int count) in rolled) pile.Add(loot, count);
        }

        /// <summary>처치 이벤트 구독을 푼다.</summary>
        public void Dispose()
        {
            spawner.OnEnemyKilled -= HandleKilled;
        }
    }
}

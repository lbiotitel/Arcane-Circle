namespace Study
{
    // 하는 일: 몸에 달려서 쏜다 (실제: CastleSystem.Turret)
    public class Turret
    {
        private const double DAMAGE = 40d;

        private readonly PartBody body;   // 이 포탑이 달린 몸

        /// <summary>포탑을 몸에 단다.</summary>
        /// <param name="body">달릴 몸</param>
        public Turret(PartBody body)
        {
            this.body = body;
        }

        /// <summary>부서지지 않았으면 상대를 한 번 쏜다.</summary>
        /// <param name="enemy">맞을 몸</param>
        /// <returns>쐈는지</returns>
        public bool Tick(PartBody enemy)
        {
            if (body.Part.Duel.IsBroken) return false;
            enemy.Hit(DAMAGE);
            return true;
        }
    }
}

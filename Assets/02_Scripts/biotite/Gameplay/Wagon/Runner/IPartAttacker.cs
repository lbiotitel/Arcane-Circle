namespace WagonSystem
{
    // 마차 기물에 딸려 피해를 주는 것 (포탑·병사·기물 자신), 준 피해를 그 기물 몫으로 센다
    public interface IPartAttacker
    {
        public PlacedPart Part { get; }          // 딸린 기물
        public IStatusTarget Striker { get; }    // 때린 몸 (포탑을 단 기물·병사), 폭발처럼 몸이 없으면 null (가시·반사를 받고 회피 대상이 된다)
    }
}

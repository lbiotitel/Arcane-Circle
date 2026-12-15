namespace WagonSystem
{
    // 마차 부품에 딸려 싸우는 개체 (포탑·병사), 준 피해를 그 부품 몫으로 센다
    public interface IPartAttacker
    {
        public PlacedPart Part { get; }   // 딸린 부품
    }
}

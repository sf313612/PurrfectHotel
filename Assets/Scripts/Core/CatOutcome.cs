public readonly struct CatOutcome
{
    public readonly string CatId;
    public readonly bool Missed;
    public readonly float Comfort;
    public readonly int Coins;
    public readonly int Stars;

    public CatOutcome(string catId, bool missed, float comfort, int coins, int stars)
    {
        CatId = catId;
        Missed = missed;
        Comfort = comfort;
        Coins = coins;
        Stars = stars;
    }
}

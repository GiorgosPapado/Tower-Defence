/// <summary>Stars of a finished campaign map: 3 = no life lost, 2 = half or more left, 1 = won. A loss has none.</summary>
public static class StarRating
{
    public const int Max = 3;

    public static int For(bool win, int livesLeft, int startLives)
    {
        if (!win || livesLeft <= 0) return 0;
        if (livesLeft >= startLives) return 3;
        return livesLeft * 2 >= startLives ? 2 : 1;
    }
}

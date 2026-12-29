namespace Unnamed.Components.UI;

public readonly struct ScoreDigit
{
    public ScoreDigit(int value)
    {
        if (value is < 0 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Digit value must be between 0 and 9.");
        }

        this.Value = value;
    }

    public int Value { get; }
}
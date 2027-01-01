namespace Unnamed.Components.Tags;

public struct TriggerStageEnd(float timeRequired)
{
    public float TimeRemaining = timeRequired;
}
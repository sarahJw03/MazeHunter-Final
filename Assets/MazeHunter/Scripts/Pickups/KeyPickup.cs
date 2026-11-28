namespace MazeHunter
{
    /// <summary>A key counts toward opening the exit door.</summary>
    public class KeyPickup : Pickup
    {
        protected override void OnCollected()
        {
            LevelManager.Instance.CollectKey();
        }
    }
}

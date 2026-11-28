namespace MazeHunter
{
    /// <summary>A coin adds to the saved coin total (spent on abilities).</summary>
    public class CoinPickup : Pickup
    {
        [UnityEngine.SerializeField] int value = 1;

        protected override void OnCollected()
        {
            GameData.AddCoins(value);
        }
    }
}

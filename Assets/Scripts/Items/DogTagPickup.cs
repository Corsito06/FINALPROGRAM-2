using UnityEngine;

public class DogTagPickup : CollectibleItem
{
    [SerializeField] private int scorePoints = 50;

    protected override bool ApplyEffect(GameObject player)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scorePoints);
        }

        return true;
    }
}

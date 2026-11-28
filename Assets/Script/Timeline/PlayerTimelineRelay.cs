using UnityEngine;

public class PlayerTimelineRelay : MonoBehaviour
{
    private GameObject GetPlayer()
    {
        return MapManager.Instance != null ? MapManager.Instance.player : null;
    }

    public void ShowPlayer()
    {
        GameObject player = GetPlayer();
        if (player == null) return;

        if (player.TryGetComponent(out PlayerLoadout loadout))
        {
            loadout.ShowPlayer();
        }
    }
}

using System.Collections;
using UnityEngine;

public class SavePoint : MonoBehaviour
{
    public Animator inkAni;
    public GameObject spawnPoint;
    private string spawnPointID;
    
    void Start()
    {
        spawnPointID = spawnPoint.GetComponent<SpawnPointInfo>().spawnPointID;
        GameEvent.OnGameLoaded += Load;
        GameEvent.OnGameSaved += Save;

        RefreshInkState();
    }

    void OnDestroy()
    {
        GameEvent.OnGameLoaded -= Load;
        GameEvent.OnGameSaved -= Save;
    }

    public void Trigger(Transform startPoint)
    {
        var save = SaveManager.Instance.CurrentSave;

        if (save.player == null) save.player = new PlayerStateData();

        save.player.spawnPoint = spawnPointID;
        save.player.spawnMap = MapManager.Instance.currentActiveMap;

        var player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            player.lastCheckpointPosition = spawnPoint.transform.position;
        }

        GameEvent.OnPlayerSave?.Invoke(startPoint);
        StartCoroutine(HandleAni());
    }

    private IEnumerator HandleAni()
    {
        yield return new WaitForSeconds(0.2f);
        SetInkUp();
    }

    private void Load()
    {
        RefreshInkState();
    }

    private void Save()
    {
        var data = SaveManager.Instance.CurrentSave.player;

        if (data == null || inkAni == null)
        {
            return;
        }


        if (this.spawnPointID != data.spawnPoint)
        {
            inkAni.ResetTrigger("inkUp");
            inkAni.SetTrigger("inkDown");
        }
    }

    private void RefreshInkState()
    {
        var data = SaveManager.Instance?.CurrentSave?.player;
        if (data == null || inkAni == null) return;

        if (spawnPointID == data.spawnPoint)
        {
            SetInkUp();
        }
    }

    private void SetInkUp()
    {
        if (inkAni == null) return;

        inkAni.ResetTrigger("inkDown");
        inkAni.SetTrigger("inkUp");
    }
}

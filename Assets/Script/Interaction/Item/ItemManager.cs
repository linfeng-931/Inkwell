using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class ItemManager : MonoBehaviour
{
    public static ItemManager Instance { get; private set; }

    public ItemData currentItem {get; private set;}

    private Dictionary<string, ItemData> itemDictionary = new Dictionary<string, ItemData>();
    private HashSet<string> loadedFiles = new HashSet<string>();
    private const string itemFolder = "Items";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadAllItemFiles();
    }

    private void LoadAllItemFiles()
    {
        TextAsset[] files = Resources.LoadAll<TextAsset>(itemFolder);
        foreach (TextAsset file in files)
        {
            LoadItemFile(file);
        }
    }

    private bool LoadItemFile(TextAsset file)
    {
        if (file == null || loadedFiles.Contains(file.name)) return false;

        ItemDatabase db = JsonConvert.DeserializeObject<ItemDatabase>(file.text);

        if (db == null || db.items == null)
        {
            return false;
        }

        foreach (var data in db.items)
        {
            if (!itemDictionary.ContainsKey(data.id))
            {
                itemDictionary.Add(data.id, data);
            }
        }

        loadedFiles.Add(file.name);
        Resources.UnloadAsset(file);
        return true;
    }

    public void ExecuteItemIntro(string id, bool isInNote)
    {
        ItemData item = GetItemData(id);
        if (item == null)
        {
            return;
        }

        currentItem = item;
        
        // disable player action
        GameEvent.OnInteractStateChanged.Invoke(true);

        // show ui
        if (isInNote)
        {
            GameEvent.OnItemIntroChange.Invoke();
        }
        else
        {
            GameEvent.OnItemIntroOpened.Invoke();
        }
    }

    public ItemData GetItemData(string id)
    {
        itemDictionary.TryGetValue(id, out ItemData item);
        return item;
    }

    /// <summary>
    /// catch obj and record in saveManager
    /// </summary>
    /// <param name="id"></param>
    /// <param name="amount"></param>
    public void PlayerGetItem(string id, bool autoSave = true, int amount = 1)
    {
        var save = SaveManager.Instance.CurrentSave;

        if (save.note == null)
        {
            save.note = new NoteData();
        }

        if (save.note.items == null)
        {
            save.note.items = new Dictionary<string, int>();
        }

        save.note.items.TryGetValue(id, out int count);
        save.note.items[id] = count + amount;

        if (autoSave)
        {
            SaveManager.Instance.SaveGame();
        }
    }
}

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventroyController : MonoBehaviour
{
    // item face cell
    [Header("Item Cells")]
    public Transform itemContainer;
    public Sprite defaultSprite;
    public string defaultContentID;

    private List<Image> itemImage = new List<Image>();
    private List<ItemCell> itemCell = new List<ItemCell>();
    private List<TextMeshProUGUI> itemText = new List<TextMeshProUGUI>();

    // record item data (static data)
    private List<ItemData> itemDatas = new List<ItemData>();

    // data
    // public int penLevel {get; private set;}
    // public int heartLevel {get; private set;}
    // public int healthLevel {get; private set;}
    // public Dictionary<string, int> items {get; private set;}

    void Awake()
    {
        foreach (Transform item in itemContainer)
        {
            itemImage.Add(item.GetComponent<Image>());
            itemCell.Add(item.GetComponent<ItemCell>());
            itemText.Add(item.GetChild(0).GetComponent<TextMeshProUGUI>());
        }

        GameEvent.OnGameLoaded += Load;
        GameEvent.OnGameSaved += Save;
        GameEvent.OnNormalItemChanged += UpdateItem;
    }

    void Start()
    {
        RebuildFromSave();
    }

    void OnDestroy()
    {
        GameEvent.OnGameLoaded -= Load;
        GameEvent.OnGameSaved -= Save;
        GameEvent.OnNormalItemChanged -= UpdateItem;
    }

    #region Save and Load
    private void Load()
    {
        RebuildFromSave();
    }

    private void Save()
    {
        GetNote();
    }

    private NoteData GetNote()
    {
        var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
        if (save == null) return null;

        if (save.note == null) save.note = new NoteData();
        if (save.note.items == null) save.note.items = new Dictionary<string, int>();

        return save.note;
    }

    private void RebuildFromSave()
    {
        NoteData note = GetNote();
        if (note == null) return;

        ClearItemCells();

        foreach (var pair in note.items)
        {
            if (pair.Value <= 0) continue;

            LoadNewItem(pair.Key);
            UpdateTextAmount(pair.Key, pair.Value);
        }
    }

    private void ClearItemCells()
    {
        itemDatas.Clear();

        for (int i = 0; i < itemCell.Count; i++)
        {
            itemCell[i].itemID = defaultContentID;
            itemImage[i].sprite = defaultSprite;
            itemText[i].gameObject.SetActive(false);
        }
    }
    #endregion

    #region Items
    public void UpdateItem(string id, int addAmount)
    {
        NoteData note = GetNote();
        if (note == null) return;

        // item already in inventory
        if (itemDatas.Find(item => item.id == id) != null)
        {
            note.items.TryGetValue(id, out int currentAmount);

            // if spend item
            if (addAmount < 0 && currentAmount >= Math.Abs(addAmount))
            {
                int finalAmount = currentAmount + addAmount;
                if (finalAmount > 0)
                {
                    note.items[id] = finalAmount;
                    UpdateTextAmount(id, finalAmount);
                }
                else
                {
                    note.items.Remove(id);
                    RemoveItem(id);
                }
            }
            else if (addAmount > 0)
            {
                note.items[id] = currentAmount + addAmount;
                UpdateTextAmount(id, note.items[id]);
            }
        }
        else if (addAmount > 0)
        {
            // handle new item
            if (!LoadNewItem(id)) return;
            note.items[id] = addAmount;
            UpdateTextAmount(id, addAmount);
        }
    }

    /// <summary>
    /// if item not in current list
    /// </summary>
    /// <param name="id"></param>
    private bool LoadNewItem(string id)
    {
        // find data
        ItemData itemData = ItemManager.Instance != null ? ItemManager.Instance.GetItemData(id) : null;
        if (itemData == null)
        {
            return false;
        }

        itemDatas.Add(itemData);
        Sprite loadedSprite = LoadIcon(itemData);

        // find empty cell
        int targetIndex = -1;
        for (int i = 0; i < itemCell.Count; i++)
        {
            if (itemCell[i].itemID == defaultContentID)
            {
                targetIndex = i;
                break;
            }
        }

        if (targetIndex != -1)
        {
            itemCell[targetIndex].itemID = id;
            itemImage[targetIndex].sprite = loadedSprite != null ? loadedSprite : defaultSprite;
        }
        else
        {
            // alert
        }

        return true;
    }

    /// <summary>
    /// remove item from inventory
    /// </summary>
    /// <param name="id"></param>
    private void RemoveItem(string id)
    {
        for (int i = 0; i < itemCell.Count; i++)
        {
            if (itemCell[i].itemID == id)
            {
                itemCell[i].itemID = defaultContentID;
                itemImage[i].sprite = defaultSprite;
                itemText[i].gameObject.SetActive(false);
                break;
            }
        }

        itemDatas.RemoveAll(item => item.id == id);
    }

    /// <summary>
    /// update the display number
    /// </summary>
    /// <param name="id"></param>
    /// <param name="num"></param>
    private void UpdateTextAmount(string id, int num)
    {
        for (int i = 0; i < itemCell.Count; i++)
        {
            if (itemCell[i].itemID == id)
            {
                itemText[i].gameObject.SetActive(true);
                itemText[i].text = num.ToString();
                break;
            }
        }
    }

    private Sprite LoadIcon(ItemData data)
    {
        IList<string> paths = data.stageIconPaths;
        if (paths == null || data.currentStage < 0 || data.currentStage >= paths.Count) return null;

        return Resources.Load<Sprite>(paths[data.currentStage]);
    }
    #endregion
}
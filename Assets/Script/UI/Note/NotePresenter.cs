using UnityEngine;
using UnityEngine.EventSystems;

public class NotePresenter : MonoBehaviour
{
    [SerializeField] private NoteView view;
    [SerializeField] private ItemIntroViewForNote itemIntroViewForNote;
    [SerializeField] private SettingView settingView;
    [SerializeField] private GameObject disButtonPanel;
    [SerializeField] private GameObject stampCursor;

    private CanvasGroup viewCanvasGroup;
    private NoteModel model;

    private bool isNoteOpen = false;

    // for story
    public bool canOpenNote {get; set;} = true;
    public bool canCloseNote {get; set;} = true;

    private void Awake()
    {
        viewCanvasGroup = view.GetComponent<CanvasGroup>();
        model = new NoteModel();
        view.Initialize(this);
        disButtonPanel.SetActive(false);
        stampCursor.SetActive(false);
    }

    private void Start()
    {
        model.Initialize(view.GetSubPageAmounts());
        model.majorIndex = 0; // set default page (0 = inventory)
        view.InitDefaultState(model.majorIndex, model.GetCurrentSubPage(), model.subPageAmount[model.majorIndex]);
        view.OnExit();
    }

    private void OnEnable()
    {
        GameEvent.OnToggleNote += ToggleNote;
        GameEvent.OnEnterStamp += EnterStamp;
        GameEvent.OnEndStamp += EndStamp;
    }

    private void OnDisable()
    {
        GameEvent.OnToggleNote -= ToggleNote;
        GameEvent.OnEnterStamp -= EnterStamp;
        GameEvent.OnEndStamp -= EndStamp;
    }

    public void SetCanOpenNote(bool canOpen)
    {
        if (!canOpen && isNoteOpen)
        {
            ToggleNote();
        }
        canOpenNote = canOpen;
    }

    public void ToggleNote()
    {
        if(!canOpenNote) return;
        if(!canCloseNote) return;

        if (isNoteOpen)
        {
            if (!UIManager.Instance.IsTopPanel(view)) return;
            UIManager.Instance.CloseTopPanel();
        }
        else
        {
            isNoteOpen = true;
            UIManager.Instance.OpenPanel(view);
            itemIntroViewForNote.RefreshItemPage(true);
            Reset();
            GameEvent.OnInteractStateChanged.Invoke(true);
            GameEvent.OnNoteStateChanged?.Invoke(true);
        }
    }

    public void OnMarkClicked(int newIndex)
    {
        if(model.majorIndex == newIndex || view.isAnimating) return;

        int lastIndex = model.majorIndex;
        model.majorIndex = newIndex;

        bool isFlipLeft = lastIndex < newIndex;
        view.SwitchMajorPage(lastIndex, newIndex, model.GetCurrentSubPage(), model.subPageAmount[newIndex], isFlipLeft);
    }

    public void OnArrowClicked(bool isLeft)
    {
        if(view.isAnimating) return;

        int currentSubPage = model.GetCurrentSubPage();
        int lastSubPage = currentSubPage;

        if(isLeft && currentSubPage > 0)
        {
            currentSubPage--;
        }
        else if(!isLeft && currentSubPage < model.subPageAmount[model.majorIndex] - 1)
        {
            currentSubPage++;
        }

        if(currentSubPage == lastSubPage) return;

        model.subPageIndexMemory[model.majorIndex] = currentSubPage;

        view.SwitchSubPage(model.majorIndex, lastSubPage, currentSubPage, model.subPageAmount[model.majorIndex]);
    }

    public void OnNoteClosedByUI()
    {
        if (!isNoteOpen) return;

        isNoteOpen = false;
        itemIntroViewForNote.RefreshItemPage(false);
        GameEvent.OnInteractStateChanged?.Invoke(false);
        GameEvent.OnNoteStateChanged?.Invoke(false);
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void Reset()
    {
        int lastIndex = model.majorIndex;
        model.majorIndex = 0;

        view.ForceChangePage(0, lastIndex, model.GetCurrentSubPage(), model.subPageAmount[0]);
        settingView.Reset();
    }

    public void DisInterable(bool canInterate)
    {
        disButtonPanel.SetActive(!canInterate);
    }

    public void EnterStamp()
    {
        canCloseNote = false;
        stampCursor.SetActive(true);

        int lastIndex = model.majorIndex;
        model.majorIndex = 2;

        view.ForceChangePage(2, lastIndex, model.GetCurrentSubPage(), model.subPageAmount[0]);
        DisInterable(false);
    }

    public void EndStamp()
    {
        canCloseNote = true;
        stampCursor.SetActive(false);
        DisInterable(true);
    }
}

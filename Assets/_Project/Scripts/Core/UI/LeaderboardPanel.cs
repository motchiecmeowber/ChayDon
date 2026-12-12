using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bảng xếp hạng (GDD 6.2.6): two tabs, Tổng xu and Cấp; the top 50 and the player's own row pinned at the bottom.
// The first time it opens it asks for a display name (3–16 characters), which Cài đặt can change later. Offline, it
// says so and the rest of the game is untouched.
public class LeaderboardPanel : MonoBehaviour
{
    static readonly Color TabOn = new Color32(0xFF, 0x65, 0x00, 0xFF);  // palette "cam"
    static readonly Color TabOff = new Color32(0xE4, 0xD8, 0xC2, 0xFF);
    static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public GameObject view;        // backdrop and card; the component's own object stays active
    public Button close;
    public Button backdrop;
    public Button coinsTab, levelTab;
    public RectTransform content;  // rows go here, under a scroll view
    public GameObject rowTemplate; // inactive; children Rank, Name, Value
    public GameObject meRow;       // pinned at the bottom, same children
    public TMP_Text status;

    [Header("Name prompt")]
    public GameObject prompt;
    public TMP_InputField nameInput;
    public TMP_Text promptHint;
    public Button save, cancel;

    readonly List<GameObject> rows = new List<GameObject>();
    string board = Online.CoinsBoard;
    bool openAfterName;
    int loading;  // ticket of the latest load, so an older answer arriving late is dropped

    void Awake()
    {
        close.onClick.AddListener(Hide);
        backdrop.onClick.AddListener(Hide);
        coinsTab.onClick.AddListener(() => Show(Online.CoinsBoard));
        levelTab.onClick.AddListener(() => Show(Online.LevelBoard));
        save.onClick.AddListener(SaveName);
        cancel.onClick.AddListener(() => prompt.SetActive(false));
        nameInput.characterLimit = Online.NameMax;
    }

    // From the trophy on the main screen; asks for a name first if there is none yet.
    public void Open()
    {
        if (Online.Name.Length == 0)
        {
            openAfterName = true;
            AskName();
            return;
        }
        view.SetActive(true);
        transform.SetAsLastSibling();
        Show(board);
    }

    // The name prompt alone (also from Cài đặt).
    public void AskName()
    {
        nameInput.text = Online.Name;
        promptHint.text = $"Tên hiện trên bảng xếp hạng, {Online.NameMin}–{Online.NameMax} ký tự.";
        save.interactable = true;
        prompt.SetActive(true);
        transform.SetAsLastSibling();
        prompt.transform.SetAsLastSibling();
    }

    public void Hide() => view.SetActive(false);

    async void SaveName()
    {
        string name = CleanName(nameInput.text);
        Debug.Log($"[Leaderboard] Save pressed: \"{nameInput.text}\" -> \"{name}\"");
        if (name.Length < Online.NameMin)
        {
            promptHint.text = $"Tên cần ít nhất {Online.NameMin} ký tự.";
            return;
        }
        save.interactable = false;
        promptHint.text = "Đang lưu...";
        bool sent = await Online.SetName(name);
        if (this == null)
            return;
        save.interactable = true;
        if (!sent)
        {
            // kept on the device and sent with the next connection; say so, then carry on
            promptHint.text = "Chưa kết nối được, tên đã lưu trên máy và sẽ gửi sau.";
            await System.Threading.Tasks.Task.Delay(1500);
            if (this == null)
                return;
        }
        prompt.SetActive(false);
        if (openAfterName)
        {
            openAfterName = false;
            Open();
        }
        else if (view.activeSelf)
        {
            Show(board);
        }
    }

    // Letters, digits and single spaces only (the service refuses other characters in a name).
    static string CleanName(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text.Trim(), "[^\\p{L}\\p{N} ]", "").Replace("  ", " ");

    async void Show(string id)
    {
        board = id;
        Tab(coinsTab, id == Online.CoinsBoard);
        Tab(levelTab, id == Online.LevelBoard);
        Clear();
        meRow.SetActive(false);
        status.gameObject.SetActive(true);
        status.text = "Đang tải...";
        int ticket = ++loading;
        var result = await Online.Fetch(id);
        if (this == null || ticket != loading || !view.activeSelf)
            return;
        if (result == null)
        {
            status.text = "Không kết nối được.\nKiểm tra mạng rồi mở lại nhé.";
            return;
        }
        var (top, me) = result.Value;
        status.gameObject.SetActive(top.Count == 0);
        status.text = "Chưa có ai trên bảng.\nGiao một đơn để ghi tên đầu tiên!";
        foreach (Online.Row row in top)
        {
            GameObject go = Instantiate(rowTemplate, content);
            go.SetActive(true);
            Fill(go, row);
            rows.Add(go);
        }
        meRow.SetActive(true);
        if (me != null)
            Fill(meRow, me);
        else
            Fill(meRow, new Online.Row { rank = 0, name = Online.Name, score = -1, me = true });
    }

    void Fill(GameObject go, Online.Row row)
    {
        go.transform.Find("Rank").GetComponent<TMP_Text>().text = row.rank > 0 ? row.rank.ToString() : "–";
        go.transform.Find("Name").GetComponent<TMP_Text>().text = row.me ? $"{row.name} (bạn)" : row.name;
        go.transform.Find("Value").GetComponent<TMP_Text>().text = row.score < 0 ? "Chưa có điểm"
            : board == Online.LevelBoard ? $"Cấp {PlayerProgress.LevelFor(row.score)}"
            : row.score.ToString("N0", Vi);
        var bg = go.GetComponent<Image>();
        if (bg != null && go != meRow)
            bg.color = row.me ? new Color32(0xFF, 0xE3, 0xC7, 0xFF) : Color.white;
    }

    void Clear()
    {
        foreach (GameObject go in rows)
            Destroy(go);
        rows.Clear();
    }

    static void Tab(Button tab, bool on)
    {
        tab.targetGraphic.color = on ? TabOn : TabOff;
        tab.GetComponentInChildren<TMP_Text>().color = on ? Color.white : new Color32(0x2B, 0x2A, 0x33, 0xFF);
    }
}

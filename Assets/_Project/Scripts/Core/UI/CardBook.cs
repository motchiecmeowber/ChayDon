using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sổ Ký Ức (GDD 5.1, 6.2): the area's Memory Cards in a grid, owned ones in colour with their page count, missing
// ones greyed. Tapping an owned card opens it: the front (street and area), then one page per question; a swipe across
// the card or the arrow buttons turn the pages, tapping outside or Back closes it. The front art comes later.
public class CardBook : MonoBehaviour
{
    static readonly Color Owned = new Color32(0x19, 0xA6, 0x3E, 0xFF);
    static readonly Color Missing = new Color32(0xFF, 0xFF, 0xFF, 0xB0);  // white, half see-through
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);

    public OrderCatalog catalog;
    public TMP_Text header;
    public RectTransform grid;
    [Tooltip("Inactive tile cloned for each street: an Image with a Button and two texts (name, pages).")]
    public Button tileTemplate;
    public Button close;

    [Header("Open card")]
    public GameObject view;
    public Button backdrop;
    public TMP_Text viewTitle;
    public TMP_Text viewArea;
    public TMP_Text viewBody;
    public Image viewPicture;  // the street's scene on the front of the open card
    public TMP_Text viewCounter;
    public Button prev;
    public Button next;
    public SwipePager pager;

    StreetData shown;
    int pageIndex;

    void Awake()
    {
        close.onClick.AddListener(() => gameObject.SetActive(false));
        backdrop.onClick.AddListener(() => view.SetActive(false));
        prev.onClick.AddListener(() => Turn(-1));
        next.onClick.AddListener(() => Turn(1));
        if (pager != null)
            pager.Swiped += Turn;
    }

    public void Open()
    {
        gameObject.SetActive(true);
        view.SetActive(false);
        Fill();
    }

    void Fill()
    {
        foreach (Transform child in grid)
            if (child != tileTemplate.transform)
                Destroy(child.gameObject);
        StreetData[] streets = catalog != null && catalog.streets != null ? catalog.streets : new StreetData[0];
        string area = "";
        foreach (StreetData street in streets)
        {
            if (street == null)
                continue;
            area = street.area;
            bool has = CardCollection.Has(street);
            Button tile = Instantiate(tileTemplate, grid);
            tile.gameObject.SetActive(true);
            tile.targetGraphic.color = has ? Owned : Missing;
            TMP_Text[] texts = tile.GetComponentsInChildren<TMP_Text>();
            texts[0].text = street.streetName;
            texts[1].text = has ? $"{CardCollection.PageCount(street)}/{street.questions?.Length ?? 0} trang" : "";
            texts[0].color = has ? Color.white : Ink;
            Transform picture = tile.transform.Find("Picture");
            if (picture != null)
                Thumbnail(picture.GetComponent<RawImage>(), has ? street.picture : null);
            Transform padlock = tile.transform.Find("Lock");
            if (padlock != null)
                padlock.gameObject.SetActive(!has);
            tile.interactable = has;
            StreetData s = street;
            tile.onClick.AddListener(() => Show(s));
        }
        header.text = $"Sổ Ký Ức · {area}  {CardCollection.Count(streets)}/{streets.Length}";
    }

    // The tile's picture: a wide band from the lower middle of the card scene (street, buildings), not squashed.
    static void Thumbnail(RawImage image, Sprite scene)
    {
        if (image == null)
            return;
        image.gameObject.SetActive(scene != null);
        if (scene == null)
            return;
        Rect r = image.rectTransform.rect;
        Rect s = scene.textureRect;
        float h = Mathf.Clamp01((r.height / r.width) * (s.width / s.height));  // share of the picture's height shown
        image.texture = scene.texture;
        image.uvRect = new Rect(0f, Mathf.Clamp(0.42f - h * 0.5f, 0f, 1f - h), 1f, h);  // centred a little below mid-height
    }

    void Show(StreetData street)
    {
        shown = street;
        pageIndex = 0;
        view.SetActive(true);
        Render();
    }

    void Turn(int step)
    {
        int pages = 1 + (shown.questions?.Length ?? 0);
        pageIndex = (pageIndex + step + pages) % pages;
        Render();
    }

    void Render()
    {
        int n = shown.questions?.Length ?? 0;
        viewTitle.text = shown.streetName;
        viewArea.text = shown.area;
        bool front = pageIndex == 0 && shown.picture != null;
        if (viewPicture != null)
        {
            viewPicture.sprite = shown.picture;
            viewPicture.gameObject.SetActive(front);
        }
        if (pageIndex == 0)
        {
            viewBody.text = "";  // the front is the picture alone
            viewCounter.text = "Mặt trước";
            return;
        }
        int q = pageIndex - 1;
        viewBody.text = CardCollection.HasPage(shown, q)
            ? shown.questions[q].page
            : "Trang chưa mở. Trả lời đúng câu hỏi về đường này khi giao hàng để mở trang.";
        viewCounter.text = $"Trang {pageIndex}/{n}";
    }
}

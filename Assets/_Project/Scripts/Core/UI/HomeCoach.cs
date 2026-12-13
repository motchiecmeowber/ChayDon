using System.Collections;
using UnityEngine;

// The main screen's part of the tutorial (GDD 6.2.7, story of GDD 5.1): the opening pictures and Cô Ba welcoming Út,
// the new shipper, to the Ký Ức station, then Chạy đơn pointed out. After the first order: the area being played, the
// areas still under fog, and the Sổ Ký Ức, once each. Bỏ qua ends it all.
public class HomeCoach : MonoBehaviour
{
    const string CoBa = "Cô Ba";

    public Coach coach;
    public HomeScreen home;
    [Tooltip("Opening pictures, in order (GDD 6.2.7 step 0); empty: the welcome starts with Cô Ba's lines alone.")]
    public Sprite[] intro;

    static readonly string[] IntroLines =
    {
        "Út vào nghề giao hàng.",
        "Trạm Ký Ức của Cô Ba.",
        "Mỗi con đường, một câu chuyện.",
    };

    IEnumerator Start()
    {
        yield return null;  // after the first layout pass, so the buttons have their places
        if (!Tutorial.Seen(Tutorial.Welcome))
        {
            coach.Skippable = true;
            coach.Skipped += () => StopAllCoroutines();
            yield return Opening();
            yield break;  // stays on Chạy đơn until the button loads the run
        }
        if (!Tutorial.Seen(Tutorial.FirstOrder))
            yield break;
        if (!Tutorial.Seen(Tutorial.Areas))
            yield return Areas();
        if (!Tutorial.Seen(Tutorial.Book))
        {
            Tutorial.Mark(Tutorial.Book);
            coach.Point(CoBa, "Thẻ của con ở trong Sổ Ký Ức.", (RectTransform)home.book.transform);
            home.book.onClick.AddListener(coach.Hide);
        }
    }

    // Steps 0 and 1: the pictures, the welcome, then Chạy đơn.
    IEnumerator Opening()
    {
        if (!Tutorial.Seen(Tutorial.Intro) && intro != null)
        {
            for (int i = 0; i < intro.Length; i++)
            {
                coach.Picture(intro[i], null, i < IntroLines.Length ? IntroLines[i] : "");
                yield return coach.WaitTap();
            }
            Tutorial.Mark(Tutorial.Intro);
        }
        coach.Say(CoBa, "Chào Út! Ca đầu của con đó.");
        yield return coach.WaitTap();
        coach.Say(CoBa, "Giao khéo, trả lời đúng: nhận Thẻ Ký Ức.");
        yield return coach.WaitTap();
        Tutorial.Mark(Tutorial.Welcome);
        coach.Point(CoBa, "Bấm Chạy đơn!", (RectTransform)home.run.transform);
    }

    // Step 11: the area being played, then one still under fog (if any).
    IEnumerator Areas()
    {
        Tutorial.Mark(Tutorial.Areas);
        AreaMap map = FindFirstObjectByType<AreaMap>();
        if (map == null || map.tiles == null)
            yield break;
        AreaData current = AreaProgress.Current(map.list);
        AreaMap.Tile playing = null, fogged = null;
        foreach (AreaMap.Tile t in map.tiles)
        {
            if (t.rect == null)
                continue;
            if (t.area != null && t.area == current)
                playing = t;
            else if (fogged == null && (t.area == null || !AreaProgress.IsOpen(t.area)))
                fogged = t;
        }
        if (playing != null)
        {
            coach.Show(CoBa, "Khu con đang chạy.", playing.rect);
            yield return coach.WaitTap();
        }
        if (fogged != null)
        {
            coach.Show(CoBa, "Khu phủ sương: đủ cấp, thẻ, xu là mở.", fogged.rect);
            yield return coach.WaitTap();
        }
        coach.Hide();
    }
}

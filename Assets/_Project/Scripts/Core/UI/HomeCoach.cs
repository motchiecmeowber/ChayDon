using System.Collections;
using UnityEngine;

// First visits to the main screen (story of GDD 5.1): Cô Ba welcomes Út, the new shipper, to the Ký Ức station and
// points at Chạy đơn; after the first order she points out the Sổ Ký Ức once.
public class HomeCoach : MonoBehaviour
{
    const string CoBa = "Cô Ba", Ut = "Út";

    public Coach coach;
    public HomeScreen home;

    IEnumerator Start()
    {
        yield return null;  // after the first layout pass, so the buttons have their places
        if (!Tutorial.Seen(Tutorial.Welcome))
        {
            coach.Say(CoBa, "Út tới rồi hả? Trạm giao hàng Ký Ức nằm sau tiệm tạp hóa của cô. Hôm nay là ca " +
                            "đầu của con đó.");
            yield return coach.WaitTap();
            coach.Say(CoBa, "Cuốn Sổ Ký Ức này mỗi trang là một con đường, giờ còn trống trơn. Giao đúng giờ, giữ " +
                            "hàng cho lành, trả lời đúng chuyện con đường là cô trao thẻ cho con.");
            yield return coach.WaitTap();
            coach.Say(Ut, "Dạ! Mà sao đường nào cũng có tên người vậy cô?");
            yield return coach.WaitTap();
            coach.Say(CoBa, "Thì chạy đi rồi khách kể cho mà nghe.");
            yield return coach.WaitTap();
            Tutorial.Mark(Tutorial.Welcome);
            coach.Point(CoBa, "Bấm Chạy đơn để nhận đơn đầu tiên nghen!", (RectTransform)home.run.transform);
            yield break;  // stays until the button loads the run
        }
        if (Tutorial.Seen(Tutorial.FirstOrder) && !Tutorial.Seen(Tutorial.Book))
        {
            Tutorial.Mark(Tutorial.Book);
            coach.Point(CoBa, "Thẻ ký ức con nhận được cô cất trong Sổ Ký Ức đây. Mở ra xem thử!",
                        (RectTransform)home.book.transform);
            home.book.onClick.AddListener(coach.Hide);
        }
    }
}

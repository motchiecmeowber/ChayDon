using System;
using System.Collections;
using UnityEngine;

// Hints of the first order, each once (GDD 5.1: Chú Bảy teaches Út to drive in the first level): change lanes, take
// the alley shortcut, use the horn, the customer ahead, and Cô Ba on the question. While a hint that asks for a move
// is up the game eases into slow motion, and eases back once the move is made or a few seconds pass.
public class RunCoach : MonoBehaviour
{
    const float SlowScale = 0.35f, HintTime = 5f, InfoTime = 3.5f, AlleyLead = 45f;
    const float EaseIn = 0.25f, EaseOut = 0.9f;  // real seconds into and out of slow motion
    const string ChuBay = "Chú Bảy", CoBa = "Cô Ba";

    [SerializeField] Coach coach;
    [SerializeField] VehicleController vehicle;
    [SerializeField] RouteBuilder route;
    [SerializeField] HornEmitter horn;
    [SerializeField] Hud hud;
    [SerializeField] Popups popups;

    bool busy, slowed, laneChanged, committed, honked, approaching;

    void OnEnable()
    {
        EventBus.Subscribe<LaneChanged>(OnLane);
        EventBus.Subscribe<TurnCommitted>(OnCommit);
        EventBus.Subscribe<HornUsed>(OnHorn);
        EventBus.Subscribe<CustomerApproaching>(OnApproach);
        EventBus.Subscribe<ArrivedAtCustomer>(OnDelivered);
        EventBus.Subscribe<CargoBroken>(OnBroken);
        EventBus.Subscribe<OrderTimeUp>(OnLate);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<LaneChanged>(OnLane);
        EventBus.Unsubscribe<TurnCommitted>(OnCommit);
        EventBus.Unsubscribe<HornUsed>(OnHorn);
        EventBus.Unsubscribe<CustomerApproaching>(OnApproach);
        EventBus.Unsubscribe<ArrivedAtCustomer>(OnDelivered);
        EventBus.Unsubscribe<CargoBroken>(OnBroken);
        EventBus.Unsubscribe<OrderTimeUp>(OnLate);
        if (slowed)
            Time.timeScale = 1f;  // never carry slow motion into the next scene
    }

    void OnLane(LaneChanged e) => laneChanged = true;
    void OnCommit(TurnCommitted e) => committed = true;
    void OnHorn(HornUsed e) => honked = true;
    void OnApproach(CustomerApproaching e) => approaching = true;

    // The first order counts as done when it is delivered or cancelled, not when the player leaves it from Cài đặt
    // (Về nhà, Chơi lại): then the next order is easy again and shows the hints not seen yet.
    static void OnDelivered(ArrivedAtCustomer e) => Tutorial.Mark(Tutorial.FirstOrder);
    static void OnBroken(CargoBroken e) => Tutorial.Mark(Tutorial.FirstOrder);
    static void OnLate(OrderTimeUp e) => Tutorial.Mark(Tutorial.FirstOrder);

    void Start()
    {
        bool longTurn = !Tutorial.Seen(Tutorial.LongTurn);  // shown the first time it happens, in any order
        if (coach == null || (!Tutorial.InFirstOrder && !longTurn))
        {
            enabled = false;
            return;
        }
        if (longTurn)
            StartCoroutine(LongTurnHint());
        if (!Tutorial.InFirstOrder)
            return;
        StartCoroutine(Lanes());
        StartCoroutine(HornHint());
        StartCoroutine(Customer());
        StartCoroutine(Quiz());
    }

    // The first time the player rides level with a bus or truck on the outside of a bend it signals: its body will
    // swing out over this lane, so get ahead or drop back.
    IEnumerator LongTurnHint()
    {
        CarFollower beside = null;
        while (beside == null || busy)
        {
            beside = null;
            foreach (CarFollower car in CarFollower.All)
                if (car.IsLong && car.PlayerOnOutside())
                    beside = car;
            yield return null;
        }
        yield return Step(Tutorial.LongTurn, "Xe buýt, xe tải vô cua là thân xe lấn sang làn bên cạnh đó! Đừng chạy " +
                                             "song song, vượt lên hoặc chờ nó qua.", null, 0,
                          () => beside == null || !beside.PlayerOnOutside());
    }

    // After the countdown: swipe to change lanes; then the first alley shortcut, before its yellow line.
    IEnumerator Lanes()
    {
        while (vehicle.CurrentSpeed < 0.5f)
            yield return null;
        laneChanged = false;
        yield return Step(Tutorial.Lane, "Vuốt trái hay phải để đổi làn. Xe cũng như người, đi ẩu thì mau hỏng: " +
                                         "né ổ gà với xe phía trước nghen!", null, 2,
                          () => laneChanged);
        if (route.Shortcuts.Count == 0 || Tutorial.Seen(Tutorial.Alley))
            yield break;
        RouteBuilder.Shortcut cut = route.Shortcuts[0];
        while (vehicle.RouteDistance < cut.CommitDistance - AlleyLead || busy)
            yield return null;
        if (vehicle.RouteDistance >= cut.CommitDistance)
            yield break;
        string side = cut.Side > 0 ? "phải" : "trái";
        committed = false;
        yield return Step(Tutorial.Alley, $"Hẻm bên {side} kìa! Vô làn sát hẻm rồi vuốt sang {side} trước vạch " +
                                          "vàng là đi tắt được.", null, cut.Side,
                          () => committed || vehicle.RouteDistance >= cut.CommitDistance);
    }

    // The first time a vehicle blocks the way within horn range.
    IEnumerator HornHint()
    {
        if (horn == null || hud == null || hud.horn == null || Tutorial.Seen(Tutorial.Horn))
            yield break;
        while (busy || !horn.BlockedAhead(horn.Range))
            yield return null;
        honked = false;
        yield return Step(Tutorial.Horn, "Xe phía trước chắn đường thì bấm còi, người ta nhường cho.",
                          (RectTransform)hud.horn.transform, 0, () => honked);
    }

    IEnumerator Customer()
    {
        while (!approaching || busy)
            yield return null;
        if (Tutorial.Seen(Tutorial.Customer))
            yield break;
        Tutorial.Mark(Tutorial.Customer);
        coach.Hint(ChuBay, "Khách đang vẫy tay chờ phía trước đó, xe tự tấp vô ô đỗ.", null, 0);
        yield return new WaitForSecondsRealtime(InfoTime);
        coach.Hide();
    }

    IEnumerator Quiz()
    {
        if (popups == null || popups.quiz == null)
            yield break;
        while (!popups.quiz.gameObject.activeInHierarchy)
            yield return null;
        if (Tutorial.Seen(Tutorial.Quiz))
            yield break;
        Tutorial.Mark(Tutorial.Quiz);
        coach.Hint(CoBa, "Trả lời đúng là cô trao thẻ ký ức của con đường này. Hết giờ thì coi như bỏ qua nghen.",
                   null, 0);
        while (popups.quiz.gameObject.activeInHierarchy)
            yield return null;
        coach.Hide();
    }

    // Shows a hint in slow motion until 'done' or HintTime (real seconds).
    IEnumerator Step(string key, string text, RectTransform at, int swipe, Func<bool> done)
    {
        if (Tutorial.Seen(key))
            yield break;
        Tutorial.Mark(key);
        busy = true;
        coach.Hint(ChuBay, text, at, swipe);
        float until = Time.unscaledTime + HintTime;
        if (Time.timeScale > 0f)  // not while paused
        {
            slowed = true;
            yield return Ease(SlowScale, EaseIn, done);
        }
        while (!done() && Time.unscaledTime < until)
            yield return null;
        coach.Hide();
        if (slowed)
            yield return Ease(1f, EaseOut, null);
        slowed = false;
        busy = false;
    }

    // Moves the time scale smoothly to 'to' over 'seconds' of real time; stops early when the player pauses (the pause
    // owns the time scale then) or, easing in, once 'done'.
    IEnumerator Ease(float to, float seconds, Func<bool> done)
    {
        float from = Time.timeScale;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            if (Time.timeScale <= 0f || (done != null && done()))
                yield break;
            Time.timeScale = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        if (Time.timeScale > 0f)
            Time.timeScale = to;
    }
}

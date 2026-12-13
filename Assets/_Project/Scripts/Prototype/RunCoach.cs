using System;
using System.Collections;
using UnityEngine;

// The first order as the tutorial (GDD 6.2.7; GDD 5.1: Chú Bảy teaches Út to drive), each step once and only after the
// one before: a barrier appears ahead (swipe to dodge it), a pothole (watch Q drop), a slow scooter blocking the lane
// (the horn), then the alley shortcut; at the end the customer, an easy question, the first Memory Card and the
// summary. While a hint that asks for a move is up the game eases into slow motion and waits for the move (or for the
// moment to pass). Bỏ qua ends it all. The long-vehicle hint shows the first time it happens, in any order.
public class RunCoach : MonoBehaviour
{
    const float SlowScale = 0.25f, HintTime = 20f, InfoTime = 3.5f, AlleyLead = 45f;
    const float EaseIn = 0.25f, EaseOut = 0.9f;  // real seconds into and out of slow motion
    const float PieceAhead = 55f, SeeAhead = 28f;  // a set piece goes this far ahead; its hint shows this far before it
    const float SlowSpeed = 3f;                    // the slow scooter of the horn step, m/s
    const float AlleySlowFrom = 18f;               // the alley step slows this far before the yellow line
    const string ChuBay = "Chú Bảy", CoBa = "Cô Ba";

    [SerializeField] Coach coach;
    [SerializeField] VehicleController vehicle;
    [SerializeField] RouteBuilder route;
    [SerializeField] HornEmitter horn;
    [SerializeField] Hud hud;
    [SerializeField] Popups popups;
    [SerializeField] TrafficSpawner traffic;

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
        if (coach != null)
            coach.Skipped -= OnSkipped;
        if (slowed)
            Time.timeScale = 1f;  // never carry slow motion into the next scene
    }

    void OnLane(LaneChanged e) => laneChanged = true;
    void OnCommit(TurnCommitted e) => committed = true;
    void OnHorn(HornUsed e) => honked = true;
    void OnApproach(CustomerApproaching e) => approaching = true;

    // The first order counts as done when it is delivered or cancelled, not when the player leaves it from Cài đặt
    // (Về nhà, Chơi lại): then the next order is the tutorial again and shows the steps not seen yet.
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
        coach.Skippable = true;
        coach.Skipped += OnSkipped;
        StartCoroutine(Script());
        StartCoroutine(Customer());
        StartCoroutine(Quiz());
        StartCoroutine(Card());
        StartCoroutine(Summary());
    }

    // Bỏ qua: every hint stops, normal speed again (the order itself stays easy until it ends).
    void OnSkipped()
    {
        StopAllCoroutines();
        if (slowed && Time.timeScale > 0f)
            Time.timeScale = 1f;
        slowed = busy = false;
    }

    // The driving steps in order, each set up right in front of the scooter so it cannot be missed.
    IEnumerator Script()
    {
        while (vehicle.CurrentSpeed < 0.5f)
            yield return null;
        yield return Barrier();
        yield return Pothole();
        yield return SlowScooter();
        yield return Alley();
    }

    // Step 3: a barrier ahead in the scooter's lane; swipe to get round it.
    IEnumerator Barrier()
    {
        if (Tutorial.Seen(Tutorial.Lane))
            yield break;
        float at = PlaceAhead(ObstacleKind.HeavyBarrier);
        while (vehicle.RouteDistance < at - SeeAhead)
            yield return null;
        laneChanged = false;
        yield return Step(Tutorial.Lane, "Rào chắn! Vuốt để né.", null, 2,
                          () => laneChanged || vehicle.RouteDistance > at);
    }

    // Step 4: a pothole ahead; the Q bar shows what a jolt costs.
    IEnumerator Pothole()
    {
        if (Tutorial.Seen(Tutorial.Pothole))
            yield break;
        float at = PlaceAhead(ObstacleKind.Pothole);
        while (vehicle.RouteDistance < at - SeeAhead)
            yield return null;
        Tutorial.Mark(Tutorial.Pothole);
        RectTransform bar = hud != null && hud.qFill != null ? (RectTransform)hud.qFill.parent : null;
        coach.Hint(ChuBay, "Ổ gà làm hàng mất Q.", bar, 0);
        while (vehicle.RouteDistance < at + 6f)
            yield return null;
        yield return new WaitForSecondsRealtime(1.5f);  // time to see the bar drop if it was hit
        coach.Hide();
    }

    // Step 5: a slow scooter in the scooter's lane; the horn makes it give way.
    IEnumerator SlowScooter()
    {
        if (horn == null || hud == null || hud.horn == null || Tutorial.Seen(Tutorial.Horn))
            yield break;
        if (traffic != null)
        {
            CarFollower slow = traffic.SpawnLoose(out _, out _);
            if (slow != null)
                TrafficSpawner.Adopt(slow, vehicle.Lane, vehicle.RouteDistance + PieceAhead, SlowSpeed);
        }
        float giveUp = vehicle.RouteDistance + PieceAhead + 40f;  // nothing came in the way: carry on without it
        while (!horn.BlockedAhead(horn.Range) && vehicle.RouteDistance < giveUp)
            yield return null;
        if (vehicle.RouteDistance >= giveUp)
            yield break;
        honked = false;
        yield return Step(Tutorial.Horn, "Xe chậm chắn đường? Bấm còi!",
                          (RectTransform)hud.horn.transform, 0, () => honked || !horn.BlockedAhead(horn.Range));
    }

    // Step 6: the first alley shortcut. The hint shows early at full speed; the game slows only for the last stretch
    // before the yellow line, until the turn locks or the line is passed.
    IEnumerator Alley()
    {
        if (route.Shortcuts.Count == 0 || Tutorial.Seen(Tutorial.Alley))
            yield break;
        RouteBuilder.Shortcut cut = route.Shortcuts[0];
        while (vehicle.RouteDistance < cut.CommitDistance - AlleyLead || busy)
            yield return null;
        if (vehicle.RouteDistance >= cut.CommitDistance)
            yield break;
        Tutorial.Mark(Tutorial.Alley);
        busy = true;
        committed = false;
        coach.Hint(ChuBay, $"Hẻm bên {(cut.Side > 0 ? "phải" : "trái")}! Vào làn sát hẻm trước vạch vàng.", null, cut.Side);
        Func<bool> done = () => committed || vehicle.RouteDistance >= cut.CommitDistance;
        while (!done() && vehicle.RouteDistance < cut.CommitDistance - AlleySlowFrom)
            yield return null;
        if (!done() && Time.timeScale > 0f)
        {
            slowed = true;
            yield return Ease(SlowScale, EaseIn, done);
            float until = Time.unscaledTime + HintTime;
            while (!done() && Time.unscaledTime < until)
                yield return null;
        }
        coach.Hide();
        if (slowed)
            yield return Ease(1f, EaseOut, null);
        slowed = false;
        busy = false;
    }

    // A set piece 'PieceAhead' in front of the scooter, in its lane; returns its route distance.
    float PlaceAhead(ObstacleKind kind)
    {
        float at = vehicle.RouteDistance + PieceAhead;
        if (route.Obstacles != null)
            route.Obstacles.PlaceOnRoute(route.Path, route.transform, at, vehicle.Lane, kind);
        return at;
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
        yield return Step(Tutorial.LongTurn, "Xe buýt vào cua lấn làn. Đừng chạy song song!", null, 0,
                          () => beside == null || !beside.PlayerOnOutside());
    }

    // Step 7: the customer ahead.
    IEnumerator Customer()
    {
        while (!approaching || busy)
            yield return null;
        if (Tutorial.Seen(Tutorial.Customer))
            yield break;
        Tutorial.Mark(Tutorial.Customer);
        coach.Hint(ChuBay, "Khách đang chờ, xe tự tấp vào.", null, 0);
        yield return new WaitForSecondsRealtime(InfoTime);
        coach.Hide();
    }

    // Step 8: the question. The right answer pulses (RunSession); no bubble, it would cover the question.
    IEnumerator Quiz()
    {
        if (popups == null || popups.quiz == null)
            yield break;
        while (!popups.quiz.gameObject.activeInHierarchy)
            yield return null;
        Tutorial.Mark(Tutorial.Quiz);
    }

    // Step 9: the first Memory Card (or the page shown after a wrong answer).
    IEnumerator Card()
    {
        if (popups == null || popups.page == null)
            yield break;
        while (!popups.page.gameObject.activeInHierarchy)
            yield return null;
        if (Tutorial.Seen(Tutorial.Card))
            yield break;
        Tutorial.Mark(Tutorial.Card);
        yield return new WaitForSecondsRealtime(1.2f);  // after "Chính xác!"
        coach.Hint(CoBa, "Thẻ đầu tiên! Chạm để lật.", null, 0);
        while (popups.page.gameObject.activeInHierarchy)
            yield return null;
        coach.Hide();
    }

    // Step 10: the summary.
    IEnumerator Summary()
    {
        if (popups == null || popups.summary == null)
            yield break;
        while (!popups.summary.gameObject.activeInHierarchy)
            yield return null;
        if (Tutorial.Seen(Tutorial.Summary))
            yield break;
        Tutorial.Mark(Tutorial.Summary);
        coach.Skippable = false;  // the tutorial is all but over
        coach.Hint(CoBa, "Thêm 50 xu làm vốn. Bấm Màn kế!", null, 0);
        while (popups.summary.gameObject.activeInHierarchy)
            yield return null;
        coach.Hide();
    }

    // Shows a hint in slow motion until 'done' (HintTime real seconds at most, in case).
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

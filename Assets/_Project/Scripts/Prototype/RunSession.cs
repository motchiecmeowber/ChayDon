using UnityEngine;

// Run driver until the Delivery module grows (M3): picks the order, shows the order popup, counts 3-2-1, starts the
// clock and the scooter, feeds the HUD, pauses on the HUD button, then ends with the question, its card page and the
// summary (delivered) or the cancel popup (time out or cargo broken) and moves the game flow on. Runs before the other scripts wake up, so the
// route and the cargo are set for the order before RouteBuilder and CargoComponent use them.
[DefaultExecutionOrder(-50)]
public class RunSession : MonoBehaviour
{
    const float QuizSeconds = 15f, RevealTime = 0.8f, ResultTime = 1f;  // GDD clock; marked answers; result alone
    static readonly Color RightColor = new Color32(0x3E, 0x9B, 0x57, 0xFF);
    static readonly Color WrongColor = new Color32(0xE5, 0x39, 0x35, 0xFF);

    [SerializeField] Hud hud;
    [SerializeField] Popups popups;
    [SerializeField] OrderTimer timer;
    [SerializeField] CargoComponent cargo;
    [SerializeField] VehicleController vehicle;
    [SerializeField] HornEmitter horn;
    [SerializeField] RouteBuilder route;
    [SerializeField] OrderCatalog catalog;
    [SerializeField] TrafficSpawner traffic;

    Order order;
    bool running, ended, paused, accepted, leaving;
    int earnedCoins, earnedExp;  // of a delivered order, for the summary after the question
    int question = -1;           // index of the question asked
    string newCard;              // street of a card won by the question, or null

    void Awake()
    {
        order = catalog != null && popups != null ? Order.Random(catalog, PlayerProgress.Level) : null;
        if (order == null)
        {
            Debug.LogError("[RunSession] No popups, or the order catalog has no cargo or street; run not started.");
            enabled = false;
            return;
        }
        cargo.SetCargo(order.Cargo);
        route.SetLength(order.Cargo.routeLength);
        if (traffic != null)  // rush hour: denser and slower traffic (scooters about 80%, cars and buses as before)
            traffic.SetLevel(order.Slot == TimeSlot.RushHour ? 7.6f : 5.7f, order.Slot == TimeSlot.RushHour ? 0.75f : 1f);
        SetDriving(false);  // until the order is accepted and the countdown ends
    }

    void OnEnable()
    {
        EventBus.Subscribe<CargoBroken>(OnCargoBroken);
        EventBus.Subscribe<OrderTimeUp>(OnTimeUp);
        EventBus.Subscribe<ArrivedAtCustomer>(OnArrived);
        EventBus.Subscribe<TurnCommitted>(OnTurnCommitted);
        if (hud != null)
        {
            if (hud.horn != null)
                hud.horn.Pressed += RequestHorn;
            hud.PausePressed += TogglePause;
        }
        popups.order.Accepted += OnAccepted;
        popups.cancel.NextPressed += NextOrder;
        popups.cancel.HomePressed += GoHome;
        popups.summary.NextPressed += NextOrder;
        popups.summary.HomePressed += GoHome;
        popups.quiz.Answered += OnAnswered;
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<CargoBroken>(OnCargoBroken);
        EventBus.Unsubscribe<OrderTimeUp>(OnTimeUp);
        EventBus.Unsubscribe<ArrivedAtCustomer>(OnArrived);
        EventBus.Unsubscribe<TurnCommitted>(OnTurnCommitted);
        if (hud != null)
        {
            if (hud.horn != null)
                hud.horn.Pressed -= RequestHorn;
            hud.PausePressed -= TogglePause;
        }
        popups.order.Accepted -= OnAccepted;
        popups.cancel.NextPressed -= NextOrder;
        popups.cancel.HomePressed -= GoHome;
        popups.summary.NextPressed -= NextOrder;
        popups.summary.HomePressed -= GoHome;
        popups.quiz.Answered -= OnAnswered;
        if (paused)
            SetPaused(false);  // never leave the game frozen when the scene goes away
    }

    void Start()
    {
        CargoData c = order.Cargo;
        popups.order.Fill(c.displayName, c.damageHint, c.icon, c.shopName, order.FullAddress, c.timeLimit,
                          order.Pay(100f, 0f), order.SlotName, c.orderLine);
        popups.Show(popups.order.gameObject);
        vehicle.SnapToRoad();  // on the road behind the popup, though not driving yet
        if (hud == null)
            return;
        hud.SetAddress(order.Address);
        hud.SetCoins(PlayerProgress.Coins);
        hud.SetTimer(c.timeLimit);
        hud.SetQ(100f);
    }

    void Update()
    {
        if (!running || hud == null)
            return;
        hud.SetTimer(timer.Remaining);
        hud.SetQ(cargo.Q);
        if (horn != null && hud.horn != null)
            hud.horn.SetHint(horn.BlockedAhead(horn.Range));
    }

    void OnAccepted()
    {
        if (running || ended || accepted)
            return;
        accepted = true;
        GameFlow.Go(GameState.Run);
        StartCoroutine(popups.Countdown(() =>
        {
            SetDriving(true);
            timer.Begin(order.Cargo.timeLimit);
            running = true;
        }));
    }

    // Scooter, cargo wear and horn run only between the countdown and the end of the order.
    void SetDriving(bool on)
    {
        vehicle.enabled = on;
        cargo.Wearing = on;
        if (horn != null)
            horn.enabled = on;
    }

    static void RequestHorn() => EventBus.Publish(new HornRequested());

    // Short tick when the turn choice locks at the commit line (GDD haptics).
    static void OnTurnCommitted(TurnCommitted e) => Haptics.ConfirmTick();

    void TogglePause()
    {
        if (running && !ended)
            SetPaused(!paused);
    }

    void SetPaused(bool on)
    {
        paused = on;
        Time.timeScale = on ? 0f : 1f;
        EventBus.Publish(new PauseChanged { Paused = on });
    }

    void OnCargoBroken(CargoBroken e) => Cancel("Hàng đã hỏng. Khách đã hủy đơn.");
    void OnTimeUp(OrderTimeUp e) => Cancel("Hết thời gian giao. Khách đã hủy đơn.");

    // Delivered: pay by Q and time left, EXP by cargo and time slot (GDD formulas), then the summary.
    void OnArrived(ArrivedAtCustomer e)
    {
        if (!End())
            return;
        int coins = order.Pay(cargo.Q, timer.Remaining), exp = order.Exp;
        PlayerProgress.AddCoins(coins);
        PlayerProgress.AddExp(exp);
        earnedCoins = coins;
        earnedExp = exp;
        Haptics.ConfirmTick();
        question = CardCollection.PickQuestion(order.Street);
        if (question < 0)
        {
            ShowSummary();
            return;
        }
        QuizQuestion q = order.Street.questions[question];
        popups.Show(popups.quiz.gameObject);
        popups.quiz.Ask(order.Street.streetName, q.prompt, q.answers, QuizSeconds);
    }

    // Right: the card (or one more page of it). Wrong, skipped or out of time: the page is shown once, not kept.
    void OnAnswered(int answer)
    {
        QuizQuestion q = order.Street.questions[question];
        string street = order.Street.streetName;
        popups.quiz.Reveal(answer, q.correct);
        if (answer == q.correct)
        {
            bool hadPage = CardCollection.HasPage(order.Street, question);
            if (CardCollection.Unlock(order.Street, question))
                newCard = street;
            Haptics.ConfirmTick();
            string heading = newCard != null ? "Thẻ Ký Ức mới" : hadPage ? "Thẻ Ký Ức" : "Thêm trang mới";
            string line = newCard != null ? "Thẻ đã vào Sổ Thẻ." : hadPage ? "Trang này đã có trong thẻ." : "Một trang mới đã vào thẻ.";
            StartCoroutine(RightSteps(street, heading, line, q.page));
            return;
        }
        bool unanswered = answer == QuizPopup.Skipped || answer == QuizPopup.TimedOut;  // out of time = skipped
        if (!unanswered)
            Haptics.Fail();
        string wrong = unanswered ? "Đã bỏ qua" : "Chưa đúng";
        StartCoroutine(After(RevealTime, () =>
        {
            popups.page.ShowPage(wrong, WrongColor, $"Đáp án: {q.answers[q.correct]}", q.page,
                                 "Trang này chỉ xem được lần này.", ShowSummary);
            popups.Show(popups.page.gameObject);
        }));
    }

    // Right answer: "Chính xác!" alone, then the card, then (on a tap) the page, then (on a tap) the summary.
    System.Collections.IEnumerator RightSteps(string street, string heading, string line, string page)
    {
        yield return new WaitForSecondsRealtime(RevealTime);
        popups.Show(popups.page.gameObject);
        popups.page.ShowResult("Chính xác!", RightColor);
        yield return new WaitForSecondsRealtime(ResultTime);
        popups.page.ShowCard(heading, RightColor, street, line,
                             () => popups.page.ShowPage(street, RightColor, null, page, null, ShowSummary));
    }

    static System.Collections.IEnumerator After(float seconds, System.Action then)
    {
        yield return new WaitForSecondsRealtime(seconds);
        then();
    }

    void ShowSummary()
    {
        int lv = PlayerProgress.Level, from = PlayerProgress.ExpForLevel(lv), to = PlayerProgress.ExpForLevel(lv + 1);
        popups.summary.Fill(earnedCoins, lv, earnedExp, (PlayerProgress.Exp - from) / (float)(to - from), newCard);
        popups.Show(popups.summary.gameObject);
    }

    // Cancelled: no pay, no EXP, a coin penalty (never below 0 coins).
    void Cancel(string reason)
    {
        if (!End())
            return;
        int lost = Mathf.Min(order.Penalty, PlayerProgress.Coins);
        PlayerProgress.AddCoins(-lost);
        popups.cancel.Fill(reason, lost);
        popups.Show(popups.cancel.gameObject);
        Haptics.Fail();
    }

    // Stops everything that could still change the result; false if the order had already ended.
    bool End()
    {
        if (ended)
            return false;
        ended = true;
        running = false;
        if (paused)
            SetPaused(false);
        SetDriving(false);
        timer.Stop();
        if (hud != null)
            hud.SetCoins(PlayerProgress.Coins);
        GameFlow.Go(GameState.Summary);
        return true;
    }

    // One button press only: the next scene loads in the background while the popup is still on screen.
    void NextOrder() => Leave(GameState.PreRun);
    void GoHome() => Leave(GameState.Home);

    void Leave(GameState to)
    {
        if (leaving)
            return;
        leaving = true;
        popups.Show(null);
        GameFlow.Go(to);
    }
}

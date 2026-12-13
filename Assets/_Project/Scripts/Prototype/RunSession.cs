using UnityEngine;

// Run driver until the Delivery module grows (M3): picks the order, shows the order popup, counts 3-2-1, starts the
// clock and the scooter, feeds the HUD, pauses on the HUD button, then ends with the question, its card page and the
// summary (delivered) or the cancel popup (time out or cargo broken) and moves the game flow on. Runs before the other scripts wake up, so the
// route and the cargo are set for the order before RouteBuilder and CargoComponent use them.
[DefaultExecutionOrder(-50)]
public class RunSession : MonoBehaviour
{
    const int StarterCoins = 50, PageBonus = 20;  // GDD 3.3.1
    const string FirstOrderLine = "Cô Ba: “Đơn đầu nè! Giữ hàng nguyên vẹn, lần này không tính giờ.”";
    const string StarterKey = "starter_coins", MilestoneKey = "card_milestone_";
    const float QuizSeconds = 15f, RevealTime = 0.8f, ResultTime = 1f, PraiseTime = 2f, GreetingTime = 3f;  // GDD clock; marked answers; result alone
    static readonly Color RightColor = new Color32(0x1C, 0x9B, 0x3E, 0xFF);
    static readonly Color WrongColor = new Color32(0xE7, 0x44, 0x1B, 0xFF);

    [SerializeField] Hud hud;
    [SerializeField] Popups popups;
    [SerializeField] OrderTimer timer;
    [SerializeField] RunIntro intro;
    [SerializeField] CargoComponent cargo;
    [SerializeField] VehicleController vehicle;
    [SerializeField] HornEmitter horn;
    [SerializeField] RouteBuilder route;
    [SerializeField] OrderCatalog catalog;
    [Tooltip("Areas: orders come from the area chosen on the main screen (else from 'catalog').")]
    [SerializeField] AreaList areas;
    [Tooltip("The palette material every model shares (M_Palette_LowPoly); an area's own palette replaces it.")]
    [SerializeField] Material basePalette;
    [SerializeField] TrafficSpawner traffic;
    [SerializeField] JunctionTraffic junctions;

    static Order again;          // the order to play once more in the next run scene (Chơi lại, Thử lại)

    Order order;
    bool running, ended, paused, accepted, leaving;
    int pauseFrame = -1;         // frame of the last pause change, so one Back press does not undo itself
    int earnedCoins, earnedExp, levelBefore;  // of a delivered order, for the summary after the question
    int question = -1;           // index of the question asked
    string newCard;              // street of a card won by the question, or null
    StreetData[] areaStreets;    // streets of the area being played, for the card milestones
    string areaId = "Q1";

    void Awake()
    {
        AreaData area = AreaProgress.Current(areas);
        AreaPalette.Set(basePalette, area != null ? area.palette : null);  // before the route and traffic are built
        OrderCatalog source = area != null && area.catalog != null ? area.catalog : catalog;
        areaStreets = source != null ? source.streets : null;
        if (area != null)
            areaId = area.id;
        order = again ?? (source == null || popups == null ? null
                          : Tutorial.InFirstOrder ? Order.Tutorial(source) ?? Order.Random(source, PlayerProgress.Level)
                          : Order.Random(source, PlayerProgress.Level));
        again = null;
        if (order == null)
        {
            Debug.LogError("[RunSession] No popups, or the order catalog has no cargo or street; run not started.");
            enabled = false;
            return;
        }
        cargo.SetCargo(order.Cargo);
        if (Tutorial.InFirstOrder)  // GDD 6.2.7: the first order cannot fail, no clock and the cargo never breaks
        {
            timer.Frozen = true;
            cargo.Floor = 5f;
            route.SetTutorial();
        }
        route.SetLength(order.Cargo.routeLength);
        route.SetShop(order.Cargo.shop);
        route.SetLayout(area != null ? area.layout : null);
        if (traffic != null && Tutorial.InFirstOrder)  // the first order (with hints) has light traffic
            traffic.SetLevel(3.5f, 1f);
        else if (traffic != null)  // rush hour: denser and slower traffic (scooters about 80%, cars and buses as before)
            traffic.SetLevel(order.Slot == TimeSlot.RushHour ? 7.6f : 5.7f, order.Slot == TimeSlot.RushHour ? 0.75f : 1f);
        // Junctions by time slot: rush hour has more, mostly side streets pouring in; a quiet morning has few, mostly
        // traffic turning off; some routes have none. The first order has none.
        bool rush = order.Slot == TimeSlot.RushHour;
        int count = Tutorial.InFirstOrder ? 0 : rush ? Random.Range(1, 5) : Random.Range(0, 3);
        route.SetJunctions(count, rush ? 0.7f : 0.35f);
        if (junctions != null)
            junctions.SetVehicles(rush ? 4 : 2);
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
        if (popups.settings != null)
        {
            popups.settings.Closed += OnSettingsClosed;
            popups.settings.HomePressed += QuitOrder;
            popups.settings.ReplayPressed += Replay;
        }
        popups.order.Accepted += OnAccepted;
        popups.order.ChangePressed += ChangeOrder;
        popups.order.ClosePressed += GoHome;
        popups.cancel.NextPressed += Retry;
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
        if (popups.settings != null)
        {
            popups.settings.Closed -= OnSettingsClosed;
            popups.settings.HomePressed -= QuitOrder;
            popups.settings.ReplayPressed -= Replay;
        }
        popups.order.Accepted -= OnAccepted;
        popups.order.ChangePressed -= ChangeOrder;
        popups.order.ClosePressed -= GoHome;
        popups.cancel.NextPressed -= Retry;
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
        popups.order.Fill(c.displayName, c.damageHint, c.icon, c.shopName, order.Address, c.timeLimit,
                          order.Pay(100f, 0f), order.SlotName, Tutorial.InFirstOrder ? FirstOrderLine : c.orderLine);
        popups.Show(popups.order.gameObject);
        AudioManager.Play(Sfx.OrderNew);  // GDD SFX-15
        AudioManager.PlayMusic(order.Slot == TimeSlot.RushHour ? Music.RunRush : Music.RunQuiet);
        vehicle.SnapToRoad();  // on the road behind the popup, though not driving yet
        if (hud == null)
            return;
        hud.SetAddress(order.Address);
        hud.SetCoins(PlayerProgress.Coins);
        hud.SetTimer(c.timeLimit);
        hud.SetQ(100f);
    }

    // A phone call or the home button: pause rather than lose the order.
    void OnApplicationPause(bool away)
    {
        if (away && running && !ended && !paused)
            SetPaused(true);
    }

    void Update()
    {
        // Android Back while driving pauses and opens Cài đặt (Back again closes it and resumes)
        if (running && !paused && pauseFrame != Time.frameCount && UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            SetPaused(true);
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
        StartCoroutine(Begin());
    }

    // Đổi đơn: the run scene loads again with another order (still before the run, so nothing is lost).
    void ChangeOrder()
    {
        if (accepted || leaving)
            return;
        leaving = true;
        popups.Show(null);
        ScreenFade.Load(gameObject.scene.name);
    }

    // Route overview (if set up), then 3-2-1 and go.
    System.Collections.IEnumerator Begin()
    {
        popups.Show(null);
        if (intro != null)
            yield return intro.Play();
        yield return popups.Countdown(() =>
        {
            SetDriving(true);
            timer.Begin(order.Cargo.timeLimit);
            running = true;
        });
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
        pauseFrame = Time.frameCount;
        Time.timeScale = on ? 0f : 1f;
        if (popups.settings != null && !ended)
        {
            if (on)
            {
                popups.HideAll();
                popups.settings.Show();
            }
            else
            {
                popups.settings.Hide();
            }
        }
        EventBus.Publish(new PauseChanged { Paused = on });
    }

    // The customer turns the order down (GDD 5.x); the time-out line is a sample ("mẫu").
    void OnCargoBroken(CargoBroken e) =>
        Cancel($"Hàng đã hỏng. Khách đã hủy đơn.\n{Customer}: “Thôi để lần sau, hàng này không dùng được rồi.”");
    void OnTimeUp(OrderTimeUp e) =>
        Cancel($"Hết thời gian giao. Khách đã hủy đơn.\n{Customer}: “Trễ quá rồi, thôi để lần sau nha.”");

    // Delivered: pay by Q and time left, EXP by cargo and time slot (GDD formulas), then the summary.
    void OnArrived(ArrivedAtCustomer e)
    {
        if (!End())
            return;
        int coins = order.Pay(cargo.Q, timer.Remaining), exp = order.Exp;
        levelBefore = PlayerProgress.Level;
        PlayerProgress.AddCoins(coins);
        PlayerProgress.AddExp(exp);
        Online.Submit();  // the leaderboards, in the background
        earnedCoins = coins;
        earnedExp = exp;
        if (PlayerProgress.Exp == exp && PlayerPrefs.GetInt(StarterKey, 0) == 0)  // the first order ever delivered
        {
            PlayerPrefs.SetInt(StarterKey, 1);
            PlayerProgress.AddCoins(StarterCoins);  // starting coins, counted in this order's summary
            earnedCoins += StarterCoins;
        }
        if (hud != null && hud.coinFly != null)  // coins fly from the scooter at the door up to the coin pill
            hud.coinFly.Fly(vehicle.transform.position + Vector3.up * 1.2f, Camera.main, PlayerProgress.Coins - earnedCoins,
                            PlayerProgress.Coins);
        Haptics.ConfirmTick();
        StartCoroutine(Arrival());
    }

    // The customer's greeting (GDD 5.x: one line by Q, one by time), then the question.
    System.Collections.IEnumerator Arrival()
    {
        string q = cargo.Q >= 80f ? "Hàng còn nguyên, cảm ơn Út nhiều!"
                 : cargo.Q >= 40f ? "Hơi móp một chút, nhưng không sao."
                 : "Trời, sao hàng ra nông nỗi này?";
        string time = timer.Remaining >= 0.25f * order.Cargo.timeLimit
            ? "Ôi, Út giao sớm quá, đúng lúc tôi đang cần!" : "Vừa kịp giờ, cảm ơn Út nhé.";
        popups.Speak(Customer, $"{q} {time}");
        yield return RunIntro.Hold(GreetingTime);
        question = CardCollection.PickQuestion(order.Street);
        if (question < 0)
        {
            ShowSummary();
            yield break;
        }
        QuizQuestion item = order.Street.questions[question];
        popups.Show(popups.quiz.gameObject);
        AudioManager.Duck(true);  // the music steps back while the question is read
        popups.quiz.Ask(order.Street.streetName, item.prompt, item.answers, QuizSeconds);  // the question alone, short
        if (Tutorial.InFirstOrder)
            popups.quiz.Highlight(item.correct);  // GDD 6.2.7 step 8: an easy first question
    }

    string Customer => string.IsNullOrEmpty(order.Street.customer) ? "Khách" : order.Street.customer;

    // Right: the card (or one more page of it). Wrong, skipped or out of time: the page is shown once, not kept.
    void OnAnswered(int answer)
    {
        QuizQuestion q = order.Street.questions[question];
        string street = order.Street.streetName;
        popups.quiz.Reveal(answer, q.correct);
        if (answer == q.correct)
        {
            AudioManager.Play(Sfx.Correct);
            bool hadPage = CardCollection.HasPage(order.Street, question);
            if (CardCollection.Unlock(order.Street, question))
                newCard = street;
            Haptics.ConfirmTick();
            string heading = newCard != null ? "Thẻ Ký Ức mới" : hadPage ? "Thẻ Ký Ức" : "Thêm trang mới";
            string line = newCard != null ? "Thẻ đã vào Sổ Ký Ức." : hadPage ? "Trang này đã có trong thẻ." : $"Một trang mới đã vào thẻ. +{PageBonus} xu";
            int bonus = newCard == null && !hadPage ? PageBonus : 0;  // one more page of a card already owned
            if (newCard != null)
            {
                bonus = Milestones(out int reached);
                if (bonus > 0)
                    line += $" Đủ {reached} thẻ: +{bonus} xu!";
            }
            if (bonus > 0)
            {
                PlayerProgress.AddCoins(bonus);
                earnedCoins += bonus;  // shown in the summary
            }
            StartCoroutine(RightSteps(street, heading, line, q.page,
                                      string.IsNullOrEmpty(q.praise) ? null : $"{Customer}: “{q.praise}”"));
            return;
        }
        bool unanswered = answer == QuizPopup.Skipped || answer == QuizPopup.TimedOut;  // out of time = skipped
        if (!unanswered)
        {
            Haptics.Fail();
            AudioManager.Play(Sfx.Wrong);
        }
        string wrong = unanswered ? "Đã bỏ qua" : "Chưa đúng";
        StartCoroutine(After(RevealTime, () =>
        {
            string said = unanswered ? "" : $"{Customer}: “Chưa đúng đâu, nghe tôi kể nhé.”\n";
            popups.page.ShowPage(wrong, WrongColor, $"{said}Đáp án: {q.answers[q.correct]}", q.page,
                                 "Trang này chỉ xem được lần này.", ShowSummary);
            popups.Show(popups.page.gameObject);
        }));
    }

    // GDD formula card milestone: when this area's card count reaches 10j + 5 (15, 25, 35...), 50 (j + 1) coins,
    // once each; 'reached' is the last mark passed.
    int Milestones(out int reached)
    {
        reached = 0;
        if (areaStreets == null)
            return 0;
        int cards = CardCollection.Count(areaStreets), claimed = PlayerPrefs.GetInt(MilestoneKey + areaId, 0), coins = 0;
        for (int j = claimed + 1; 10 * j + 5 <= cards; j++)
        {
            coins += 50 * (j + 1);
            claimed = j;
            reached = 10 * j + 5;
        }
        PlayerPrefs.SetInt(MilestoneKey + areaId, claimed);
        return coins;
    }

    // Right answer: "Chính xác!" alone, then the card, then (on a tap) the page, then (on a tap) the summary.
    System.Collections.IEnumerator RightSteps(string street, string heading, string line, string page, string praise)
    {
        yield return new WaitForSecondsRealtime(RevealTime);
        popups.Show(popups.page.gameObject);
        popups.page.ShowResult("Chính xác!", RightColor, praise);
        yield return new WaitForSecondsRealtime(praise != null ? PraiseTime : ResultTime);
        AudioManager.Play(Sfx.CardNew);
        popups.page.ShowCard(heading, RightColor, street, line,
                             () => popups.page.ShowPage(street, RightColor, null, page, null, ShowSummary),
                             order.Street.picture);
    }

    static System.Collections.IEnumerator After(float seconds, System.Action then)
    {
        yield return new WaitForSecondsRealtime(seconds);
        then();
    }

    void ShowSummary()
    {
        int lv = PlayerProgress.Level, from = PlayerProgress.ExpForLevel(lv), to = PlayerProgress.ExpForLevel(lv + 1);
        popups.summary.Fill(earnedCoins, lv, earnedExp, (PlayerProgress.Exp - from) / (float)(to - from), newCard,
                            lv > levelBefore, newCard != null ? order.Street.picture : null);
        popups.Show(popups.summary.gameObject);
        AudioManager.Duck(false);
        AudioManager.PlayMusic(Music.Win);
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

    // Thử lại after a cancelled order: the same cargo, street, house and time slot again.
    void Retry()
    {
        again = order;
        Leave(GameState.PreRun);
    }

    void GoHome() => Leave(GameState.Home);

    // Closing Cài đặt (close button, tap outside, Back) resumes the order.
    void OnSettingsClosed()
    {
        if (paused)
            SetPaused(false);
    }

    // Leaves the order from Cài đặt: no pay, no penalty.
    void QuitOrder()
    {
        if (End())
            Leave(GameState.Home);
    }

    // Chơi lại from Cài đặt: the same order from the start, in a fresh run scene, no penalty.
    void Replay()
    {
        if (!End())
            return;
        again = order;
        Leave(GameState.PreRun);
    }

    void Leave(GameState to)
    {
        if (leaving)
            return;
        leaving = true;
        popups.Show(null);
        GameFlow.Go(to);
    }
}

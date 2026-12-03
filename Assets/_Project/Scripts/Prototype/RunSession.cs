using UnityEngine;

// Run driver until the Delivery module grows (M3): picks the order, shows the order popup, counts 3-2-1, starts the
// clock and the scooter, feeds the HUD, pauses on the HUD button, then ends with the summary (delivered) or the
// cancel popup (time out or cargo broken) and moves the game flow on. Runs before the other scripts wake up, so the
// route and the cargo are set for the order before RouteBuilder and CargoComponent use them.
[DefaultExecutionOrder(-50)]
public class RunSession : MonoBehaviour
{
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
        if (traffic != null)  // rush hour: denser and slower traffic
            traffic.SetLevel(order.Slot == TimeSlot.RushHour ? 6f : 4.5f, order.Slot == TimeSlot.RushHour ? 0.75f : 1f);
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
        int lv = PlayerProgress.Level, from = PlayerProgress.ExpForLevel(lv), to = PlayerProgress.ExpForLevel(lv + 1);
        popups.summary.Fill(coins, lv, exp, (PlayerProgress.Exp - from) / (float)(to - from), null);
        popups.Show(popups.summary.gameObject);
        Haptics.ConfirmTick();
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

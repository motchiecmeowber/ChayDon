using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

// Online features (GDD 2.4, 7.2): anonymous sign-in and two leaderboards on Unity Gaming Services, over HTTPS: total
// coins earned (spending does not lower it) and total EXP (shown as the level). Nothing here blocks the game: every
// call runs in the background, and without a network the game plays on and only the leaderboard cannot open. Scores
// wait on the device, only the latest value of each, and go up at the next launch or order.
public static class Online
{
    public const string CoinsBoard = "tong_xu", LevelBoard = "cap";
    public const int NameMin = 3, NameMax = 16, Top = 50;
    const int Patience = 10000;  // ms to wait for an answer before treating it as offline

    const string PendingCoins = "lb_pending_coins", PendingExp = "lb_pending_exp", NameKey = "lb_name";

    static Task<bool> ready;

    public class Row
    {
        public int rank;    // from 1
        public string name;
        public int score;
        public bool me;
    }

    // Display name chosen by the player (empty until asked the first time the leaderboard opens).
    public static string Name => PlayerPrefs.GetString(NameKey, "");

    // Signs in at launch and sends any score still waiting.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch() => _ = SendPending();

    // After an order: the totals to send, then try to send them.
    public static void Submit()
    {
        PlayerPrefs.SetInt(PendingCoins, PlayerProgress.CoinsEarned);
        PlayerPrefs.SetInt(PendingExp, PlayerProgress.Exp);
        PlayerPrefs.Save();
        _ = SendPending();
    }

    // Keeps the name on the device and sets it as the player name online (spaces become _, put back for display).
    // False if offline or the name was refused; it is still kept and tried again next time.
    public static async Task<bool> SetName(string name)
    {
        PlayerPrefs.SetString(NameKey, name);
        PlayerPrefs.Save();
        return await PushName();
    }

    // Top 50 of a board and the player's own row (null if no score yet); null when offline.
    public static async Task<(List<Row> top, Row me)?> Fetch(string board)
    {
        if (!await Ready())
            return null;
        try
        {
            await SendPending();
            var page = await Within(LeaderboardsService.Instance.GetScoresAsync(board, new GetScoresOptions { Limit = Top }), $"load {board}");
            var top = new List<Row>();
            foreach (LeaderboardEntry e in page.Results)
                top.Add(ToRow(e));
            Row me = null;
            try
            {
                me = ToRow(await Within(LeaderboardsService.Instance.GetPlayerScoreAsync(board), $"load own {board}"));
            }
            catch (Exception)
            {
                // no score on this board yet
            }
            return (top, me);
        }
        catch (Exception e)
        {
            Debug.Log($"[Online] {board} not loaded: {e.Message}");
            return null;
        }
    }

    // Signs in once; a failed attempt is tried again on the next call.
    static Task<bool> Ready()
    {
        if (ready == null || (ready.IsCompleted && !ready.Result))
            ready = SignIn();
        return ready;
    }

    static async Task<bool> SignIn()
    {
        try
        {
            Debug.Log($"[Online] Signing in (services {UnityServices.State})");
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await Within(UnityServices.InitializeAsync(), "initialize");
            if (!AuthenticationService.Instance.IsSignedIn)
                await Within(AuthenticationService.Instance.SignInAnonymouslyAsync(), "sign in");
            Debug.Log($"[Online] Signed in, player {AuthenticationService.Instance.PlayerId}");
            if (Name.Length > 0 && Display(AuthenticationService.Instance.PlayerName) != Name)
                await UpdateName();  // not PushName: it would wait for this very sign-in
            return true;
        }
        catch (Exception e)
        {
            Debug.Log($"[Online] Offline: {e.Message}");
            return false;
        }
    }

    static async Task<bool> PushName() => await Ready() && await UpdateName();

    // Sets the player name online; call only once signed in.
    static async Task<bool> UpdateName()
    {
        try
        {
            string sent = await Within(AuthenticationService.Instance.UpdatePlayerNameAsync(Name.Trim().Replace(' ', '_')), "set name");
            Debug.Log($"[Online] Name set: {sent}");
            return true;
        }
        catch (Exception e)
        {
            Debug.Log($"[Online] Name not set: {e.Message}");
            return false;
        }
    }

    static async Task SendPending()
    {
        if (!PlayerPrefs.HasKey(PendingCoins) && !PlayerPrefs.HasKey(PendingExp))
            return;
        if (!await Ready())
            return;
        await Send(CoinsBoard, PendingCoins);
        await Send(LevelBoard, PendingExp);
    }

    // Sends the waiting value of 'key'; it is cleared only if no newer value came in meanwhile.
    static async Task Send(string board, string key)
    {
        if (!PlayerPrefs.HasKey(key))
            return;
        int value = PlayerPrefs.GetInt(key);
        try
        {
            await Within(LeaderboardsService.Instance.AddPlayerScoreAsync(board, value), $"send {board}");
            Debug.Log($"[Online] {board}: {value} sent");
            if (PlayerPrefs.GetInt(key, -1) == value)
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
        catch (Exception e)
        {
            Debug.Log($"[Online] {board} not sent: {e.Message}");
        }
    }

    // Waits for 'task' at most Patience ms; a call that never answers counts as a failure (offline).
    static async Task Within(Task task, string what)
    {
        if (await Task.WhenAny(task, Task.Delay(Patience)) != task)
            throw new TimeoutException($"no answer to {what}");
        await task;
    }

    static async Task<T> Within<T>(Task<T> task, string what)
    {
        await Within((Task)task, what);
        return task.Result;
    }

    static Row ToRow(LeaderboardEntry e) => new Row
    {
        rank = e.Rank + 1,
        name = Display(e.PlayerName),
        score = (int)Math.Round(e.Score),
        me = e.PlayerId == AuthenticationService.Instance.PlayerId,
    };

    // "Út_Nhanh#1234" -> "Út Nhanh" (the service adds a # tag to every player name).
    static string Display(string playerName) =>
        string.IsNullOrEmpty(playerName) ? "Shipper" : Regex.Replace(playerName, "#\\d+$", "").Replace('_', ' ');
}

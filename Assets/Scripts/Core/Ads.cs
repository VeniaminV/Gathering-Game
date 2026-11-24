using System;
using UnityEngine;

// placeholder ads. swap Show() for a real SDK (Unity LevelPlay / Unity Ads) later.
// rules: mobile only, forced ads on zone change (with cooldown) + after main events, rewarded ads for bonuses,
// ad-free pass turns off the forced ones.
public class Ads : MonoBehaviour
{
    public const float InterstitialCooldown = 180f;
    public const float AdLength = 3f;

    public bool Showing { get; private set; }
    public bool ShowingRewarded { get; private set; }
    public float TimeLeft => Mathf.Max(0, showUntil - Time.realtimeSinceStartup);

    float lastInterstitial = -9999f, showUntil;
    Action reward;

    public static bool Platform => Application.isMobilePlatform || GameInput.simulateTouch;

    public void Interstitial()
    {
        var g = GameManager.I;
        if (!Platform || g.S.adFree || Showing) return;
        if (Time.realtimeSinceStartup - lastInterstitial < InterstitialCooldown) return;
        lastInterstitial = Time.realtimeSinceStartup;
        Show(null, false);
    }

    public void Rewarded(Action onReward)
    {
        if (Showing) return;
        Show(onReward, true);
    }

    void Show(Action r, bool rewarded)
    {
        Showing = true;
        ShowingRewarded = rewarded;
        reward = r;
        showUntil = Time.realtimeSinceStartup + AdLength;
    }

    void Update()
    {
        if (!Showing || Time.realtimeSinceStartup < showUntil) return;
        Showing = false;
        var r = reward;
        reward = null;
        r?.Invoke();
    }
}

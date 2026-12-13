# Release checklist

What's left between this prototype and a store page. The code side (ads, IAP, Steam, cloud save) is listed in the README; this file covers everything else. Store requirements change, so check each store's current rules before you submit. The sizes below were right as of 2025.

## Before any store

- [ ] **Playtest with real people** (3-5 who haven't seen it). Watch the first 15 minutes without helping. Write down where they get stuck, what they ignore and when they put it down. The automated tests only show the game doesn't crash, not whether it's fun or the difficulty feels right.
- [ ] **Test on a mid-range Android phone** (2-3 years old). Settings: Graphics Medium, Merge scenery On. Check camp at night with lamps, a raid, the Crystal Storm at wave 15+, and the Coast. Aim for a steady 30+ fps. If it's slow, try Graphics Low and look at the Profiler (draw calls, GC).
- [ ] **A real game name.** "Survival Craft" is a working title, and lots of games use something close to it. Check the stores and trademarks first.
- [ ] **Privacy policy** (a simple web page). It's needed as soon as there are ads or purchases. Say what the ad network collects.
- [ ] **Age ratings**: the IARC questionnaire (Google Play, plus many other stores) and Apple's own questionnaire. Cartoon violence, in-app purchases, ads.
- [ ] Replace the placeholder sounds/music with real ones if you want (the code takes any AudioClip: see `Core/Sfx.cs`, `Core/Music.cs`).
- [ ] Remove or change the developer menu password (`Gameplay/DevTools.cs`).
- [ ] **Make one test build on a real device early.** The game makes every material in code, and a build only keeps the shaders something uses. `Assets/Editor/BuildShaderKeep.cs` (v0.42) handles it: it makes small reference materials in `Assets/Resources/ShaderKeep` and sets Project Settings → Graphics → Fog Modes to keep Linear. Check that folder exists (open the project once) and that the build shows coloured blocks, glowing crystals, see-through walls near the player and night fog. If you switch to URP, add its Lit shader the same way.

## Google Play (Android)

- [ ] Player Settings: company and product name, package name (`com.yourname.survivalcraft`), version + bundle version code (raise it for every upload).
- [ ] Target API level: whatever Google currently requires (it goes up every year). IL2CPP + ARM64.
- [ ] A **keystore** for signing. Back it up: losing it means you can't update the app.
- [ ] Build an **.aab** (Build Settings → Build App Bundle).
- [ ] Store listing: app icon 512x512, feature graphic 1024x500, 2-8 phone screenshots (16:9 or 9:16), short + full description.
- [ ] Data safety form (matches the privacy policy).
- [ ] Internal testing track first, then closed testing. New personal developer accounts must run a closed test with testers for a while before going to production. Check the current rule.

## App Store (iOS)

- [ ] An Apple Developer account, bundle id, signing in Xcode.
- [ ] **App Tracking Transparency** prompt if the ad network uses the advertising ID (the LevelPlay setup covers it).
- [ ] Screenshots for the required iPhone (and iPad, if you support it) sizes, an app icon 1024x1024 (no transparency).
- [ ] Privacy "nutrition label" in App Store Connect.
- [ ] TestFlight build for testers first.

## Steam

- [ ] Steamworks partner account + app fee, App ID.
- [ ] Achievements and Steamworks.NET: see `docs/STEAM.md`.
- [ ] Builds: Windows (and Mac/Linux if you want). Upload with SteamPipe (the ContentBuilder in the Steamworks SDK).
- [ ] Store page art: header capsule 920x430, small capsule 462x174, main capsule 1232x706, vertical capsule 748x896, library capsule 600x900, library hero 3840x1240, library logo 1280x720 (transparent).
- [ ] At least 5 screenshots (1920x1080), a short description, tags, system requirements.
- [ ] A trailer (30-60 s): the first minute of play, the camp growing, a raid, a boss, the Coast.
- [ ] Controller support: in Steamworks set it once you've checked every menu with a pad.
- [ ] The store page has to be up for a while ("Coming Soon") before release. Collect wishlists then.
- [ ] Price: mobile is free with ads + IAP. On Steam, a one-off price with no ads is normal. The code already only shows ads on mobile, but think about whether the gold shop makes sense there.

## Nice to have

- [ ] A tiny website or itch.io page with the trailer.
- [ ] A Discord for testers.
- [ ] More languages (all text is in code right now; a translation table would be the first step).

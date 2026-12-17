# Google Play Release Checklist — MUD RIDER: OFFROAD TRIALS

Owner: MN7 Studios. Items marked **[manual]** need the developer's accounts or credentials and cannot be automated.

## A. Before the first upload

- [ ] **[manual]** Google Play Console developer account verified; app created as *Game ▸ Racing*.
- [ ] Package name `com.mn7studios.mudrider` (cannot change after the first upload).
- [ ] Version name `1.0.0`, version code `1` (increase the code on every upload).
- [ ] **[manual]** Upload key / Play App Signing configured; keystore backed up outside the repo.
- [ ] Release build uses **production** AdMob app id and ad unit ids (`AdConfig.useTestAds = false`), and the
      AdMob app is linked to the Play listing. **[manual]**
- [ ] `MUDRIDER_ADMOB` define enabled and the Google Mobile Ads plugin imported (see Build Instructions §4).
- [ ] Development Build **off**; IL2CPP; ARM64 + ARMv7; AAB; target API = latest required by Play.
- [ ] Tested on at least one low-end (2 GB RAM) and one high-end device; no console errors in a release build.

## B. Store listing

- [ ] App name: *MUD RIDER: OFFROAD TRIALS*; short description (≤ 80 chars); full description (≤ 4000 chars).
- [ ] Icon 512×512 PNG (use `Assets/Art/UI/Logo_Emblem.png` as the base), feature graphic 1024×500.
- [ ] At least 4 landscape phone screenshots (16:9) — the `Screenshots/` folder has reference captures.
- [ ] Category *Racing*, tags, contact e-mail and website. **[manual]**
- [ ] Privacy policy URL (required because the app shows ads). The Settings screen's *Privacy Policy* button
      opens `GameConfig.privacyPolicyUrl` — set the real URL before release. **[manual]**

## C. Policy forms (Play Console ▸ App content)

- [ ] **Data safety**: declares that the AdMob SDK collects *Device or other IDs* and *App activity / interactions*
      for advertising; data encrypted in transit; users cannot request deletion inside the game (no account).
- [ ] **Ads**: *Yes, my app contains ads* (interstitial + rewarded).
- [ ] **Content rating** questionnaire (IARC): cartoon vehicle crashes, no blood → expected *Everyone / PEGI 3*.
- [ ] **Target audience**: 13+ unless you opt into Families policy (then AdMob must be set to child-directed and
      `MobileAds` configuration must set `TagForChildDirectedTreatment`).
- [ ] **News / COVID / Government apps**: No. **Financial features**: No.
- [ ] **Advertising ID** declaration: Yes (AdMob). The plugin already adds the `AD_ID` permission on Android 13+.
- [ ] EU **UMP consent** (GDPR): enable the User Messaging Platform in AdMob and create the consent form.
      The game calls the SDK initialisation only after the Boot scene; add the UMP flow if you target the EEA. **[manual]**

## D. Technical quality

- [ ] 64-bit compliance (ARM64 included) — done by project settings.
- [ ] Landscape only; safe area respected on notched devices (`SafeAreaFitter` on every screen).
- [ ] Offline play verified (airplane mode): all 20 levels, garage, daily reward; ads fall back silently.
- [ ] Save data survives update (versioned `SaveData` + `SaveMigration`).
- [ ] Back button: pauses gameplay / closes panels (Android back = `Escape` in the Input System).
- [ ] App size < 150 MB (expected ≈ 40–60 MB AAB); startup < 5 s on a mid-range device.
- [ ] Crash-free session verified with Logcat for at least 15 minutes of play.

## E. Rollout

- [ ] Internal testing track → closed testing (≥ 12 testers for 14 days is required for new personal accounts) → production.
- [ ] Release notes written (`What's new`).
- [ ] Staged rollout 20 % → 50 % → 100 % while watching Android vitals (ANR < 0.47 %, crash < 1.09 %).
- [ ] Tag the git commit `v1.0.0` and archive the exact AAB + mapping file (`Builds/`).

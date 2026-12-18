using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Play Mode QA helpers driven through `unity command script run`.</summary>
public static class QaHelpers
{
    static PointerEventData Pointer(GameObject go)
    {
        var es = EventSystem.current;
        var data = new PointerEventData(es) { button = PointerEventData.InputButton.Left, pointerId = 0 };
        var rt = go.GetComponent<RectTransform>();
        if (rt != null) data.position = RectTransformUtility.WorldToScreenPoint(null, rt.position);
        data.pointerPress = go; data.pointerEnter = go; data.pointerPressRaycast = new RaycastResult { gameObject = go };
        return data;
    }

    static GameObject FindActive(string name)
    {
        return Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Select(r => r.gameObject).FirstOrDefault(g => g.name == name && g.activeInHierarchy);
    }

    public static string Click(string name)
    {
        var go = FindActive(name);
        if (go == null) return "NOTFOUND " + name;
        var btn = go.GetComponent<Button>();
        if (btn != null && !btn.interactable) return "DISABLED " + name;
        var data = Pointer(go);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
        return "CLICKED " + name + " at " + data.position;
    }

    /// <summary>Click the n-th (0-based) active object with this name, ordered left-to-right then top-to-bottom.</summary>
    public static string ClickNth(string name, int index)
    {
        var list = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(r => r.name == name && r.gameObject.activeInHierarchy)
            .Select(r => new { go = r.gameObject, p = RectTransformUtility.WorldToScreenPoint(null, r.position) })
            .OrderByDescending(x => Mathf.Round(x.p.y / 50f)).ThenBy(x => x.p.x).ToList();
        if (index >= list.Count) return "NOTFOUND " + name + " #" + index + " of " + list.Count;
        var go = list[index].go;
        var btn = go.GetComponent<Button>();
        if (btn != null && !btn.interactable) return "DISABLED " + name;
        var data = Pointer(go);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
        return "CLICKED " + name + " #" + index + " at " + data.position;
    }

    public static string Hold(string name, bool down)
    {
        var go = FindActive(name);
        if (go == null) return "NOTFOUND " + name;
        var data = Pointer(go);
        if (down) ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler); else ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        return (down ? "DOWN " : "UP ") + name;
    }

    public static string Buttons()
    {
        var sb = new StringBuilder();
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (b.gameObject.activeInHierarchy) sb.Append(b.name).Append(b.interactable ? "" : "(off)").Append(", ");
        return sb.ToString();
    }

    /// <summary>Forces the (batch-mode) Game view to the 1920x1080 preset so screenshots and Screen.width match a landscape phone.</summary>
    public static string GameView1080()
    {
        var t = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
        var gv = UnityEditor.EditorWindow.GetWindow(t);
        var m = t.GetMethod("SizeSelectionCallback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var sizesType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        var inst = sizesType.BaseType.GetProperty("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public).GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(inst, new object[] { sizesType.GetProperty("currentGroupType").GetValue(inst) });
        int total = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        int target = -1;
        for (int i = 0; i < total; i++)
        {
            var size = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            int w = (int)size.GetType().GetProperty("width").GetValue(size), h = (int)size.GetType().GetProperty("height").GetValue(size);
            if (w == 1920 && h == 1080) { target = i; break; }
        }
        if (target < 0)
        {
            var sizeType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSize");
            var gvsType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
            var newSize = System.Activator.CreateInstance(sizeType, new object[] { System.Enum.Parse(gvsType, "FixedResolution"), 1920, 1080, "TS 1920x1080" });
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new object[] { newSize });
            target = total;
        }
        m.Invoke(gv, new object[] { target, null });
        gv.Repaint();
        return "GAMEVIEW index=" + target + " screen=" + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height;
    }

    public static string GiveCoins(int amount)
    {
        var wallet = MudRider.Core.GameServices.Get<MudRider.Economy.CurrencyManager>();
        if (wallet == null) return "NO WALLET";
        wallet.Add(amount);
        return "COINS " + wallet.Balance;
    }

    public static string Status()
    {
        var sb = new StringBuilder();
        sb.Append("scene=").Append(SceneManager.GetActiveScene().name);
        sb.Append(" screen=").Append(Screen.width).Append('x').Append(Screen.height);
        sb.Append(" timeScale=").Append(Time.timeScale);
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm != null)
        {
            sb.Append(" level=").Append(lm.Level != null ? lm.Level.id : "null");
            sb.Append(" finished=").Append(lm.IsFinished);
            if (lm.Bike != null)
            {
                sb.Append(" bike=").Append(lm.Bike.transform.position.ToString("F2"));
                sb.Append(" rot=").Append(lm.Bike.Chassis.rotation.ToString("F1"));
                sb.Append(" v=").Append(lm.Bike.ForwardSpeed.ToString("F2"));
                sb.Append(" grounded=").Append(lm.Bike.IsGrounded);
                sb.Append(" active=").Append(lm.Bike.IsActive);
            }
            if (lm.Timer != null) sb.Append(" t=").Append(lm.Timer.Elapsed.ToString("F2"));
        }
        foreach (var s in Object.FindObjectsByType<MudRider.UI.UIScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s.IsVisible) sb.Append(" visible:").Append(s.name);
        return sb.ToString();
    }
}

/// <summary>Level validation helpers: load any level by id, attach the autopilot, respawn.</summary>
public static class QaLevels
{
    public static string Load(string levelId)
    {
        var catalog = MudRider.Core.GameServices.Get<MudRider.World.GameCatalog>();
        foreach (var world in catalog.worlds)
        {
            if (world == null) continue;
            foreach (var level in world.levels)
            {
                if (level != null && level.id == levelId)
                {
                    MudRider.Core.GameSession.SelectedWorld = world;
                    MudRider.Core.GameSession.SelectedLevel = level;
                    MudRider.Core.GameServices.Get<MudRider.Core.SceneLoader>().Load(MudRider.Core.SceneId.Gameplay);
                    return "LOADING " + levelId;
                }
            }
        }
        return "NOTFOUND " + levelId;
    }

    public static string Autopilot(bool enabled)
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null || lm.Bike == null) return "NO BIKE";
        var ap = lm.GetComponent<MudRider.Utilities.AutoPilotInput>();
        if (ap == null) ap = lm.gameObject.AddComponent<MudRider.Utilities.AutoPilotInput>();
        ap.Attach(lm.Bike);
        ap.Enabled = enabled;
        if (enabled) lm.Bike.SetInput(ap);
        else lm.Bike.SetInput(lm.GetComponent<MudRider.Input.BikeInputHandler>());
        return "AUTOPILOT " + enabled;
    }

    /// <summary>Sets a private float field on both WheelControllers of the live bike (e.g. _maxMotorTorque), for tuning trials.</summary>
    public static string Tweak(string field, float value)
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null || lm.Bike == null) return "NO BIKE";
        int n = 0;
        foreach (var w in lm.Bike.GetComponentsInChildren<MudRider.Bike.WheelController>())
        {
            var f = typeof(MudRider.Bike.WheelController).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f == null) return "NOFIELD " + field;
            f.SetValue(w, value); n++;
        }
        return $"TWEAK {field}={value} on {n}";
    }

    /// <summary>Sets a float field on the live bike's shared BikeRuntimeStats (e.g. groundLeanTorque).</summary>
    /// <summary>Unlocks and selects the most powerful bike and maxes every upgrade, to test if a level is beatable
    /// by a fully-progressed player. Call before QaLevels.Load. Returns the chosen bike and its motor torque.</summary>
    public static string MaxLoadout()
    {
        var catalog = MudRider.Core.GameServices.Get<MudRider.World.GameCatalog>();
        var sel = MudRider.Core.GameServices.Get<MudRider.Garage.BikeSelectionManager>();
        var up = MudRider.Core.GameServices.Get<MudRider.Garage.BikeUpgradeManager>();
        var cur = MudRider.Core.GameServices.Get<MudRider.Economy.CurrencyManager>();
        if (catalog == null || sel == null || up == null) return "NO SERVICES";
        MudRider.Bike.BikeSpecification best = null;
        foreach (var b in catalog.bikes) if (b != null && (best == null || b.motorTorque > best.motorTorque)) best = b;
        if (best == null) return "NO BIKES";
        if (cur != null) cur.Add(999999);
        sel.Unlock(best); sel.Select(best);
        foreach (MudRider.Save.UpgradeCategory cat in System.Enum.GetValues(typeof(MudRider.Save.UpgradeCategory)))
            for (int i = 0; i < 20 && !up.IsMaxed(best, cat); i++) up.TryPurchase(best, cat);
        var stats = up.BuildStats(best);
        return $"LOADOUT {best.displayName} torque={stats.motorTorque:F0} grip={stats.grip:F2}";
    }

    public static string TweakStat(string field, float value)
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null || lm.Bike == null) return "NO BIKE";
        var f = typeof(MudRider.Bike.BikeRuntimeStats).GetField(field);
        if (f == null) return "NOFIELD " + field;
        f.SetValue(lm.Bike.Stats, value);
        return $"STAT {field}={value}";
    }

    public static string Suspension(float frequency, float damping)
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null || lm.Bike == null) return "NO BIKE";
        foreach (var w in lm.Bike.GetComponentsInChildren<MudRider.Bike.WheelController>())
        {
            var s = w.Joint.suspension; s.frequency = frequency; s.dampingRatio = damping; w.Joint.suspension = s;
        }
        return $"SUSP {frequency}/{damping}";
    }

    public static string Respawn()
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null) return "NO LM";
        lm.RespawnAtCheckpoint();
        return "RESPAWN";
    }

    public static string Restart()
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null) return "NO LM";
        lm.Restart();
        return "RESTART";
    }

    public static string Target()
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        return lm != null && lm.Level != null ? lm.Level.targetTime.ToString("F0") : "?";
    }

    /// <summary>Reads the player's coin wallet balance (for verifying flip/reward bonuses).</summary>
    public static string Coins()
    {
        var cur = MudRider.Core.GameServices.Get<MudRider.Economy.CurrencyManager>();
        return cur != null ? "bal=" + cur.Balance : "NO CUR";
    }

    /// <summary>Launches the live bike into a mid-air backflip to verify flip detection. Returns the balance before launch.</summary>
    public static string Flip()
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null || lm.Bike == null) return "NO BIKE";
        var cur = MudRider.Core.GameServices.Get<MudRider.Economy.CurrencyManager>();
        int bal = cur != null ? cur.Balance : -1;
        // Tune for a clean test flip: soft launch (gentle landing, no impact crash), no auto-level
        // cancel, a cap that yields ~1 rotation over the airtime so it lands near upright.
        lm.Bike.Stats.maxAngularVelocity = 170f;
        lm.Bike.Stats.landingImpactThreshold = 2000f;
        // Test only: suppress every crash path so this open-loop test lands cleanly at any angle,
        // isolating the flip-detection/award path (a real player lands wheels-down by modulating lean).
        var crash = lm.Bike.Crash;
        if (crash != null)
        {
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var t = typeof(MudRider.Bike.BikeCrashController);
            t.GetField("upsideDownAngle", bf)?.SetValue(crash, 999f);
            t.GetField("headImpactMinSpeed", bf)?.SetValue(crash, 9999f);
        }
        // Hold full back-lean so airControlTorque drives a real sustained backflip (as a player does);
        // a one-shot angular velocity is bled off by the jointed wheel bodies.
        var input = lm.GetComponent<MudRider.Input.BikeInputHandler>();
        if (input != null) { lm.Bike.SetInput(input); input.SetLeanBack(true); }
        var c = lm.Bike.Chassis;
        Vector2 v = new Vector2(4f, 24f); // long air so the sustained spin clears a full rotation
        c.linearVelocity = v;
        // The bike is chassis + two jointed wheel bodies; launch them all or the joints drag it down.
        foreach (var w in lm.Bike.GetComponentsInChildren<MudRider.Bike.WheelController>())
        {
            var rb = w.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = v;
        }
        return $"FLIP launched bal={bal}";
    }

    /// <summary>Releases the lean held by Flip().</summary>
    public static string Unlean()
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null) return "NO LM";
        var input = lm.GetComponent<MudRider.Input.BikeInputHandler>();
        if (input != null) { input.SetLeanBack(false); input.SetLeanForward(false); }
        return "UNLEAN";
    }

    /// <summary>Progress summary: finish x, bike x, crash screen visible, collected coins.</summary>
    public static string Progress()
    {
        var lm = Object.FindFirstObjectByType<MudRider.Level.LevelManager>();
        if (lm == null || lm.Level == null) return "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var sb = new System.Text.StringBuilder();
        sb.Append("level=").Append(lm.Level.id);
        sb.Append(" finished=").Append(lm.IsFinished);
        sb.Append(" x=").Append(lm.Bike != null ? lm.Bike.transform.position.x.ToString("F1") : "?");
        sb.Append("/").Append(lm.Level.finishX.ToString("F0"));
        sb.Append(" y=").Append(lm.Bike != null ? lm.Bike.transform.position.y.ToString("F1") : "?");
        sb.Append(" rot=").Append(lm.Bike != null ? MudRider.Utilities.MathUtil.NormalizeAngle(lm.Bike.Chassis.rotation).ToString("F0") : "?");
        sb.Append(" v=").Append(lm.Bike != null ? lm.Bike.ForwardSpeed.ToString("F1") : "?");
        sb.Append(" t=").Append(lm.Timer != null ? lm.Timer.Elapsed.ToString("F1") : "?");
        sb.Append(" active=").Append(lm.Bike != null && lm.Bike.IsActive);
        sb.Append(" coins=").Append(lm.Collectibles != null ? lm.Collectibles.Collected + "/" + lm.Collectibles.Total : "?");
        foreach (var s in Object.FindObjectsByType<MudRider.UI.UIScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s.IsVisible && s.name != "HUD") sb.Append(" ui:").Append(s.name);
        return sb.ToString();
    }
}

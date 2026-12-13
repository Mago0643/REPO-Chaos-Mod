using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using DataValue = Lego.ChaosMod.Backend.SaveData.DataValue;

namespace Lego.ChaosMod.Backend;
public struct EventOptions(float chance = 1f, bool oncePerLevel = false, bool multiplayerOnly = false, bool singleplayerOnly = false, bool hideTimer = false) {
    /// <summary>
    /// The probability that the event will occur. (0f ~ 1f range)
    /// </summary>
    public float chance = Mathf.Clamp01(chance);

    /// <summary>
    /// Whether the event should run only once per level.
    /// </summary>
    public bool oncePerLevel = oncePerLevel;

    /// <summary>
    /// Whether the event should run only in multiplayer.
    /// </summary>
    public bool multiplayerOnly = multiplayerOnly;

    /// <summary>
    /// Whether the event should run only in singleplayer.
    /// </summary>
    public bool singleplayerOnly = singleplayerOnly;

    /// <summary>
    /// Whether the event should not display time text. <para>
    /// This is useful for making fake once events.    </para>
    /// If you're changing this after text is created, call <c>ChaosEvent.ForceUpdateName</c> to update it manually.
    /// </summary>
    public bool hideTimer = hideTimer;

    /// <summary>
    /// Makes timer events acts like "once" event. <para>
    /// Hides the timer text, and does not disappear when timer hits zero.</para>
    /// </summary>
    public bool actAsOnceEvent = false;
}

public sealed class EventPrefs {
    // these are cannot be used as save key name, because every config uses this by default.
    private static string[] exception_save_key_name = [ "enabled", "chance", "timeMult" ];

    /// <summary>
    /// The language key name of this config data.
    /// </summary>
    public string nameKey = "missing_translation";

    /// <summary>
    /// The language key description of this config data. <para>
    /// <b>Please remind that description can not be seen with some value types.</b></para>
    /// </summary>
    public string descKey = "missing_translation";

    internal static bool SaveDataKeyError = true;
    
    /// <summary>
    /// The save data key for this config data.
    /// </summary>
    public string saveDataKey {
        get => _saveDataKey;
        set {
            if (SaveDataKeyError && !string.IsNullOrEmpty(exception_save_key_name.Find(str => str == value))) {
                Logging.Error($"You cannot use keyword \"{value}\" as a config key.");
                return;
            }
            _saveDataKey = value;
        }
    }
    private string _saveDataKey = "";

    /// <summary>
    /// Default value for this config.
    /// </summary>
    public DataValue DefaultValue {
        get => _dv;
        set {
            _dv = value;
            ValueType = value.GetType();
        }
    }
    private DataValue _dv;
    
    /// <summary>
    /// The current data value from preferences.
    /// </summary>
    public DataValue Value { get; internal set; }

    /// <summary>
    /// The config target of chaos event.
    /// </summary>
    public ChaosEvent Event { get; internal set; }

    /// <summary>
    /// Fired when <see cref="Value"/> is changed.
    /// </summary>
    public UnityEvent<DataValue> OnChangeValue = new();

    /// <summary>
    /// The type of the value.
    /// </summary>
    public Type ValueType { get; private set; }

    /// <summary>
    /// Mininum value of the <see cref="Value"/> if the type is numeric type.
    /// </summary>
    public float minValue = float.MinValue;
    /// <summary>
    /// Maxinum value of the <see cref="Value"/> if the type is numeric type.
    /// </summary>
    public float maxValue = float.MaxValue;
    /// <summary>
    /// this setting is about config menu
    /// </summary>
    public int precision = 2;

    /// <summary>
    /// Creates new Event Config data.
    /// </summary>
    /// <param name="cEvent">The target chaos event.</param>
    /// <param name="nameKey">Name language key, for showing in the options menu.</param>
    /// <param name="descKey">Description language key, for showing in the options menu.</param>
    /// <param name="saveDataKey">Key name to save in the preferences.</param>
    public EventPrefs(ChaosEvent cEvent, string nameKey, string descKey, string saveDataKey, DataValue defaultValue) {
        this.nameKey = nameKey;
        this.descKey = descKey;
        this.saveDataKey = saveDataKey;
        this.Event = cEvent;
        this.DefaultValue = defaultValue;

        GetValueFromPreferences();
    }

    /// <summary>
    /// Creates new Event Config data, without description key.
    /// </summary>
    /// <param name="cEvent">The target chaos event.</param>
    /// <param name="nameKey">Name language key, for showing in the options menu.</param>
    /// <param name="saveDataKey">Key name to save in the preferences.</param>
    public EventPrefs(ChaosEvent cEvent, string nameKey, string saveDataKey, DataValue defaultValue) {
        this.nameKey = nameKey;
        this.saveDataKey = saveDataKey;
        this.Event = cEvent;
        this.DefaultValue = defaultValue;

        GetValueFromPreferences();
    }

    bool PrefNullCheck(SaveData prefs) {
        if (prefs == null) {
            Logging.Error("Preferences are not initialized. You shouldn't seeing this. What have you done?");
            return true;
        }
        return false;
    }

    /// <summary>
    /// Writes current config data to the preferences.
    /// </summary>
    internal void Save() {
        var prefs = ChaosMod.GetPreferences();
        if (PrefNullCheck(prefs)) return;

        prefs.Set($"{Event.ogNameKey}_{saveDataKey}", Value);
    }

    /// <summary>
    /// If you trying to get value, see <see cref="Value"/>!! <para>
    /// This function force reads data value from preferences.</para>
    /// </summary>
    public DataValue GetValueFromPreferences() {
        var prefs = ChaosMod.GetPreferences();
        if (PrefNullCheck(prefs)) {
            _Internal_Change_Value(DefaultValue);
            return Value;
        }

        if (prefs.HasKey($"{Event.ogNameKey}_{saveDataKey}")) {
            _Internal_Change_Value(prefs.Get<DataValue>($"{Event.ogNameKey}_{saveDataKey}"));
            return Value;
        }
        Logging.Error($"Cannot found config data with key: \"{Event.ogNameKey}_{saveDataKey}\"");
        _Internal_Change_Value(DefaultValue);
        return Value;
    }

    internal void _Internal_Change_Value(DataValue val)
    {
        Value = val;
        OnChangeValue?.Invoke(Value);
    }
}

[Obsolete("Modifier is deprecated, use ChaosEvent instead.")]
public abstract class Modifier: ChaosEvent { public Modifier(string nameKey, string descriptionKey): base(nameKey, descriptionKey) {} }
public abstract class ChaosEvent {
    /// <summary>
    /// The instance of <c>ChaosController</c>.
    /// </summary>
    protected ChaosController controller => ChaosController.instance;

    /// <summary>
    /// Whether this event has ended.
    /// </summary>
    public bool finished = false;

    /// <summary>
    /// Whether this event is of the one-time trigger type.
    /// </summary>
    public bool isOnce = false;

    /// <summary>
    /// The maximum time value for this event.
    /// </summary>
    public float maxTimer = 10f;
    
    /// <summary>
    /// The minimum time value for this event.
    /// </summary>
    public float minTimer = 9f;

    /// <summary>
    /// Time remaining for this event.
    /// </summary>
    public float timerSelf = 0f;

    /// <summary>
    /// The name of this event.
    /// <para>
    /// <b>This gives you the language key.</b> to get real name of event, call <see cref="GetName"/> instead.
    /// </para>
    /// </summary>
    public string nameKey = "";

    /// <summary>
    /// The option of this event.
    /// </summary>
    public EventOptions options;

    /// <summary>
    /// The description of this event.
    /// <para>
    /// <b>This gives you the language key.</b> to get real description of event, call <see cref="GetDesc"/> instead.
    /// </para>
    /// </summary>
    public string descriptionKey = "";

    /// <summary>
    /// Whether this event is running.
    /// </summary>
    public bool IsRunning { get => timerSelf > 0f; }

    /// <summary>
    /// The special ID of this event.
    /// </summary>
    public int ID = 0;

    /// <summary>
    /// Whether this event runs. (for options)
    /// </summary>
    public bool enabled = true;

    /// <summary>
    /// Fired when player is revived.
    /// </summary>
    public UnityEvent<PlayerAvatar> onPlayerRespawned = new();

    /// <summary>
    /// Fired when player is dead.
    /// </summary>
    public UnityEvent<PlayerAvatar> onPlayerDead = new();

    /// <summary>
    /// Fired when enemy is despawned.
    /// </summary>
    public UnityEvent<EnemyParent> onEnemyDespawned = new();

    /// <summary>
    /// Fired when enemy is respawned.
    /// </summary>
    public UnityEvent<EnemyParent> onEnemyRespawned = new();

    /// <summary>
    /// Fired when enemy is dead.
    /// </summary>
    public UnityEvent<EnemyParent> onEnemyDeath = new();

    /// <summary>
    /// User's preferences for this event.
    /// </summary>
    public List<EventPrefs> prefs = [];

    /// <summary>
    /// Default preferences for this event.
    /// </summary>
    internal List<EventPrefs> defaultPrefs = [];

    internal string ogNameKey = "";
    public ChaosEvent(string nameKey, string descriptionKey)
    {
        ogNameKey = this.nameKey = nameKey;
        this.descriptionKey = descriptionKey;
        options = new EventOptions();

        // i should kms (keep myself safe) for doing this
        EventPrefs.SaveDataKeyError = false;
        defaultPrefs = [
            new(this, "options_evts_enabled", "enabled", true),
            new(this, "options_evts_chance", "chance", 0f),
            new(this, "options_evts_range", "timeMult", 1f)
        ];
        EventPrefs.SaveDataKeyError = true;
    }

    /// <summary>
    /// Called when this event registered in chaos event manager. <para>
    /// You <b>"should"</b> set up options in here. </para>
    /// </summary>
    public virtual void OnRegister() {}

    /// <summary>
    /// Called when this event starts.
    /// <para>
    /// This event not added in the <c>controller.events</c> list yet.
    /// </para>
    /// </summary>
    public virtual void OnStart() {}

    public void Start() {
        timerSelf = GetTime();

        if (ChaosMod.IsDebug)
            Logging.Log("New Event: " + GetName());

        if (options.oncePerLevel)
        {
            if (!ChaosEventManager.Excludes.Contains(this))
                ChaosEventManager.Excludes.Add(this);
        }

        OnStart();
    }

    /// <summary>
    /// Called when chaos mod is making UI objects. (Runs when the mod is loading) <para>
    /// When you need to add some assets for this event, this is the place.</para>
    /// <paramref name="rect"/> is layered under the overlay texts. <para>
    /// Also remember that objects that you create here keep remains while game is keep running, so clean up those objects in <see cref="OnLeave"/> if needed.</para>
    /// </summary>
    /// <param name="rect">RectTransform of chaos mod's canvas.</param>
    public virtual void OnCreate(RectTransform rect) {}

    /// <summary>
    /// Same as <see cref="OnCreate"/> function, but this runs when player started game.
    /// </summary>
    /// <param name="rect">RectTransform of chaos mod's canvas.</param>
    public virtual void OnStartGame(RectTransform rect) {}

    /// <summary>
    /// Called when player leaved current room. <para>
    /// If you need to clean up some objects that made on <see cref="OnCreate"/>, this is the place.</para>
    /// </summary>
    public virtual void OnLeave() {}

    /// <summary>
    /// Called when this event starts, but late.
    /// <para>
    /// This method calls after appending this event to the <c>controller.events</c>
    /// </para>
    /// </summary>
    public virtual void StartPost() {}

    /// <summary>
    /// Returns the event's validity period.
    /// </summary>
    public virtual float GetTime()
    {
        if (isOnce) return 0;
        return UnityEngine.Random.Range(minTimer, maxTimer);
    }

    /// <summary>
    /// Returns this event's real name.
    /// </summary>
    public virtual string GetName()
        => Language.GetText(nameKey);

    /// <summary>
    /// Returns this event's real description.
    /// </summary>
    public virtual string GetDesc()
        => Language.GetText(descriptionKey);

    /// <summary>
    /// Forces event text to update its name. <para>
    /// (also updates text for <see cref="options.hideTimer"/>) </para>
    /// </summary>
    public void ForceUpdateName() {
        if (controller == null) return;
        
        int index = controller.events.FindIndex(data => data.evt.nameKey == nameKey);
        if (index == -1) {
            Logging.Warn($"ForceUpdateName | Cannot find event name with key: {nameKey}");
            return;
        }

        ChaosMod.Instance.SetEventText(index);
    }
    
    /// <summary>
    /// Fired on every frame while event is active.
    /// </summary>
    public virtual void Update() {}

    public void Finish() {
        finished = true;
        OnFinished();
    }

    /// <summary>
    /// Called when event is finished.
    /// </summary>
    public virtual void OnFinished() {}
}
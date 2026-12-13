using MenuLib;
using MenuLib.MonoBehaviors;
using MenuLib.Structs;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Lego.ChaosMod.Backend;
public sealed class ChaosConfigManager
{
    // do not change this
    const int CANVAS_WIDTH = 640;
    const int CANVAS_HEIGHT = 360;

    private static REPOButton? titleButton;
    private static bool registered = false;
    private static string PAGE_NAME = "";
    internal static void Register() {
        if (registered) {
            TitleMenuAnimation();
            return;
        }
        registered = true;

        PAGE_NAME = Language.GetText("button_config", "Chaos Mod Config");
        MenuAPI.BuilderDelegate callback = parent => {
            var btn = MenuAPI.CreateREPOButton(PAGE_NAME, CreateConfigMenu, parent);
            btn.rectTransform.localPosition = new Vector2((CANVAS_WIDTH - btn.rectTransform.sizeDelta.x) / 2f, 0f);
        };

        MenuAPI.BuilderDelegate titleCallback = parent => {
            titleButton = MenuAPI.CreateREPOButton(PAGE_NAME, CreateConfigMenu, parent);
            titleButton.rectTransform.localPosition = new Vector2((CANVAS_WIDTH - titleButton.rectTransform.sizeDelta.x) / 2f, -200f);
            TitleMenuAnimation();
        };

        MenuAPI.AddElementToMainMenu(titleCallback);
        MenuAPI.AddElementToLobbyMenu(callback);
        MenuAPI.AddElementToEscapeMenu(callback);
    }

    internal static void TitleMenuAnimation()
    {
        if (!SemiFunc.IsMainMenu() || titleButton == null) {
            titleButton = null!;
            return;
        }

        if (MenuPageMain.instance == null || !MenuPageMain.instance.doIntroAnimation) {
            titleButton.rectTransform.localPosition = new Vector2(
                (CANVAS_WIDTH - titleButton.rectTransform.sizeDelta.x) / 2f,
                0f
            );
            return;
        }

        ChaosMod.Instance.StartCoroutine(ButtonAnimation());
    }

    static IEnumerator ButtonAnimation()
    {
        yield return new WaitUntil(() => MenuPageMain.instance.waitTimer > 3f);

        if (titleButton == null) yield break;

        RectTransform rect = titleButton.rectTransform;
        float targetY = 0f;
        while (rect != null && rect.localPosition.y < -0.01f && SemiFunc.IsMainMenu()) {
            rect.localPosition = new Vector3(
                (CANVAS_WIDTH - titleButton.rectTransform.sizeDelta.x) / 2f,
                Mathf.Lerp(rect.localPosition.y, targetY, Time.deltaTime * 2f),
                0f
            );
            
            yield return null;
        }

        if (rect == null || !SemiFunc.IsMainMenu()) yield break;

        rect.localPosition = new Vector3(CANVAS_WIDTH / 2f, targetY, 0f);
    }

    static REPOPopupPage? categoryPage;
    static string[] categories = ["options_general", "options_events"];
    static string[] categories_default = ["General", "Events"];
    static bool hasChanges = false;
    static bool isInConfigMenu = false;
    static string lastSelectedCategoryKey = "";
    static REPOPopupPage? menuPage;
    internal static void CreateConfigMenu()
    {
        if (categoryPage != null) {
            categoryPage.ClosePage(true);
            Object.Destroy(categoryPage.gameObject);
            categoryPage = null!;
        }

        LocalizedElementCallbacks.Clear();
        
        categoryPage = MenuAPI.CreateREPOPopupPage("options_categories", REPOPopupPage.PresetSide.Left, false, true, 0);
        categoryPage.scrollView.scrollSpeed = 3f;
        categoryPage.maskPadding = categoryPage.maskPadding with { top = 35 };

        MakeLocalized("options_categories", "Categories", t => categoryPage.headerTMP.text = t);
        
        // create shits
        // configPage.maskPadding = new Padding(0, 0, 0, 0);
        // var repoButton = MenuAPI.CreateREPOButton("A button", () => Logging.Log("I was clicked!"), configPage.scrollView.transform, Vector2.zero);

        for (int i = 0; i < categories.Length; i++) {
            string name = categories[i];
            string default_str = categories_default[i];
            string translated = Language.GetText(name, default_str);
            categoryPage.AddElementToScrollView(scrollView => {
                var btn = MenuAPI.CreateREPOButton(default_str, () => CreateSettingCategoryMenu(name), scrollView);
                btn.labelTMP.fontStyle = FontStyles.Normal;
                MakeLocalized(name, default_str, translate => btn.labelTMP.text = translate);
                return btn.rectTransform;
            });
        }

        categoryPage.AddElement(parent => {
            var exitButton = MenuAPI.CreateREPOButton("options_back", () => {
                if (hasChanges) ChaosMod.Instance.SaveSettings();
                LocalizedElementCallbacks.Clear();
                categoryPage.ClosePage(true);
                lastSelectedCategoryKey = "";
                hasChanges = false;
            }, parent, new Vector2(66f, 18f));
            MakeLocalized("options_back", "Back", trans => exitButton.labelTMP.text = trans);
        });

        categoryPage.OpenPage(false);
    }

    static bool forceRefresh = false;
    static void CreateSettingCategoryMenu(string categoryKey)
    {
        if (menuPage != null) {
            Object.Destroy(menuPage.gameObject);
        }

        var save = ChaosMod.GetPreferences();
        if (!forceRefresh) {
            if (lastSelectedCategoryKey == categoryKey) return;
            if (isInConfigMenu && menuPage != null) menuPage.ClosePage(true);
        }

        isInConfigMenu = true;

        var page = MenuAPI.CreateREPOPopupPage(categoryKey, REPOPopupPage.PresetSide.Right, true, false, 5f);
        page.scrollView.scrollSpeed = 3f;

        MakeLocalized(categoryKey, null!, t => page.headerTMP.text = t);

        menuPage = page;

        if (realConfigMenu != null) realConfigMenu.ClosePage(true);

        switch (categoryKey) {
            case string s when s == categories[0]: { // General
                CreateCategoryGeneral();
                break;
            }
            case string s when s == categories[1]: { // Events
                CreateCategoryEvents();
                break;
            }
            default: {
                Logging.Error($"Failed to make config menu: Did not found category with name: \"{categoryKey}\"");
                break;
            }
        }

        Vector2 pageSize = page.menuPage.rectTransform.sizeDelta;
        Vector2 menuPos = page.menuPage.rectTransform.position;
        page.AddElement(parent => {
            var saveButton = MenuAPI.CreateREPOButton("options_save_and_close", () => {
                if (hasChanges) ChaosMod.Instance.SaveSettings();
                hasChanges = false;
                page.ClosePage(true);
                lastSelectedCategoryKey = "";
                isInConfigMenu = false;
            }, parent, new Vector2(page!.rectTransform.localPosition.x + 335f, 20f));
            MakeLocalized("options_save_and_close", "Save and Close", t => saveButton.labelTMP.text = t);
        });
        page.onEscapePressed = () => {
            lastSelectedCategoryKey = "";
            if (hasChanges) ChaosMod.Instance.SaveSettings();
            hasChanges = false;
            isInConfigMenu = false;
            return true;
        };

        page.OpenPage(true);
        lastSelectedCategoryKey = categoryKey;

        Logging.Log("Created Category Menu!");
    }
    
    /// <summary>
    /// these are called when language is changed
    /// </summary>
    static List<System.Action> LocalizedElementCallbacks = new();

    public static string[] Languages { get; } = [
        "한국어",
        "English"
    ];
    internal static Dictionary<string, string> LanguageToKey { get; } = new() {
        {"한국어", "ko"},
        {"English", "en-us"},
    };
    internal static Dictionary<string, int> LanguageMaxCharacter { get; } = new() {
        {"한국어", 28},
        {"English", 70}
    };

    static void MakeLocalized(string key, string fallback, System.Action<string> onApply)
    {
        void Run() => onApply(Language.GetText(key, fallback));
        Run();
        LocalizedElementCallbacks.Add(Run);
    }

    // how the fuc do i make this shit not bugged
    static REPOTextScroller AddREPOTextScroller(TMP_Text text, int maxCharacters) {
        var scroller = text.gameObject.AddComponent<REPOTextScroller>();
        scroller.maxCharacters = maxCharacters;
        text.enableAutoSizing = false;
        ChaosMod.Instance.StartCoroutine(scroller.Animate());
        return scroller;
    }

    static void CreateCategoryGeneral()
    {
        var page = menuPage!;
        var save = ChaosMod.GetPreferences();

        // language
        page.AddElementToScrollView(parent => {
            var slider = MenuAPI.CreateREPOSlider("options_language", "options_language_desc",
                (string s) => {},
                parent,
                Languages,
                defaultOption: "English"
            );
            slider.SetValue(Languages.IndexOf(save.Get("Language", "English")), false);
            slider.onValueChanged = f => {
                string item = slider.stringOptions.ElementAtOrDefault(System.Convert.ToInt32(f)) ?? slider.stringOptions.FirstOrDefault();

                if (LanguageToKey.TryGetValue(item, out string key)) {
                    Language.Load(key);
                } else {
                    Logging.Error("Did not found registered language name: " + item);
                    return;
                }

                save.Set("Language", item);
                hasChanges = true;
                foreach (var element in LocalizedElementCallbacks) element?.Invoke();
            };
            MakeLocalized("options_language", "Language", translated => slider.labelTMP.text = translated);
            MakeLocalized("options_language_desc", "The language to use in this mod.", translated => slider.descriptionTMP.text = translated);
            // AddREPOTextScroller(slider.descriptionTMP, LanguageMaxCharacter[save.Get("Language", "English")]);
            return slider.rectTransform;
        });

        // max timer
        page.AddElementToScrollView(parent => {
            var slider = MenuAPI.CreateREPOSlider("options_timer", "options_timer_desc",
                i => {
                    save.Set("Timer-len", i);
                    hasChanges = true;
                    if (ChaosMod.Generated) { // do remapping if mod is already running
                        ChaosController.instance.eventTimer =
                            SemiFunc.Remap(0, ChaosMod.MaxEventTimer, 0, i, ChaosController.instance.eventTimer);
                    }
                    ChaosMod.MaxEventTimer = i;
                }, parent, min: 5, max: 120, defaultValue: 20
            );
            slider.SetValue(save.Get("Timer-len", 20), false);
            MakeLocalized("options_timer", "Timer Duration", translated => slider.labelTMP.text = translated);
            MakeLocalized("options_timer_desc", "A value that determines whether an event should run every few seconds. Default is 20.",
                translated => slider.descriptionTMP.text = translated
            );
            
            // var shit = AddREPOTextScroller(slider.descriptionTMP, LanguageMaxCharacter[save.Get("Language", "English")]);
            return slider.rectTransform;
        });

        // disable
        page.AddElementToScrollView(parent => {
            var toggle = MenuAPI.CreateREPOToggle(
                Language.GetText("options_disable_timer", "Disable Timer"),
                b => {
                    save.Set("Disable-Timer", b);
                    hasChanges = true;
                    ChaosMod.DISABLE_TIMER = b;
                }, parent, leftButtonText: "DISABLE", rightButtonText: "ENABLE", defaultValue: false
            );
            toggle.SetState(save.Get("Disable-Timer", false), false);
            MakeLocalized("options_disable_timer", "Disable Timer", translated => toggle.labelTMP.text = translated);
            return toggle.rectTransform;
        });

        page.AddElementToScrollView(parent => { // how do i show color preset menu???
            var input = MenuAPI.CreateREPOInputField(
                "options_gauge_color",
                s => {}, parent,
                placeholder: "#RRGGBB", defaultValue: "#900000", onlyNotifyOnSubmit: true
            );
            input.inputStringSystem.SetValue(save.Get("Bar_Color", "#900000"), false);
            input.inputStringSystem.onValueChanged = value => {
                Color c = Color.white;
                try {
                    c = Util.HexToColor(value);
                } catch (System.Exception e) {
                    Logging.Error($"Error while converting hex color code:\n{e.Message}");
                    return;
                }

                ChaosMod.Instance.barImg!.color = c;

                save.Set("Bar_Color", value);
                hasChanges = true;
            };
            MakeLocalized("options_gauge_color", "Time Bar Color", t => input.labelTMP.text = t);
            return input.rectTransform;
        });

        page.AddElementToScrollView(parent => {
            var toggle = MenuAPI.CreateREPOToggle(
                "options_dizziness",
                b => {
                    ChaosMod.Instance.dizziness = b;
                    save.Set("Dizziness", b);
                    hasChanges = true;
                }, parent, leftButtonText: "YES", rightButtonText: "NO", defaultValue: false
            );
            toggle.SetState(save.Get("Dizziness", false), false);
            MakeLocalized("options_dizziness", "Dizziness", str => toggle.labelTMP.text = str);
            return toggle.rectTransform;
        });

        page.AddElementToScrollView(parent => {
            var toggle = MenuAPI.CreateREPOToggle(
                "options_family_friendly",
                b => {
                    ChaosMod.Instance.familyFriendly = b;
                    save.Set("Family", b);
                    hasChanges = true;
                }, parent, defaultValue: false
            );
            toggle.SetState(save.Get("Family", false), false);
            MakeLocalized("options_family_friendly", "Family Friendly", str => toggle.labelTMP.text = str);
            return toggle.rectTransform;
        });

        page.AddElementToScrollView(parent => {
            var toggle = MenuAPI.CreateREPOToggle(
                "options_dev_mode",
                b => {
                    ChaosMod.Instance.DevMode = b;
                    save.Set("dev", b);
                    hasChanges = true;
                }, parent, defaultValue: false
            );
            toggle.SetState(save.Get("dev", false), false);
            MakeLocalized("options_dev_mode", "Developer Mode", str => toggle.labelTMP.text = str);
            return toggle.rectTransform;
        });

        page.AddElementToScrollView(parent => {
            var slider = MenuAPI.CreateREPOSlider(
                "options_event_despawn_time", "options_event_despawn_time_desc",
                i => {
                    if (ChaosMod.Generated) {
                        var events = ChaosMod.Instance.controller!.events;
                        foreach (var data in events) {
                            if (data == null || !data.evt.isOnce) continue;
                            data.evtNameText.DespawnTimer = SemiFunc.Remap(0, ChaosMod.Instance.TextDespawnTime, 0, i, data.evtNameText.DespawnTimer);
                        }
                    }
                    ChaosMod.Instance.TextDespawnTime = i;
                    save.Set("Text despawn", i);
                    hasChanges = true;
                }, parent, min: 0, max: 120, defaultValue: 0
            );
            slider.SetValue(save.Get("Text despawn", 0), false);
            MakeLocalized("options_event_despawn_time", "Text Despawn Time", t => slider.labelTMP.text = t);
            MakeLocalized(
                "options_event_despawn_time_desc",
                "This sets once-trigger event text's despawn time.\n(it is the thing that shows event name on screen with no time)\nIf value is zero, then it will be deleted on speific position.",
                t => slider.descriptionTMP.text = t
            );
            // AddREPOTextScroller(slider.descriptionTMP, LanguageMaxCharacter[save.Get("Language", "English")]);
            return slider.rectTransform;
        });
    }

    static REPOPopupPage? realConfigMenu;
    static void CreateCategoryEvents()
    {
        var page = menuPage!;

        System.Action openMenu = () => page.OpenPage(true);
        System.Func<Transform, EventPrefs, RectTransform> addConfigElement = (parent, prefs) => {
            REPOElement element = null!; // stfu
            switch (prefs.ValueType.ToString()) { // If you're seeing this, i know this is not an great solution. maybe i'll make it better some time
                case "System.Int32" or "System.Single": {
                    element = MenuAPI.CreateREPOSlider(
                        Language.GetText(prefs.nameKey),
                        Language.GetText(prefs.descKey), fl => {
                            prefs.Value = fl;
                            prefs.Save();
                        }, parent, min: prefs.minValue, max: prefs.maxValue, precision: prefs.precision
                    );
                    break;
                }
                
                default: {
                    element = MenuAPI.CreateREPOLabel("Unknown Type", parent);
                    break;
                }
            }
            return element?.rectTransform;
        };

        foreach (var f in ChaosEventManager._events) {
            page.AddElementToScrollView(parent => {
                string name = f.GetName();
                var defprefs = f.defaultPrefs;
                var cusprefs = f.prefs;
                var REPO = MenuAPI.CreateREPOButton(
                    name, () => {
                        page.ClosePage(false);
                        lastSelectedCategoryKey = "";

                        // the "real" config menu.
                        realConfigMenu = MenuAPI.CreateREPOPopupPage(name, REPOPopupPage.PresetSide.Right, false, false);
                        realConfigMenu.onEscapePressed = () => false;

                        // make default config
                        realConfigMenu.AddElementToScrollView(parent => {
                            var text = MenuAPI.CreateREPOLabel("Default Config", parent);
                            return text.rectTransform;
                        });

                        foreach (var conf in defprefs)
                            realConfigMenu.AddElementToScrollView(parent => addConfigElement(parent, conf));

                        // make custom event settings (if there is one)
                        if (cusprefs.Count > 0) {
                            realConfigMenu.AddElementToScrollView(parent => {
                                var text = MenuAPI.CreateREPOLabel("Event Config", parent);
                                return text.rectTransform;
                            });

                            foreach (var conf in cusprefs)
                                realConfigMenu.AddElementToScrollView(parent => addConfigElement(parent, conf));
                        }
                        

                        realConfigMenu.OpenPage(false);
                    }, parent
                );
                return REPO.rectTransform;
            });
        }


    }
}
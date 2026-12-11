using Lego.ChaosMod.Backend;
using UnityEngine;

namespace Lego.ChaosMod.Events;
public class AddHealthEvent: ChaosEvent {
    int[] amounts = [];
    int selected = 0;
    public AddHealthEvent(): base("evt_health", "evt_health_desc") {
        isOnce = true;
        options.oncePerLevel = true;
        ID = 8;
    }

    public override void OnRegister() {
        EventPrefs healthAmount = new(this, "options_evt_possible_health", "amounts", new int[] { 100, 50, 0, -25 });
        healthAmount.OnChangeValue.AddListener(value => amounts = (int[])value);
        prefs.Add(healthAmount);
    }

    public override void OnStart() {
        selected = Random.Range(0, amounts.Length);
        int amount = amounts[selected];
        if (amount == 0) return;

        if (SemiFunc.IsMasterClientOrSingleplayer()) {
            foreach (var plr in Object.FindObjectsByType<PlayerHealth>(0))
            {
                bool isMinus = Mathf.Sign(amount) < 0;
                if (isMinus)
                    plr.Hurt(Mathf.Abs(amount), true);
                else
                    plr.Heal(Mathf.Abs(amount));
            }
        }

    }
}
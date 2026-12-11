using Lego.ChaosMod.Backend;
using UnityEngine;

namespace Lego.ChaosMod.Events;
public class BreakAllDoorEvent: ChaosEvent // this also gets too annoying if all door breaks
{
    public BreakAllDoorEvent(): base("evt_break_all_door", "evt_break_all_door_desc") {
        isOnce = true;
        ID = 6;
    }

    public override void OnRegister() {
        prefs = [ new(this, "options_evt_break_door_funni", "funny_door", true) ];
    }

    public override void OnStart() {
        foreach (var @object in GameObject.FindObjectsByType<HingeJoint>(0)) {
            Rigidbody rb = @object.GetComponent<Rigidbody>();
            if ((bool)prefs[0].Value)
                rb.AddForce(@object.transform.forward, ForceMode.Impulse);
            else
                Object.Destroy(@object);
        }
    }
}
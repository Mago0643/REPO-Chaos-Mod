using Lego.ChaosMod.Backend;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lego.ChaosMod.Events;
public class DisableLightingEvent: ChaosEvent
{
    public DisableLightingEvent(): base("evt_disable_all_lights", "evt_disable_all_lights_desc")
    {
        minTimer = 20f;
        maxTimer = 40f;
        ID = 25;
    }

    public AmbientMode ogAmbientMode;
    public Color ogAmbientLight;

    public override void OnStart() {
        ogAmbientMode = RenderSettings.ambientMode;
        ogAmbientLight = RenderSettings.ambientLight;
    }

    public override void Update() {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white;
        RenderSettings.fog = false;
    }

    public override void OnFinished()
    {
        base.OnFinished();

        RenderSettings.ambientMode = ogAmbientMode;
        RenderSettings.ambientLight = ogAmbientLight;
        RenderSettings.fog = true;
    }
}
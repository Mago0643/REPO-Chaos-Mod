using Lego.ChaosMod.Backend;
using UnityEngine;

namespace Lego.ChaosMod.Events;
public class GameSpeedEvent: ChaosEvent
{
    float[] mults = [];
    int selectedIdx = 0;
    public GameSpeedEvent(float[] mults): base("evt_game_speed", "evt_game_speed_desc")
    {
        minTimer = 20f;
        maxTimer = 25f;
        this.mults = mults;
        ID = 3;
    }

    public override string GetName()
        => Language.GetText(nameKey).Replace("%f", mults[selectedIdx].ToString());

    public override void OnStart() {
        selectedIdx = Random.Range(0, mults.Length);
        Time.timeScale = mults[selectedIdx];
    }

    public override void OnFinished() => Time.timeScale = 1f;
}
using Lego.ChaosMod.Backend;
using UnityEngine;

namespace Lego.ChaosMod.Events;
public class VoicePitchEvent: ChaosEvent
{
    float[] pitches = [];
    int selectedIdx = 0;

    public VoicePitchEvent(float[] pitches): base("evt_voice_pitch", "evt_voice_pitch_desc")
    {
        minTimer = 30f;
        maxTimer = 60f;

        options.multiplayerOnly = true;
        this.pitches = pitches;
        ID = 20;
    }

    public override void OnStart()
        => selectedIdx = Random.Range(0, pitches.Length);

    public float timeShit = 0f;
    public override void Update()
    {
        if (timeShit > 0f)
            timeShit -= Time.unscaledDeltaTime;
        else
        {
            timeShit = .5f;
            foreach (var pa in SemiFunc.PlayerGetAll())
                pa.voiceChat.OverridePitch(pitches[selectedIdx], 1f, 1f, 0.5f);
        }

    }
}
using Lego.ChaosMod.Backend;
using UnityEngine;

public class InfiniteJumpEvent: ChaosEvent
{
    public InfiniteJumpEvent(): base("evt_infinite_jump", "evt_infinite_jump_desc")
    {
        minTimer = 60f;
        maxTimer = 120f;
        ID = 37;
    }

    public override void OnStart() {
        timer = 0f;
    }

    private float timer = 0f;
    public override void Update()
    {
        if (timer > 0f)
            timer -= Time.fixedDeltaTime;
        else {
            PlayerController.instance.JumpExtraCurrent = 200;
            timer = 1f;
        }
    }

    public override void OnFinished() {
        timer = 9e9f;
        PlayerController.instance.JumpExtraCurrent = PlayerController.instance.JumpExtra;

        base.OnFinished();
    }
}
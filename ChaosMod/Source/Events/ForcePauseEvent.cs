using Lego.ChaosMod.Backend;

namespace Lego.ChaosMod.Events;
public class ForcePauseEvent: ChaosEvent // why this does not work??
{
    public ForcePauseEvent(): base("evt_force_pause", "evt_force_pause_desc")
    {
        isOnce = true;
    }

    public override void OnStart() {
        base.OnStart();
        MenuPageEsc.instance?.menuPage.PageStateSet(MenuPage.PageState.Opening);
    }
}
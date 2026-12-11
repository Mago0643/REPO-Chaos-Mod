using Lego.ChaosMod.Backend;

namespace Lego.ChaosMod.Events;
[System.Obsolete("why are you trying to use this lol", true)]
public class ShowADEvent: ChaosEvent // this is also unused because videos are taking long to load (also it EATS TOO MANY RAM)
{
    public ShowADEvent(): base("광고 시청", "개발자도 먹고 살아야죠...") {}

    #if false
    public override float GetTime()
        => ChaosMod.Instance.adViewer!.GetLength();

    public override void OnStart()
    {
        ChaosMod.Instance.adViewer!.SetVideo();
        ChaosMod.Instance.adViewer.Show();
    }

    public override void OnFinished()
        => ChaosMod.Instance.adViewer!.Hide();
    #endif
}
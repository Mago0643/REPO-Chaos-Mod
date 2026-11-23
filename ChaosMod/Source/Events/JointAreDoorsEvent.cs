using Lego.ChaosMod.Backend;
using UnityEngine;

namespace Lego.ChaosMod.Events;
public class JointAreDoorsEvent: ChaosEvent // hmm
{
    public JointAreDoorsEvent(): base("evt_show_all_drawers_in_map", "evt_show_all_drawers_in_map_desc")
    {
        isOnce = true;
        options.oncePerLevel = true;
        ID = 12;
    }

    public override void OnStart()
    {
        var doorTarget = Object.FindAnyObjectByType<DirtFinderMapDoorTarget>();
        if (doorTarget == null)
        {
            if (ChaosMod.IsDebug)
                Logging.Warn("Cannot find DirtFinderMapDoorTarget");
            return;
        }

        foreach (var @object in Object.FindObjectsByType<HingeJoint>(0))
        {
            if (!@object.TryGetComponent<DirtFinderMapDoor>(out var map))
            {
                var door = @object.gameObject.AddComponent<DirtFinderMapDoor>();
                door.DoorPrefab = doorTarget.gameObject;
            }
        }
    }
}
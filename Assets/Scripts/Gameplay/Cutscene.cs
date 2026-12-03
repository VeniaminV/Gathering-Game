using System;
using System.Collections;
using UnityEngine;

public class Cutscene : MonoBehaviour
{
    public bool Playing { get; private set; }
    public string Line { get; private set; }

    GameManager G => GameManager.I;

    public void Intro()
    {
        StartCoroutine(Run(new[]
        {
            "Three years ago, something fell from the sky.",
            "The cities emptied. Nature moved back in.",
            "You wake up alone in what's left of the suburbs...",
            "Gather. Rebuild. Find out what really happened."
        }, World.CraterCenter, true, () => { if (!G.HasFlag("customized")) G.hud.Open(HUD.Win.Customize); }));
    }

    public void Midpoint()
    {
        StartCoroutine(Run(new[]
        {
            "The crystal pulses. Slowly. Like a heartbeat.",
            "It isn't a rock from space. It's alive - and this is only a root.",
            "Something bigger is pulling the strings, somewhere up north...",
            "Maybe Ruvim can make sense of the research log."
        }, World.CraterCenter, false, null));
    }

    public void Ending()
    {
        StartCoroutine(Run(new[]
        {
            "The Heart shatters into a thousand dull grey shards.",
            "All across the land, the crystals go quiet. The humming stops.",
            "The wolves' eyes stop glowing. The ice in the north starts to melt.",
            "It will take years to rebuild. But for the first time, it feels possible.",
            "THE END  -  thank you for playing Survival Craft!  (free play continues)"
        }, World.HeartCenter, false, () => { G.SetFlag("ending"); G.Save(); }));
    }

    IEnumerator Run(string[] lines, Vector3 focus, bool meteor, Action done)
    {
        Playing = true;
        G.cam.focus = focus;
        if (meteor) StartCoroutine(Meteor());
        foreach (var l in lines)
        {
            Line = l;
            float t = 0;
            yield return null;
            while (t < 3.5f)
            {
                t += Time.deltaTime;
                if (t > 0.4f && GameInput.SkipDown) break;
                yield return null;
            }
        }
        Line = null;
        G.cam.focus = null;
        Playing = false;
        done?.Invoke();
    }

    IEnumerator Meteor()
    {
        var root = G.world.Root;
        var m = Art.P(PrimitiveType.Sphere, root, World.CraterCenter + new Vector3(40, 70, 40), Vector3.one * 3f, Art.Hex("#FF8A3D"), false, 4f);
        Art.P(PrimitiveType.Sphere, m.transform, Vector3.zero, Vector3.one * 0.7f, Models.Crystal, false, 4f);
        Vector3 start = m.transform.position, end = World.CraterCenter + Vector3.up;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 2.5f;
            m.transform.position = Vector3.Lerp(start, end, t * t);
            if (Time.frameCount % 2 == 0)
            {
                var trail = Art.P(PrimitiveType.Sphere, root, m.transform.position, Vector3.one * 2f, Art.Hex("#FFC14D"), false, 3f);
                Destroy(trail, 0.4f);
            }
            yield return null;
        }
        Destroy(m);
        G.cam.Shake(0.8f);
        var flash = Art.P(PrimitiveType.Sphere, root, end, Vector3.one, Art.Hex("#E6B3FF"), false, 5f);
        for (float f = 0; f < 1f; f += Time.deltaTime * 2f)
        {
            flash.transform.localScale = Vector3.one * Mathf.Lerp(1, 25, f);
            yield return null;
        }
        Destroy(flash);
    }
}

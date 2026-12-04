using UnityEngine;

// background sounds (v0.19): birds by day, crickets at night, waves on the Coast, wind up north and in the storm,
// drips in caves. Quiet and occasional, on the sound effects volume.
public class Ambience : MonoBehaviour
{
    float t = 3f;
    GameManager G => GameManager.I;

    void Update()
    {
        if (G == null || G.player == null || G.Blocked) return;
        t -= Time.deltaTime;
        if (t > 0) return;
        var p = G.player.transform.position;
        var area = World.AreaAt(p);
        bool night = G.dayNight.IsNight;
        if (G.InArena) { t = Random.Range(3f, 6f); Sfx.Play(Sfx.Wind, 0.35f); return; }
        if (area != null && area.id == "coast") { t = Random.Range(2.5f, 4f); Sfx.Play(Sfx.Wave, 0.4f); return; }
        if (World.InCave(p)) { t = Random.Range(2f, 5f); Sfx.Play(Sfx.Pick, 0.06f); return; } // a drip somewhere in the dark
        int z = World.ZoneAt(p.z);
        if (z == 3 || (G.climate != null && G.climate.Stormy)) { t = Random.Range(4f, 7f); Sfx.Play(Sfx.Wind, 0.3f); return; }
        if (night) { t = Random.Range(1.5f, 3.5f); Sfx.Play(Sfx.Cricket, 0.12f); return; }
        if (z <= 1 && (G.climate == null || !G.climate.Raining)) { t = Random.Range(4f, 9f); Sfx.Play(Sfx.Bird, 0.13f); return; }
        t = Random.Range(4f, 8f);
    }
}

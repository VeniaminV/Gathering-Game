using UnityEngine;

// moving your progress between phone and PC without any server:
// "Copy save code" puts your whole save on the clipboard, "Load save code" reads one back.
// (a real cloud save through Unity Gaming Services can slot in here later - same SaveData.)
public class CloudSync : MonoBehaviour
{
    GameManager G => GameManager.I;
    public string lastCode = "";

    public void CopyCode()
    {
        G.Save();
        lastCode = SaveSystem.Export(G.S);
        GUIUtility.systemCopyBuffer = lastCode;
        G.Toast("Save code copied! Paste it on your other device.");
    }

    public bool LoadFromClipboard()
    {
        var code = GUIUtility.systemCopyBuffer;
        var d = SaveSystem.Import(code);
        if (d == null) { G.Toast("That's not a valid save code"); return false; }
        G.Toast("Save loaded - restarting...");
        G.LoadOther(d);
        return true;
    }
}

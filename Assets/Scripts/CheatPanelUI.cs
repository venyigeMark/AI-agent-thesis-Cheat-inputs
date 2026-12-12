using UnityEngine;

/// <summary>
/// Nagyon primitív Cheat Panel (roadmap 1. fázis). IMGUI-val, nem kell hozzá Canvas.
/// F1-gyel ki/be kapcsolható. Az ember játékoson lévő CheatController-t állítja.
/// Később lecserélhető rendes UI-ra, a CheatController marad ugyanaz.
/// </summary>
public class CheatPanelUI : MonoBehaviour
{
    public CheatController target;
    public KeyCode toggleKey = KeyCode.F1;
    bool visible;

    void Update()
    {
        // Ha az új Input System-et használod, ezt cseréld Keyboard.current.f1Key.wasPressedThisFrame-re
        if (Input.GetKeyDown(toggleKey))
        {
            visible = !visible;
            Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = visible;
        }
    }

    void OnGUI()
    {
        if (!visible || target == null) return;

        GUILayout.BeginArea(new Rect(20, 20, 260, 220), "CHEAT PANEL", GUI.skin.window);

        GUILayout.Label($"Sebesség: x{target.speedMultiplier:F1}");
        float s = GUILayout.HorizontalSlider(target.speedMultiplier, 1f, 10f);

        GUILayout.Label($"Ugrás: x{target.jumpMultiplier:F1}");
        float j = GUILayout.HorizontalSlider(target.jumpMultiplier, 1f, 10f);

        bool inv = GUILayout.Toggle(target.isInvisible, " Láthatatlanság");

        if (!Mathf.Approximately(s, target.speedMultiplier) ||
            !Mathf.Approximately(j, target.jumpMultiplier) ||
            inv != target.isInvisible)
        {
            target.speedMultiplier = s;
            target.jumpMultiplier = j;
            target.isInvisible = inv;
            target.Apply();
        }

        GUILayout.Space(10);
        if (GUILayout.Button("Reset")) target.ResetCheats();

        GUILayout.EndArea();
    }
}

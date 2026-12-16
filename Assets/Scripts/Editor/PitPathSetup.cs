using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Center Pit Path (GameScreen): puts the straight part of the pit path on one
// straight line in the middle of the pit lane. The entry and exit points are not moved.
public static class PitPathSetup
{
    // Middle of the pit lane: picture row 558 -> world z
    const float LaneZ = (378f - 558f) * 160f / 1344f;

    [MenuItem("Tools/Center Pit Path")]
    static void Center()
    {
        RaceManager rm = Object.FindFirstObjectByType<RaceManager>();
        if (rm == null || rm.pitPathPoints == null) { Debug.LogWarning("Open the GameScreen scene first."); return; }

        int moved = 0;
        foreach (Transform p in rm.pitPathPoints)
        {
            if (p == null) continue;
            Vector3 pos = p.position;
            // Points along the lane (between the pit wall's ends); the exit curve stays as it is
            if (pos.x < -21f || pos.x > 30f) continue;
            Undo.RecordObject(p, "Center pit path");
            p.position = new Vector3(pos.x, pos.y, LaneZ);
            moved++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Pit path: " + moved + " points moved to the lane centre (z = " + LaneZ.ToString("0.00") + ").");
    }
}

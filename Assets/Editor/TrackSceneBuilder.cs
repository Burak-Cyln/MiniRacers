using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Builds the scene of a new track out of GameScreen: same cars, powers and screen texts, another road.
//   Assets/Editor/Tracks/SnowTrack.json          = the shape of the road, walls, pit and starting places (picture pixels, 1344 wide)
//   Assets/img/Background/SnowBackground.jpg     = the picture
// Tools > Tracks > Rebuild Snow Track makes Assets/Scenes/SnowTrack.unity again after one of them was changed.
public static class TrackSceneBuilder
{
    [System.Serializable]
    public class Data
    {
        public string outer, inner;              // the two edges of the road
        public string[] solid;                   // fences and rails: nobody gets through
        public string waypoints, pitPath, grid;  // grid = front line of the starting places 1-6
        public string finish, checkpoint, pitEntry, pitExit, pitEntryTarget, pitBlocker;
        public float pitBlockerAngle;            // the invisible wall in front of PIT IN is a little turned, so it stays off the road
        public int forward, checkpointForward;   // 1 = to the right, -1 = to the left
    }

    [MenuItem("Tools/Tracks/Rebuild Snow Track")]
    public static void Snow() { Build("SnowTrack", "Assets/img/Background/SnowBackground.jpg"); }

    static void Build(string name, string picture)
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Leave play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Data d = JsonUtility.FromJson<Data>(File.ReadAllText("Assets/Editor/Tracks/" + name + ".json"));

        // The scene itself: the first time a copy of the first track
        string scene = "Assets/Scenes/" + name + ".unity", folder = "Assets/Scenes/" + name;
        if (!File.Exists(scene)) AssetDatabase.CopyAsset("Assets/Scenes/GameScreen.unity", scene);
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Scenes", name);
        EditorSceneManager.OpenScene(scene);

        // The colour filter of the first track turns white snow grey: here the picture is shown as it is
        foreach (UnityEngine.Rendering.Volume v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)) v.gameObject.SetActive(false);
        Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = false;

        // Road
        Transform track = GameObject.Find("Track").transform;
        track.Find("Ground").GetComponent<MeshRenderer>().sharedMaterial = Ground(name, picture);
        for (int i = track.childCount - 1; i >= 0; i--)
            if (track.GetChild(i).name != "Ground") Object.DestroyImmediate(track.GetChild(i).gameObject);
        int aiWall = LayerMask.NameToLayer("AIWall");
        Transform road = Child(track, "RoadWalls"), solid = Child(track, "SolidWalls"), points = Child(track, "Waypoints");
        TrackBuilder.AddWalls(d.outer, road, aiWall);
        TrackBuilder.AddWalls(d.inner, road, aiWall);
        foreach (string s in d.solid) TrackBuilder.AddWalls(s, solid, 0);
        RoadArea area = track.GetComponent<RoadArea>();
        area.outer = TrackBuilder.ToXZ(TrackBuilder.Parse(d.outer));
        area.inner = TrackBuilder.ToXZ(TrackBuilder.Parse(d.inner));
        Vector3[] way = TrackBuilder.Parse(d.waypoints);
        // At the last waypoint a rival decides to drive into the pit, so it has to come before the entrance
        if ((way[way.Length - 1].x - TrackBuilder.Parse(d.pitEntry)[0].x) * d.forward > -5f) Debug.LogError(name + ": the last waypoint must be before PIT IN, otherwise no rival takes the pit.");
        for (int i = 0; i < way.Length; i++) Child(points, "WP_" + i.ToString("00")).position = way[i];

        // Finish line, checkpoint, pit
        RaceManager rm = Object.FindFirstObjectByType<RaceManager>();
        Vector3 forward = Vector3.right * d.forward;
        Trigger(rm, "FinishLine", d.finish, forward);
        Trigger(rm, "Checkpoint", d.checkpoint, Vector3.right * d.checkpointForward);
        Trigger(rm, "PitEntry", d.pitEntry, forward);
        Trigger(rm, "PitExit", d.pitExit, forward);
        Transform blocker = rm.transform.Find("PitBlocker");
        Place(blocker, d.pitBlocker);
        blocker.rotation = Quaternion.Euler(0f, d.pitBlockerAngle, 0f);
        Place(rm.pitEntryTarget, d.pitEntryTarget);
        Vector3[] pit = TrackBuilder.Parse(d.pitPath);
        for (int i = 0; i < pit.Length && i < rm.pitPathPoints.Length; i++) rm.pitPathPoints[i].position = pit[i];
        rm.waypointRoot = points;

        // Cars: the player starts last, each one just behind its line
        Vector3[] grid = TrackBuilder.Parse(d.grid);
        List<Car> cars = new List<Car>(Object.FindObjectsByType<AICar>(FindObjectsSortMode.None));
        cars.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        cars.Add(Object.FindFirstObjectByType<PlayerCar>());
        for (int i = 0; i < cars.Count; i++)
        {
            Transform t = cars[i].transform;
            t.position = new Vector3(grid[i].x, t.position.y, grid[i].z) - forward * (cars[i].stats.carSize + 0.3f);
            t.rotation = Quaternion.LookRotation(forward);
            AICar rival = cars[i] as AICar;
            if (rival != null) rival.waypoints = new Transform[0];   // it looks for the new ones when the race starts
            EditorUtility.SetDirty(cars[i]);
        }
        PowerBox[] boxes = Object.FindObjectsByType<PowerBox>(FindObjectsSortMode.None);   // they find their own place during the race
        for (int i = 0; i < boxes.Length; i++)
        {
            Vector3 p = way[(i + 1) * way.Length / (boxes.Length + 1)];
            boxes[i].transform.position = new Vector3(p.x, boxes[i].transform.position.y, p.z);
        }

        // Where the rivals can drive
        NavMeshSurface surface = track.GetComponent<NavMeshSurface>();
        string mesh = folder + "/NavMesh-Track.asset";
        surface.RemoveData();
        surface.navMeshData = null;
        AssetDatabase.DeleteAsset(mesh);
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData, mesh);
        EditorUtility.SetDirty(surface);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AddToBuild(scene);
        Debug.Log(name + " is ready: " + way.Length + " waypoints, " + (road.childCount + solid.childCount) + " walls.");
    }

    // A copy of the first track's material with the new picture
    static Material Ground(string name, string picture)
    {
        string path = "Assets/img/" + name + "Mat.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            AssetDatabase.CopyAsset("Assets/img/TrackMat.mat", path);
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
        m.SetTexture("_BaseMap", t);
        m.SetTexture("_MainTex", t);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Child(Transform parent, string name)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Trigger(RaceManager rm, string name, string at, Vector3 forward)
    {
        Transform t = rm.transform.Find(name);
        Place(t, at);
        t.GetComponent<RaceTrigger>().forward = forward;
    }

    // The height stays as it is
    static void Place(Transform t, string at)
    {
        Vector3 p = TrackBuilder.Parse(at)[0];
        t.position = new Vector3(p.x, t.position.y, p.z);
    }

    static void AddToBuild(string path)
    {
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == path)) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}

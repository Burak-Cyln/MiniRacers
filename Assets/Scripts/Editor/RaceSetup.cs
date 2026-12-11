using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RaceSetup
{
    // Front line of each grid box (measured from GameBackground). Cars face -X,
    // so a car is placed behind its line by half its length plus a small gap.
    static readonly Vector3[] GridLines =
    {
        new Vector3(4.64f, 0.55f, -28.33f),
        new Vector3(8.93f, 0.55f, -31.67f),
        new Vector3(13.21f, 0.55f, -28.33f),
        new Vector3(17.62f, 0.55f, -31.67f),
        new Vector3(22.02f, 0.55f, -28.33f),
        new Vector3(26.48f, 0.55f, -31.67f),
    };

    static Vector3 Slot(int i, float size)
    {
        return GridLines[i] + new Vector3(size + 0.3f, 0f, 0f);
    }

    [MenuItem("Tools/Setup Racers")]
    static void Setup()
    {
        CarStats stats = FindOrCreateStats();

        for (int i = 1; i <= 5; i++)
        {
            GameObject go = GameObject.Find("AICar" + i);
            if (go == null)
            {
                Debug.LogWarning("AICar" + i + " was not found in the scene.");
                continue;
            }

            SetupBody(go, Slot(i - 1, stats.carSize), stats.carSize);

            go.layer = 0; // Default: like the player, AI cars can leave the road

            NavMeshAgent agent = GetOrAdd<NavMeshAgent>(go);
            agent.radius = 0.3f;
            agent.height = 1f;
            agent.baseOffset = 0.5f;

            AICar ai = GetOrAdd<AICar>(go);
            ai.stats = stats;
            ai.driverName = "AI " + i;
        }

        PlayerCar player = Object.FindFirstObjectByType<PlayerCar>();
        if (player != null)
        {
            SetupBody(player.gameObject, Slot(5, stats.carSize), stats.carSize);
            if (player.stats == null) player.stats = stats;
            player.driverName = "Player";
        }
        else
        {
            Debug.LogWarning("PlayerCar was not found in the scene.");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Racers placed on the grid. Player is in slot 6.");
    }

    static void SetupBody(GameObject go, Vector3 position, float size)
    {
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        go.transform.localScale = new Vector3(size, 1f, 2f * size);

        Rigidbody rb = GetOrAdd<Rigidbody>(go);
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.mass = 1f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        MeshRenderer mesh = go.GetComponent<MeshRenderer>();
        if (mesh != null) mesh.enabled = false;

        BoxCollider box = GetOrAdd<BoxCollider>(go);
        box.center = Vector3.zero;
        box.size = new Vector3(1.2f, 1f, 1f);
        string[] mats = AssetDatabase.FindAssets("NoFriction t:PhysicsMaterial");
        if (mats.Length > 0) box.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(AssetDatabase.GUIDToAssetPath(mats[0]));

        // If the image was put directly on the car, move it to a child
        SpriteRenderer own = go.GetComponent<SpriteRenderer>();
        if (own != null)
        {
            GameObject child = new GameObject("Sprite");
            child.transform.SetParent(go.transform, false);
            SpriteRenderer copy = child.AddComponent<SpriteRenderer>();
            copy.sprite = own.sprite;
            copy.color = own.color;
            copy.sharedMaterial = own.sharedMaterial;
            Object.DestroyImmediate(own);
        }

        SpriteRenderer sprite = go.GetComponentInChildren<SpriteRenderer>();
        if (sprite == null)
        {
            Debug.LogWarning(go.name + " has no car image. Drag its sprite onto it in the Hierarchy.");
            return;
        }

        sprite.gameObject.name = "Sprite";
        sprite.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        sprite.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        // The car body fills ~90% of the image height; make it 2 m long, keep proportions
        float imageHeight = sprite.sprite != null ? sprite.sprite.bounds.size.y : 11.52f;
        float k = 2f / (0.905f * imageHeight);
        sprite.transform.localScale = new Vector3(k, k / 2f, 1f);
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c == null) c = go.AddComponent<T>();
        return c;
    }

    static CarStats FindOrCreateStats()
    {
        string[] guids = AssetDatabase.FindAssets("t:CarStats");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<CarStats>(AssetDatabase.GUIDToAssetPath(guids[0]));

        CarStats stats = ScriptableObject.CreateInstance<CarStats>();
        AssetDatabase.CreateAsset(stats, "Assets/CarStats.asset");
        AssetDatabase.SaveAssets();
        return stats;
    }
}

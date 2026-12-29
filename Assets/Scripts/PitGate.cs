using UnityEngine;
using UnityEngine.AI;

// Invisible gate on the pit entrance. Closed by default: its NavMesh Obstacle carves
// the pit entrance out of the NavMesh. It swings open only for a car that still
// needs its joker lap, then closes again.
public class PitGate : MonoBehaviour
{
    public float approachDistance = 15f;
    public float swingSpeed = 240f;
    public float openAngle = -90f;

    public bool IsOpen { get; private set; }

    private Vector3 forward = Vector3.left;   // which way the cars drive past the pit
    private float angle;
    private float closeAt;

    public static PitGate Create(Transform entry, BoxCollider entryBox)
    {
        float length = entryBox.size.z;

        // The pivot (hinge) sits at the inner end of the entrance
        GameObject pivot = new GameObject("PitGate");
        pivot.transform.position = entry.TransformPoint(entryBox.center + new Vector3(0f, 0f, length / 2f));

        GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arm.name = "Arm";
        arm.transform.SetParent(pivot.transform, false);
        arm.transform.localPosition = new Vector3(0f, 0.25f, -length / 2f);
        arm.transform.localScale = new Vector3(0.4f, 1.5f, length);   // reaches the ground so it carves
        // Invisible and not solid: it only changes the NavMesh (Scene view shows the carve)
        arm.GetComponent<Renderer>().enabled = false;
        arm.GetComponent<Collider>().enabled = false;

        NavMeshObstacle obstacle = arm.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.zero;
        obstacle.size = Vector3.one;
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;

        PitGate gate = pivot.AddComponent<PitGate>();
        gate.forward = entry.GetComponent<RaceTrigger>().forward;
        gate.openAngle = 90f * Mathf.Sign(gate.forward.x);   // swings towards the cars that are coming
        return gate;
    }

    void Update()
    {
        RaceManager rm = RaceManager.Instance;
        bool needed = false;

        if (rm != null && rm.Cars != null)
        {
            foreach (Car car in rm.Cars)
            {
                Vector3 d = car.transform.position - transform.position;
                d.y = 0f;

                // Never close on a car that is just going through
                if (car.InPit)
                {
                    if (d.magnitude < 8f) needed = true;
                    continue;
                }

                // A car that still needs its joker is coming (it is not past the gate yet)
                if (car.WantsPitEntry && d.magnitude < approachDistance && Vector3.Dot(d, forward) < 2f) needed = true;
            }
        }

        if (needed) closeAt = Time.time + 0.6f;
        IsOpen = Time.time < closeAt;

        float target = IsOpen ? openAngle : 0f;
        angle = Mathf.MoveTowards(angle, target, swingSpeed * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}

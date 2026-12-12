using UnityEngine;

// One script for every race trigger: finish line, checkpoint, pit entry and pit exit.
[RequireComponent(typeof(BoxCollider))]
public class RaceTrigger : MonoBehaviour
{
    public enum Kind { FinishLine, Checkpoint, PitEntry, PitExit }

    public Kind kind;
    [Tooltip("Direction cars must be moving for the trigger to count")]
    public Vector3 forward = Vector3.left;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        Car car = other.GetComponentInParent<Car>();
        if (car == null) return;

        Vector3 velocity = other.attachedRigidbody != null ? other.attachedRigidbody.linearVelocity : Vector3.zero;
        bool goingForward = Vector3.Dot(velocity, forward) > 0f;

        switch (kind)
        {
            case Kind.FinishLine:
                if (goingForward) car.CrossFinishLine();
                break;
            case Kind.Checkpoint:
                if (goingForward) car.PassCheckpoint();
                break;
            case Kind.PitEntry:
                if (goingForward && car.CanTakeJoker && RaceManager.Instance != null) car.EnterPit(RaceManager.Instance.PitPath);
                break;
            case Kind.PitExit:
                car.EndPit();
                break;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = kind == Kind.FinishLine ? Color.white : kind == Kind.Checkpoint ? Color.cyan : Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(GetComponent<BoxCollider>().center, GetComponent<BoxCollider>().size);
    }
}

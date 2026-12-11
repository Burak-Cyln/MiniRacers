using UnityEngine;

[CreateAssetMenu(fileName = "CarStats", menuName = "MiniRacers/Car Stats")]
public class CarStats : ScriptableObject
{
    public float maxSpeed = 14f;
    public float acceleration = 30f;
    public float brakePower = 45f;
    public float turnSpeed = 180f;
    public float grassMultiplier = 0.5f;
    public float pitSpeed = 6f;

    [Tooltip("How fast a sideways push (from a crash) fades away")]
    public float grip = 20f;

    [Header("Size (press Tools > Setup Racers after changing)")]
    public float carSize = 1.5f;
}

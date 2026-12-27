using UnityEngine;

public class SpeedEffect : MonoBehaviour
{
    public float Multiplier { get; private set; } = 1f;
    private float endTime;

    public float Left { get { return Mathf.Max(0f, endTime - Time.time); } }

    public void Apply(float multiplier, float duration)
    {
        Multiplier = multiplier;
        endTime = Time.time + duration;
    }

    void Update()
    {
        if (Time.time >= endTime) Multiplier = 1f;
    }
}
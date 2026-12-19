using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Detects when the view of a hand crosses into a different 45-degree orientation.
/// It does not render, capture, or cache anything. Subscribe to AngleChanged and let
/// the existing snapshot setup take the capture.
/// </summary>
public class HandViewAngleTrigger : MonoBehaviour
{
    private const int StepsPerAxis = 8;
    private const float StepDegrees = 45f;
    private const int OrientationCount = StepsPerAxis * StepsPerAxis * StepsPerAxis;

    [Serializable]
    public class AngleChangedEvent : UnityEvent { }

    [Header("Transforms")]
    [SerializeField] private Transform hand;
    [SerializeField] private Transform viewer;

    [Header("Notification")]
    [Tooltip("Invoked once when the nearest 45-degree orientation changes. Read CurrentAnglesDegrees in the listener.")]
    [SerializeField] private AngleChangedEvent angleChanged = new AngleChangedEvent();

    [Header("Stability")]
    [Tooltip("The new orientation must be this much closer than the current one before switching. Helps prevent jitter at bin boundaries.")]
    [SerializeField, Min(0f)] private float boundaryHysteresisDegrees = 3f;
    [Tooltip("The new orientation must remain selected for this long before the event fires.")]
    [SerializeField, Min(0f)] private float confirmTime = 0.06f;

    private readonly Quaternion[] canonicalOrientations = new Quaternion[OrientationCount];
    private Vector3Int currentAnglesDegrees;
    private Quaternion currentCanonicalLocalRotation = Quaternion.identity;
    private int currentOrientationIndex = -1;
    private int pendingOrientationIndex = -1;
    private float pendingSince;

    /// <summary>Current canonical X/Y/Z angles, each one of 0, 45, ... 315 degrees.</summary>
    public Vector3Int CurrentAnglesDegrees => currentAnglesDegrees;

    /// <summary>The chosen canonical view rotation in the hand's local coordinate frame.</summary>
    public Quaternion CurrentCanonicalLocalRotation => currentCanonicalLocalRotation;

    /// <summary>Code subscribers can use the exact quantized angles as an event argument.</summary>
    public event Action<Vector3Int> OrientationChanged;

    private void Awake()
    {
        BuildCanonicalOrientations();

        if (hand == null || viewer == null)
            Debug.LogError($"Assign both Hand and Viewer on {nameof(HandViewAngleTrigger)} ({name}).", this);
    }

    private void LateUpdate()
    {
        if (hand == null || viewer == null)
            return;

        Vector3 directionFromViewerToHand = hand.position - viewer.position;
        if (directionFromViewerToHand.sqrMagnitude < 0.000001f)
            return;

        // Convert the viewer's direction into hand-local space. This makes the same
        // view key apply even when the player and hand rotate together in world space.
        Quaternion worldViewRotation = Quaternion.LookRotation(directionFromViewerToHand, viewer.up);
        Quaternion localViewRotation = Quaternion.Inverse(hand.rotation) * worldViewRotation;
        int orientationIndex = FindNearestOrientation(localViewRotation);

        if (currentOrientationIndex < 0)
        {
            SetCurrentOrientation(orientationIndex);
            return;
        }

        if (orientationIndex == currentOrientationIndex)
        {
            pendingOrientationIndex = -1;
            return;
        }

        float currentDistance = Quaternion.Angle(localViewRotation, canonicalOrientations[currentOrientationIndex]);
        float nextDistance = Quaternion.Angle(localViewRotation, canonicalOrientations[orientationIndex]);
        if (currentDistance - nextDistance < boundaryHysteresisDegrees)
        {
            pendingOrientationIndex = -1;
            return;
        }

        if (pendingOrientationIndex != orientationIndex)
        {
            pendingOrientationIndex = orientationIndex;
            pendingSince = Time.unscaledTime;
            return;
        }

        if (Time.unscaledTime - pendingSince < confirmTime)
            return;

        SetCurrentOrientation(orientationIndex);
    }

    private void SetCurrentOrientation(int orientationIndex)
    {
        currentOrientationIndex = orientationIndex;
        pendingOrientationIndex = -1;
        currentAnglesDegrees = IndexToAngles(orientationIndex);
        currentCanonicalLocalRotation = canonicalOrientations[orientationIndex];
        angleChanged?.Invoke();
        OrientationChanged?.Invoke(currentAnglesDegrees);
    }

    private void BuildCanonicalOrientations()
    {
        for (int z = 0; z < StepsPerAxis; z++)
        {
            for (int y = 0; y < StepsPerAxis; y++)
            {
                for (int x = 0; x < StepsPerAxis; x++)
                {
                    int index = AnglesToIndex(x, y, z);
                    canonicalOrientations[index] = Quaternion.Euler(
                        x * StepDegrees,
                        y * StepDegrees,
                        z * StepDegrees);
                }
            }
        }
    }

    private int FindNearestOrientation(Quaternion localViewRotation)
    {
        int nearestIndex = 0;
        float nearestMatch = -1f;

        // Quaternion comparison avoids Euler wraparound and gimbal lock while the
        // candidates remain the fixed 45-degree combinations on all three axes.
        for (int i = 0; i < canonicalOrientations.Length; i++)
        {
            float match = Mathf.Abs(Quaternion.Dot(localViewRotation, canonicalOrientations[i]));
            if (match > nearestMatch)
            {
                nearestMatch = match;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }

    private static int AnglesToIndex(int x, int y, int z)
    {
        return x + StepsPerAxis * (y + StepsPerAxis * z);
    }

    private static Vector3Int IndexToAngles(int index)
    {
        int x = index % StepsPerAxis;
        int y = (index / StepsPerAxis) % StepsPerAxis;
        int z = index / (StepsPerAxis * StepsPerAxis);
        return new Vector3Int(x * 45, y * 45, z * 45);
    }
}

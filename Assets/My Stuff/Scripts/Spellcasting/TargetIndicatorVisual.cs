using AgeOfEnlightenment.Spellcasting;
using DG.Tweening;
using UnityEngine;
using static UnityEngine.Rendering.HableCurve;

public class TargetIndicatorVisual : MonoBehaviour
{
    [Header("Curve Settings")]
    public int segments = 20;          // Number of raycast steps
    public float timeStep = 0.1f;      // Physics time step per segment

    [Header("Projectile Properties")]
    public Vector3 initialVelocity = Vector3.forward * 20f;
    public float gravityMultiplier = 1f;




    public LayerMask HittableLayers;
    public Transform Aimer;
    public float MaxDistance = 10;
    public float FollowSpeed = 10;

    public bool PauseMovement = false;

    public bool ValidLocation => selfRenderer.enabled && PauseMovement;

    //Valid optiosn for a targetting visual are
    // - Raycast
    // - Arc
    TargetMethod _targetMethod = TargetMethod.Arc;

    RaycastHit castHit;

    Renderer selfRenderer;
    Tweener movementTween;

    private void Awake()
    {
        selfRenderer = GetComponent<Renderer>();
        movementTween = DOVirtual.Float(0, 1, 1f, (val) =>
        {
            transform.position = Vector3.Lerp(transform.position, castHit.point, Time.deltaTime * FollowSpeed);
        }).SetLoops(-1);
    }

    public void Setup(TargetingSettings settings, Transform aimer)
    {
        HittableLayers = ~settings.IgnoredLayers;

        MaxDistance = settings.CastDistance;

        _targetMethod = settings.Method;

        Aimer = aimer;
    }

    public void PauseMotion()
    {
        PauseMovement = true;

        movementTween?.Pause();

        if (!ValidLocation)
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (!PauseMovement)
        {
            if (_targetMethod == TargetMethod.Raycast)
            {
                SetVisual(Physics.Raycast(Aimer.transform.position, Aimer.transform.up, out castHit, MaxDistance, HittableLayers));
                //The direction is something we should set as well
            }
            else if (_targetMethod == TargetMethod.Arc)
            {
                CastCurvedRay(Aimer.transform.position, Aimer.transform.up * initialVelocity.magnitude);
            }
        }
    }
    void SetVisual(bool newState)
    {
        if(newState && !selfRenderer.enabled)
        {
            transform.position = castHit.point;
        }

        selfRenderer.enabled = newState;
    }
    private void OnDestroy()
    {
        movementTween?.Kill();
    }


    void CastCurvedRay(Vector3 startPosition, Vector3 velocity)
    {
        Vector3 currentPosition = startPosition;
        Vector3 gravity = Physics.gravity * gravityMultiplier;
        float accumulatedDistance = 0f;

        for (int i = 0; i < segments; i++)
        {
            // Calculate where the projectile will move to next
            Vector3 nextPosition = currentPosition + (velocity * timeStep) + (0.5f * gravity * timeStep * timeStep);

            // Calculate the distance of this specific segment
            float segmentDistance = Vector3.Distance(currentPosition, nextPosition);

            // Check if adding this segment puts us over the maximum distance limit
            if (accumulatedDistance + segmentDistance >= MaxDistance)
            {
                // Calculate exactly how much remaining distance we are allowed to cover
                float remainingDistance = MaxDistance - accumulatedDistance;

                // Shorten the next position so it stops exactly at maxDistance
                Vector3 direction = (nextPosition - currentPosition).normalized;
                nextPosition = currentPosition + (direction * remainingDistance);

                // Perform the final clamped linecast
                SetVisual(PerformLinecast(currentPosition, nextPosition));
                break; // Exit the loop entirely because we've reached max distance
            }

            // If we haven't hit the max distance yet, perform the linecast normally
            if (PerformLinecast(currentPosition, nextPosition))
            {
                SetVisual(true);
                break; // Exit the loop because we hit a physical collider
            }

            SetVisual(false);

            // Update variables for the next iteration
            accumulatedDistance += segmentDistance;
            velocity += gravity * timeStep;
            currentPosition = nextPosition;
        }
    }

    bool PerformLinecast(Vector3 start, Vector3 end)
    {
        if (Physics.Linecast(start, end, out castHit, HittableLayers))
        {
            Debug.DrawLine(start, castHit.point, Color.red);
            return true;
        }

        // Draw the path green if it hasn't hit anything yet
        Debug.DrawLine(start, end, Color.green);
        return false;
    }

}

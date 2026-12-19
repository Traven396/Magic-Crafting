using AgeOfEnlightenment.PlayerController;
using UnityEngine;

public class FootstepAudioPlayer : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] float FootstepVolume = 0.5f;
    [SerializeField] float FootstepDistance = 1.8f;
    PlayerMotionController _playerController;
    Sensor _playerSensor;
    Transform NeckPivot;

    Vector3 lastPosition;
    float distanceTraveledSinceLastStep;

    //This is on start as opposed to awake because the player controller is not guaranteed to be awake yet, and we need to get the player controller component
    private void Start()
    {
        _playerController = GetComponent<PlayerMotionController>();

        _playerSensor = _playerController.GetSensor();
        NeckPivot = _playerController.GetNeckPivot();

        lastPosition = GetHorizontalPosition();
    }



    private void Update()
    {
        
        if (_playerController.CurrentControllerState == PlayerMotionController.PlayerControllerState.Grounded)
        {
            // Play footstep audio
            Vector3 currentPosition = GetHorizontalPosition();


            float frameDistance = Vector3.Distance(currentPosition, lastPosition);
            if(frameDistance < 1.5f)
            {
                distanceTraveledSinceLastStep += frameDistance;
            }
            
            if(distanceTraveledSinceLastStep >= FootstepDistance)
            {
                distanceTraveledSinceLastStep = 0;
                if (_playerSensor.HasDetectedHit())
                {
                    SurfaceIdentifier surfaceIdentifier = _playerSensor.GetCollider().GetComponent<SurfaceIdentifier>();
                    if (surfaceIdentifier != null && surfaceIdentifier.SurfaceAudio != null)
                    {
                        AudioClip clip = surfaceIdentifier.SurfaceAudio.GetRandomClip();
                        if (clip != null)
                        {
                            SoundManagerSO.PlayClipAtPoint(clip, _playerSensor.GetPosition(), FootstepVolume, surfaceIdentifier.SurfaceAudio.PitchRange, surfaceIdentifier.SurfaceAudio.VolumeRange);
                        }
                    }
                }
            }


            lastPosition = currentPosition;
            return;
        }
        lastPosition = GetHorizontalPosition();
    }

    Vector3 GetHorizontalPosition()
    {
        return new Vector3(NeckPivot.position.x, 0, NeckPivot.position.z);
    }
}

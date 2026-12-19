using DG.Tweening;
using UnityEngine;

public class WindTunnel : MonoBehaviour
{
    [SerializeField] float LaunchStrength;
    [SerializeField] AudioClip WindTunnelSound;
    [SerializeField] float SoundVolume = .3f;
    [SerializeField] float PunchStregth = 0.2f;

    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody)
        {
            other.attachedRigidbody.AddForce(transform.forward * LaunchStrength, ForceMode.Impulse);

            if (WindTunnelSound)
                SoundManagerSO.PlayClipAtPoint(WindTunnelSound, transform.position, SoundVolume, .1f, 0.04f);

            

            transform.DOPunchScale(PunchStregth * transform.localScale, .06f);
        }
    }
}

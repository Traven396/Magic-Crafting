using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class PlayerGrabbableCollision : MonoBehaviour
{
    [SerializeField] Collider PlayerCollider;
    [SerializeField] LayerMask PlayerLayers;

    public void ObjectGrabbed(SelectEnterEventArgs args)
    {
        //Is the interactor that just grabbed it on the player layer, which would mean its the players hands
        if((PlayerLayers.value & (1 << args.interactorObject.transform.gameObject.layer)) != 0)
        {
            Physics.IgnoreCollision(PlayerCollider, args.interactableObject.transform.GetComponent<Collider>(), true);
        }
    }

    public void ObjectDropped(SelectExitEventArgs args)
    {
        if ((PlayerLayers.value & (1 << args.interactorObject.transform.gameObject.layer)) != 0)
        {
            Physics.IgnoreCollision(PlayerCollider, args.interactableObject.transform.GetComponent<Collider>(), false);
        }
    }
}

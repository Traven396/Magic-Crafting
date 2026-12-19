using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class GrowingIngredientRemover : MonoBehaviour
{
    XRGrabInteractable grabInteractable;

    IngredientGrowingArea currentHoveredArea;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void OnEnable()
    {
        grabInteractable.activated.AddListener(RemovePlant);
    }

    private void OnDisable()
    {
        grabInteractable.activated.RemoveListener(RemovePlant);
    }


    private void OnTriggerEnter(Collider other)
    {
        IngredientGrowingArea growingArea = other.GetComponent<IngredientGrowingArea>();
        if (growingArea != null)
        {
            currentHoveredArea = growingArea;
        }
    }
    private void OnTriggerStay(Collider other)
    {
        if (currentHoveredArea)
            currentHoveredArea.YesHover();
    }

    private void OnTriggerExit(Collider other)
    {
        if (currentHoveredArea != null && other.GetComponent<IngredientGrowingArea>() == currentHoveredArea)
        {
            currentHoveredArea.NoHover();
            currentHoveredArea = null;
        }
    }



    void RemovePlant(ActivateEventArgs args)
    {
        if (currentHoveredArea)
            currentHoveredArea.ClearIngredient();
    }
}

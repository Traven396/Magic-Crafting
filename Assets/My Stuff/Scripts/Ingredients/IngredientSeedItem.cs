using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class IngredientSeedItem : MonoBehaviour
{
    [SerializeField] string Name;
    [SerializeField] TMP_Text Title;
    public GrowableIngredient ingredient;

    XRGrabInteractable grabInteractable;

    IngredientGrowingArea currentHoveredGrowingArea;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        Title.text = Name;
        Title.enabled = false;
    }

    private void OnEnable()
    {
        grabInteractable.activated.AddListener(AttemptPlantingIngredient);

        grabInteractable.selectEntered.AddListener(Grabbed);
        grabInteractable.selectExited.AddListener(Released);
    }
    private void OnDisable()
    {
        grabInteractable.activated.RemoveListener(AttemptPlantingIngredient);
        grabInteractable.selectEntered.RemoveListener(Grabbed);
        grabInteractable.selectExited.RemoveListener(Released);
    }

    void Grabbed(SelectEnterEventArgs args)
    {
        Title.enabled = true;
    }
    void Released(SelectExitEventArgs args)
    {
        Title.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        IngredientGrowingArea growingArea = other.GetComponent<IngredientGrowingArea>();
        if (growingArea != null)
        {
            currentHoveredGrowingArea = growingArea;
        }
    }
    private void OnTriggerStay(Collider other)
    {
        if (currentHoveredGrowingArea)
            currentHoveredGrowingArea.YesHover();
    }

    private void OnTriggerExit(Collider other)
    {
        if(currentHoveredGrowingArea != null && other.GetComponent<IngredientGrowingArea>() == currentHoveredGrowingArea)
        {
            currentHoveredGrowingArea.NoHover();
            currentHoveredGrowingArea = null;
        }
    }

    public void AttemptPlantingIngredient(ActivateEventArgs args)
    {
        if (currentHoveredGrowingArea != null)
        {
            currentHoveredGrowingArea.SetIngredient(ingredient);
            currentHoveredGrowingArea.NoHover();
            Destroy(gameObject);
        }
    }
}

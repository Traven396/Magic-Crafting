using Alchemy.Inspector;
using System;
using UnityEngine;

public class IngredientGrowingArea : MonoBehaviour
{
    [SerializeField] Transform GrowingLocation;
    [SerializeField] GameObject HoveredVisual;
    [SerializeField] GameObject FullGrownParticles;

    [Header("Sound Effects")]
    [SerializeField] AudioClip IngredientPlantedSFX;
    [SerializeField] float PlantedSFXVolume;
    [SerializeField] AudioClip IngredientRemovedSFX;
    [SerializeField] float RemovedSFXVolume;
    [SerializeField] AudioClip IngredientHarvestedSFX;
    [SerializeField] float HarvestedSFXVolume;
    int timesHarvested = 0;
    float accumulatedGrowthTime;

    public GrowableIngredient currentIngredient;

    Transform growingObject;
    Renderer growingRenderer;
    MeshFilter growingFilter;


    bool fullyGrown, fullyHarvested;

    private void Awake()
    {
        growingObject = new GameObject("Growing Ingredient").transform;

        growingObject.parent = GrowingLocation;
        growingObject.position = GrowingLocation.position;

        growingFilter = growingObject.gameObject.AddComponent<MeshFilter>();
        growingRenderer = growingObject.gameObject.AddComponent<MeshRenderer>();

        growingObject.gameObject.SetActive(false);

        HoveredVisual.SetActive(false);
        FullGrownParticles.SetActive(false);
    }

    private void Update()
    {
        if (growingObject.gameObject.activeInHierarchy)
        {
            if(accumulatedGrowthTime < currentIngredient.GrowthTime)
            {
                accumulatedGrowthTime += Time.deltaTime;
                float growthPercent = accumulatedGrowthTime / currentIngredient.GrowthTime;
                growingObject.localScale = Vector3.one * growthPercent;
            }
            else
            {
                RipenIngredient();
            }
        }
    }

    //This script will spawn a growing prefab that slowly increases in size over time.
    //Once the growth time is finished it will replace itself with the unharvested prefab
    //The unharvested prefab will have an event attached to being grabbed by the player, or cut with scissors or something. This communicates back to the GrowingArea script allowing it to count down the harvested amount
    //When the harvested amount hits its limit then we swap to the unharvested prefab, which is where the player needs to reset the growth cycle by clearing it or something. The UnharvestedPreab will contain the logic for this maybe?

    public void ClearIngredient()
    {
        if(growingFilter.sharedMesh != null)
            SoundManagerSO.PlayClipAtPoint(IngredientRemovedSFX, transform.position, RemovedSFXVolume, 0.06f, 0.08f);


        growingFilter.mesh = null;
        growingRenderer.material = null;

        fullyGrown = false;
        fullyHarvested = false;

        timesHarvested = 0;

        growingObject.gameObject.SetActive(false);
        FullGrownParticles.SetActive(false);
    }
    public void SetIngredient(GrowableIngredient newIngredient)
    {
        if (growingFilter.sharedMesh != null)
            return;

        currentIngredient = newIngredient;

        Debug.Log("Setting a new ingredient");

        growingFilter.mesh = currentIngredient.GrowingMesh;
        growingRenderer.material = currentIngredient.GrowingMaterial;

        growingObject.localScale = Vector3.zero;

        growingObject.gameObject.SetActive(true);

        SoundManagerSO.PlayClipAtPoint(IngredientPlantedSFX, transform.position, PlantedSFXVolume, 0.06f, 0.08f);
    }
    public void HarvestIngredient()
    {
        if(timesHarvested <= currentIngredient.HarvestAmount)
        {
            timesHarvested++;
            SoundManagerSO.PlayClipAtPoint(IngredientHarvestedSFX, transform.position, HarvestedSFXVolume, 0.06f, 0.08f);
        }
        else
        {
            ExpendIngredient();
        }
    }
    void ExpendIngredient()
    {
        if (!fullyHarvested)
        {
            fullyHarvested = true;

            growingFilter.mesh = currentIngredient.HarvestedMesh;
            growingRenderer.material = currentIngredient.HarvestedMaterial;

            FullGrownParticles.SetActive(false);
        }
    }
    void RipenIngredient()
    {
        if (!fullyGrown)
        {
            Debug.Log("Fully grown mmmm");

            fullyGrown = true;
            growingFilter.mesh = currentIngredient.RipeMesh;
            growingRenderer.material = currentIngredient.RipeMaterial;

            FullGrownParticles.SetActive(true);
        }
    }


    public void YesHover()
    {
        if(!HoveredVisual.activeInHierarchy)
        {
            HoveredVisual.SetActive(true);
        }
    }
    public void NoHover()
    {
        if (HoveredVisual.activeInHierarchy)
        {
            HoveredVisual.SetActive(false);
        }
    }
}
[Serializable]
public struct GrowableIngredient
{
    [Header("Visual Settings")]
    public Mesh GrowingMesh;
    public Material GrowingMaterial;
    public Mesh RipeMesh;
    public Material RipeMaterial;
    public Mesh HarvestedMesh;
    public Material HarvestedMaterial;
    [Header("Gameplay Settings")]
    public GameObject HarvestItem;
    public float GrowthTime;
    public int HarvestAmount;
    public GrowableIngredient(Mesh growingPrefab, Material growingMaterial, Mesh unharvestedPrefab, Material ripeMaterial, Mesh harvestedPrefab, Material harvestedMaterial, GameObject harvestPrefab, float growthTime, int harvestAmount)
    {
        GrowingMesh = growingPrefab;
        GrowingMaterial = growingMaterial;
        RipeMesh = unharvestedPrefab;
        RipeMaterial = ripeMaterial;
        HarvestedMesh = harvestedPrefab;
        HarvestedMaterial = harvestedMaterial;
        HarvestItem = harvestPrefab;
        GrowthTime = growthTime;
        HarvestAmount = harvestAmount;

    }
}
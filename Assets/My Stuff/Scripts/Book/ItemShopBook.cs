using NUnit.Framework;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ItemShopBook : MonoBehaviour
{
    //List of chapters
    //Total page count of chapters
    //The ability to flip pages
    //Automatically create little tabs for the chapters
    private int CurrentPageNumber;


    [SerializeField] XRSimpleInteractable PageTurner_Left;
    [SerializeField] XRSimpleInteractable PageTurner_Right;

    [Header("Table of Contents")]
    [SerializeField] GameObject LeftTOCPage;
    [SerializeField] GameObject RightTOCPage;
    public Button[] TableOfContentsButtons;
    [Header("Specific Section")]
    [SerializeField] GameObject LeftSpecificPage;
    [SerializeField] GameObject RightSpecificPage;
    [SerializeField] TMP_Text LeftTitle, RightTitle;
    [SerializeField] Image LeftPreview, RightPreview;
    [SerializeField] TMP_Text LeftDescription, RightDescription;
    [SerializeField] TMP_Text LeftCost, RightCost;
    [Header("Actual Inventory")]
    public ShopEntry[] ShopInventory;

    int ToCPageCount => Mathf.Max(2, Mathf.CeilToInt(ShopInventory.Length / 6f));
    //If there is an odd number of ShopInventory, then the total pages is increased by 1 to account for the last page being empty
    //Left side is what equivalates if true, left side is false. YAY TERNARY
    int TotalPages => ToCPageCount + (ShopInventory.Length % 2 == 1 ? ShopInventory.Length + 1 : ShopInventory.Length);

    private void OnEnable()
    {
        PageTurner_Left.selectEntered.AddListener((x) => PreviousPage());
        PageTurner_Right.selectEntered.AddListener((x) => NextPage());
    }
    private void OnDisable()
    {
        PageTurner_Left.selectEntered.RemoveListener((x) => PreviousPage());
        PageTurner_Right.selectEntered.RemoveListener((x) => NextPage());
    }

    private void Awake()
    {
        LoadPage(1);
    }

    public bool NextPage()
    {
        var desiredPage = CurrentPageNumber + 2;

        desiredPage = Math.Min(TotalPages, desiredPage);

        if (desiredPage < TotalPages)
        {
            LoadPage(desiredPage);
            return false;
        }
        else
        {
            return true;
        }
    }
    public bool PreviousPage()
    {
        var desiredPage = CurrentPageNumber - 2;

        desiredPage = Math.Max(1, desiredPage);

        if (desiredPage < TotalPages)
        {
            LoadPage(desiredPage);
            return false;
        }
        else
        {
            return true;
        }
    }
    public void GoToPage(int pageNumber)
    {
        Debug.Log("Going to page: " + pageNumber);
        if (pageNumber % 2 == 1)
        {
            pageNumber += 1;
        }

        CurrentPageNumber = pageNumber;

        LoadPage(pageNumber);
    }

    public void LoadPage(int pageNumber)
    {

        CurrentPageNumber = pageNumber;
        if (pageNumber <= ToCPageCount)
        {
            LoadTableOfContents((pageNumber - 2) / 6);
        }
        else
        {
            LoadContentPage(pageNumber);
        }
    }


    void LoadContentPage(int pageNumber)
    {
        LeftTOCPage.SetActive(false);
        RightTOCPage.SetActive(false);
        LeftSpecificPage.SetActive(true);
        RightSpecificPage.SetActive(true);


        //This means that the first content page will equal out to a value of 0, and that is where the array starts
        int leftIndex = pageNumber - ToCPageCount - 1;
        int rightIndex = pageNumber - ToCPageCount;
        
        if (leftIndex < ShopInventory.Length)
        {
            LeftTitle.text = ShopInventory[leftIndex].Name;
            LeftDescription.text = ShopInventory[leftIndex].Description;
            LeftPreview.sprite = ShopInventory[leftIndex].PreviewImage;
            LeftCost.text = "Cost: \n" + ShopInventory[leftIndex].GoldCost.ToString() + " Gold";
        }
        else
        {
            LeftSpecificPage.SetActive(false);
        }
        if (rightIndex < ShopInventory.Length)
        {
            RightTitle.text = ShopInventory[rightIndex].Name;
            RightDescription.text = ShopInventory[rightIndex].Description;
            RightPreview.sprite = ShopInventory[rightIndex].PreviewImage;
            RightCost.text = "Cost: \n" + ShopInventory[rightIndex].GoldCost.ToString() + " Gold";
        }
        else
        {
            RightSpecificPage.SetActive(false);
        }
    }
    void LoadTableOfContents(int startingIndex)
    {
        LeftSpecificPage.SetActive(false);
        RightSpecificPage.SetActive(false);

        LeftTOCPage.SetActive(true);
        RightTOCPage.SetActive(true);


        for (int i = 0; i < TableOfContentsButtons.Length; i++)
        {
            int shopIndex = startingIndex + i;
            if (shopIndex < ShopInventory.Length)
            {
                TableOfContentsButtons[i].gameObject.SetActive(true);
                TableOfContentsButtons[i].GetComponentInChildren<TMP_Text>().text = ShopInventory[shopIndex].Name;

                TableOfContentsButtons[i].onClick.RemoveAllListeners();
                TableOfContentsButtons[i].onClick.AddListener(() => GoToPage(ToCPageCount + shopIndex + 1));
                //Here we would also set the button to load the appropriate page for that ingredient
            }
            else
            {
                TableOfContentsButtons[i].gameObject.SetActive(false);
                //Here we would also disable the button since there is no ingredient to show
            }
        }
    }

}
[Serializable]
public struct ShopEntry
{
    public GameObject SpawnedItem;
    public string Name;
    public string Description;
    public Sprite PreviewImage;
    public int GoldCost;
}


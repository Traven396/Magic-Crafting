using JetBrains.Annotations;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShopChapter_Ingredients : ShopChapter
{
    public List<IngredientPreview> IngredientPages = new();


    public List<IngredientShopItem> ShopInventory = new();

    int shopLengthPages => Mathf.CeilToInt(ShopInventory.Count / 4);

    

    protected override void LoadPage()
    {
        
    }

}

[Serializable]
public struct IngredientShopItem
{
    public GameObject SpawnedItem;
    public string Name;
    public string Description;
    public Sprite PreviewImage;
    public int GoldCost;
}

[Serializable]
public struct IngredientPreview
{
    public Image IngredientImage;
    public TMPro.TMP_Text Title;
    public TMPro.TMP_Text Description;
}
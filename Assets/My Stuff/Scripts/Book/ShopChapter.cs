using UnityEngine;

public class ShopChapter : MonoBehaviour
{
    protected int CurrentChapterPage { get; private set; } = 0;
    public void NextPage()
    {
        CurrentChapterPage++;
        LoadPage();
    }
    protected virtual void LoadPage()
    {

    }
    public void PreviousPage()
    {
        CurrentChapterPage--;
        LoadPage();
    }
}

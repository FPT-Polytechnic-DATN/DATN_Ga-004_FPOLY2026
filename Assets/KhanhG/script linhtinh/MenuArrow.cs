
using UnityEngine;
using UnityEngine.UI;

public class MenuArrow : MonoBehaviour
{
    public Image left;
    public Image right;

    public void SelectLeft()
    {
        left.color = Color.white;
        right.color = Color.gray;
    }

    public void SelectRight()
    {
        left.color = Color.gray;
        right.color = Color.white;
    }
}


using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private Image fillImage;

    private void Awake()
    {
        if (slider == null)
            slider = GetComponent<Slider>();

        slider.minValue = 1;
        slider.maxValue = 100;
        slider.wholeNumbers = true;
        slider.direction = Slider.Direction.LeftToRight;

        // Gán Fill cho Slider
        if (fillImage != null)
            slider.fillRect = fillImage.rectTransform;

        // Không sử dụng nút Handle
        slider.handleRect = null;
    }
}

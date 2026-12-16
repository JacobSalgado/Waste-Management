
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

public class WasteItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text wasteName;
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private Image wasteIcon;

    private ActiveWasteInstance wasteInstance;
    private Action<ActiveWasteInstance> onSelected;

    public ActiveWasteInstance WasteInstance => wasteInstance;

    public void Setup(ActiveWasteInstance waste, Action<ActiveWasteInstance> selectionCallback)
    {
        wasteInstance = waste;
        onSelected = selectionCallback;

        wasteName.text = wasteInstance.wasteData.wasteName;

        Sprite icon = wasteInstance.wasteData.wasteIcon;
        wasteIcon.sprite = icon;
        wasteIcon.preserveAspect = true; // keeps the icons from stretching
        wasteIcon.enabled = icon != null; 

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(SelectWaste);
    }

    private void SelectWaste()
    {
        onSelected?.Invoke(wasteInstance);
    }

    public void SetSelected(bool selected)
    {
        background.color = selected
            ? Color.green
            : Color.white;
    }
}

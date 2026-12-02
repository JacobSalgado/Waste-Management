using TMPro;
using UnityEngine;

public class DeliveryFeedbackUI : MonoBehaviour
{
    [Header("UI Text Components")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI factText;
    //[SerializeField] private Gradient colorGradient;

    [Header("References")]
    [SerializeField] private MapManager testing;

    [Header("Display Timer")]
    [SerializeField] private float displaySeconds = 4f; // how long the popup stays on the screen

    private CanvasGroup canvasGroup;
    private float hideTimer;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false; // so it doesn't block clicks on the map
        canvasGroup.alpha = 0f; // starts hidden
    }

    // listen for deliveries while this gameobject is active
    private void OnEnable()
    {
        TruckFleetManager.OnDelivery += Show;
    }
    private void OnDisable()
    {
        TruckFleetManager.OnDelivery -= Show;
    }

    private void Update()
    {
        if (hideTimer <= 0f) return;

        hideTimer -= Time.deltaTime;
        if (hideTimer <= 0f)
            canvasGroup.alpha = 0f;    // hide again
    }

    private void Show(WasteData waste, Facility facility, bool correct)
    {
        if (correct)
        {
            titleText.text = "Correct!";
            titleText.color = Color.green;
            factText.text = $"{waste.wasteName} belongs at the {facility.Data.displayName}.\n{waste.fact}";
        }
        else
        {
            Facility correctFacility = testing.FindFacilityFor(waste.wasteType);
            string facilityLocationName;
            if (correctFacility != null) // check if the facility is created already
                facilityLocationName = correctFacility.Data.displayName;
            else
                facilityLocationName = "another facility";

            titleText.text = "Wrong Facility!";
            titleText.color = Color.red;
            factText.text = $"{waste.wasteName} is {waste.wasteType} waste. It belongs at the {facilityLocationName}.\n{waste.fact}";
        }
        canvasGroup.alpha = 1f;     // show
        hideTimer = displaySeconds;     // restart countdown

    }
}

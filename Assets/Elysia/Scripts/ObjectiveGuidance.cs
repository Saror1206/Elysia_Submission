using TMPro;
using UnityEngine;

// Presentation only: the existing fragment triggers and PlayerEnergy own collection.
public sealed class ObjectiveGuidance : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform guardian;
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private NewMonoBehaviourScript[] fragments;
    [SerializeField] private RectTransform arrow;
    [SerializeField] private TMP_Text distanceText;

    private Transform target;
    private GameObject marker;
    private Material markerMaterial;
    private GuardianHealth guardianHealth;
    private int targetIndex = -1;
    private int displayedDistance = -1;
    private Camera mainCamera;

    public Transform CurrentTarget => target;

    private void Start()
    {
        mainCamera = Camera.main;
        guardianHealth = guardian ? guardian.GetComponent<GuardianHealth>() : null;
        SelectTarget();
    }

    private void LateUpdate()
    {
        if (!player || !energy || !arrow || !distanceText) return;

        // Destroyed fragments compare as null after their collection frame.
        if (!target || (energy.energy >= fragments.Length && target != guardian))
            SelectTarget();

        if (!target || (target == guardian && guardianHealth && guardianHealth.guardianHealth <= 0))
        {
            arrow.gameObject.SetActive(false);
            distanceText.gameObject.SetActive(false);
            if (marker) marker.SetActive(false);
            return;
        }

        arrow.gameObject.SetActive(true);
        distanceText.gameObject.SetActive(true);

        Vector3 direction = target.position - player.position;
        direction.y = 0f;
        int metres = Mathf.RoundToInt(direction.magnitude);
        if (metres != displayedDistance)
        {
            distanceText.text = target == guardian
                ? "Forest Guardian - " + metres + " m"
                : "Fragment " + (targetIndex + 1) + "/" + fragments.Length + " - " + metres + " m";
            displayedDistance = metres;
        }

        if (!mainCamera) mainCamera = Camera.main;
        if (mainCamera && direction.sqrMagnitude > 0.01f)
        {
            Vector3 forward = mainCamera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.01f)
            {
                float heading = Vector3.SignedAngle(forward, direction, Vector3.up);
                arrow.localRotation = Quaternion.Euler(0f, 0f, -heading);
            }
        }

        if (marker && target != guardian)
            marker.transform.position = target.position + Vector3.up * 2f;
    }

    private void SelectTarget()
    {
        target = null;
        targetIndex = -1;
        displayedDistance = -1;

        if (energy && fragments != null && energy.energy < fragments.Length)
        {
            for (int i = 0; i < fragments.Length; i++)
            {
                if (!fragments[i]) continue;
                target = fragments[i].transform;
                targetIndex = i;
                break;
            }
        }
        if (!target) target = guardian;

        if (target && target != guardian)
        {
            if (!marker) CreateMarker();
            marker.SetActive(true);
            marker.transform.position = target.position + Vector3.up * 2f;
        }
        else if (marker)
        {
            marker.SetActive(false);
        }
    }

    private void CreateMarker()
    {
        marker = new GameObject("Current Fragment Beacon");
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "Glowing beam";
        beam.transform.SetParent(marker.transform, false);
        beam.transform.localScale = new Vector3(0.055f, 1f, 0.055f);
        var collider = beam.GetComponent<Collider>();
        if (collider) Destroy(collider);

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        markerMaterial = new Material(shader);
        markerMaterial.color = new Color(0.35f, 1f, 0.8f);
        beam.GetComponent<Renderer>().sharedMaterial = markerMaterial;

        var glow = marker.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(0.35f, 1f, 0.8f);
        glow.intensity = 2f;
        glow.range = 7f;
        glow.shadows = LightShadows.None;
    }

    private void OnDestroy()
    {
        if (marker) Destroy(marker);
        if (markerMaterial) Destroy(markerMaterial);
    }
}

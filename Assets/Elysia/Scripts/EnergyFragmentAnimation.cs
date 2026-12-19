using UnityEngine;
using UnityEngine.UIElements;

public class NewMonoBehaviourScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private Vector3 startPosition;// Start is called before the first frame update
    private Vector3 startScale; //stores the original size along X, Y and Z.
    void Start()
    {
        startPosition = transform.position;
        startScale = transform.localScale;
    }

    // Update is called once per frame
    void Update()
    {
        // Rotation
        transform.Rotate(0f, 60f * Time.deltaTime, 0f);
        // Translation
        transform.position += new Vector3(0f, 1f * Time.deltaTime, 0f);
        float y = Mathf.Sin(Time.time) * 0.3f;
        transform.position = startPosition + new Vector3(0f, y, 0f);
        // Scaling
        float scale = 1f + Mathf.Sin(Time.time) * 0.15f; //scale oscillates between -0.15 and 0.15 (percentage of the original scale)
        transform.localScale = startScale * scale;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) // player has collided with the energy fragment
        {
            PlayerEnergy playerEnergy = other.GetComponent<PlayerEnergy>();

            if (playerEnergy != null)
            {
                playerEnergy.AddEnergy();
                Destroy(gameObject);
            }
        }
    }
}
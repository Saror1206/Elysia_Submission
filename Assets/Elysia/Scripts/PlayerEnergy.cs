using UnityEngine;
using TMPro;

public class PlayerEnergy : MonoBehaviour
{
    void Start()
    {
        energy = 0; // Initialize the player's energy to 0 at the start of the game
        UpdateEnergyUI();
    }
    public int energy = 0; // The player's current energy level
    public TextMeshProUGUI energyText; // Reference to the TextMeshProUGUI component that displays the energy level
    public TextMeshProUGUI objectiveText;// Reference to the TextMeshProUGUI component that displays the objective text

    [SerializeField] private AudioSource collectionAudio;
    [SerializeField] private AudioClip collectionChime;

    public void AddEnergy()
    {
        energy++; // Increase the player's energy by 1
        UpdateEnergyUI();
        // The source belongs to the player, so the chime continues after the fragment is destroyed.
        if (Application.isPlaying && collectionAudio && collectionChime)
            collectionAudio.PlayOneShot(collectionChime);
        if (energy >= 5) // Check if the player has collected enough energy fragments
        {
            objectiveText.text = "Objective: Defeat the Guardian!"; // Update the objective text to indicate that the player can now defeat the guardian
        }


    }
    void UpdateEnergyUI() // Update the energy display in the UI
    {
        energyText.text = "Energy: " + energy + " / 5";
    }
}

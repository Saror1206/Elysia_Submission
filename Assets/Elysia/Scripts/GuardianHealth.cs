using UnityEngine;
using UnityEngine.UI;

public class GuardianHealth : MonoBehaviour
{
    public int guardianHealth = 200; // The guardian's current health
    public Slider healthBar;
    public int requiredEnergy = 5;// The amount of energy required to defeat the guardian
    public PlayerEnergy playerEnergy;// Reference to the PlayerEnergy script to access the player's energy level
    public GameObject victoryPanel;// Reference to the victory panel GameObject to display when the guardian is defeated

    public void TakeDamage(int damage)
    {
        if(guardianHealth <= 0) // Check if the guardian is already dead
        {
            return; // Exit the method if the guardian is dead
        }
        // Check if the player has collected enough energy.
        if (playerEnergy == null || playerEnergy.energy < requiredEnergy)
        {
            Debug.Log("Collect more energy fragments!");
            return;
        }

        guardianHealth -= damage;// Decrease the guardian's health by the damage amount
        guardianHealth = Mathf.Max(0, guardianHealth);// Ensure that the guardian's health does not go below 0
        UpdateHealthUI(); // Update the health bar UI to reflect the new health value
        if (guardianHealth > 0) GetComponent<GuardianAI>()?.PlayHit();

        if (guardianHealth <= 0)// Check if the guardian has died after taking damage
        {
            Die(); // Call the Die method to handle guardian death
        }
    }
    void Die()
    {
        Debug.Log("Guardian has died");// Log a message to the console indicating that the guardian has die

        healthBar.gameObject.SetActive(false);// Hide the health bar UI when the guardian dies
        
        victoryPanel.SetActive(true);// Show the victory panel when the guardian is defeated
        Time.timeScale = 0f;// Pause the game when the guardian is defeated
        Cursor.lockState = CursorLockMode.None;// Unlock the cursor when the guardian is defeated
        Cursor.visible = true;// Make the cursor visible when the guardian is defeated
        GetComponent<GuardianAI>()?.PlayDeath(); // Keep the model visible for its death pose.
        var collider = GetComponent<Collider>();
        if (collider) collider.enabled = false;

    }


    void Start()
    {
        victoryPanel.SetActive(false);
        healthBar.maxValue = 200; // Set the maximum value of the health bar to 200
        UpdateHealthUI();
    }
    void UpdateHealthUI()// Update the health bar UI to reflect the guardian's current health
    {
        healthBar.value = guardianHealth;
    }


}

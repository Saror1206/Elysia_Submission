using UnityEngine; //	General Unity functionality
using UnityEngine.InputSystem; //	Keyboard input for testing
using UnityEngine.UI;//Sliders, images and buttons
using UnityEngine.SceneManagement;//Scene management for reloading the scene

public class PlayerHealth : MonoBehaviour
{
    public int Health = 100; // The player's current health
    public Slider healthBar; // The UI slider representing the player's health
    public GameObject gameOverPanel;// The UI panel that appears when the player dies
    public void TakeDamage(int damage)
    {
        
        if (Health <= 0) // First If prevent an already dead player from receiving damage
        {
            return; // If health is 0 or less, exit the method
        }
        Health -= damage; // Decrease the player's health by the damage amount
        Health = Mathf.Max(0, Health); // Ensure health doesn't go below 0
        UpdateHealthUI();// Update the health bar UI to reflect the new health value

        if (Health <= 0)// Second If checks if the player has died after taking damage
        {
            Die(); // Call the Die method to handle player death
        }
    }
    void Die()
    {
        Debug.Log("Player has died");// Log a message to the console indicating that the player has died
        gameOverPanel.SetActive(true);// Activate the game over panel to show the player that they have died
        Time.timeScale = 0f;// Pause the game here
        Cursor.lockState = CursorLockMode.None;// Unlock the cursor
        Cursor.visible = true;// Make the cursor visible

    }

    void Start()
    {
       Time.timeScale = 1f;
       Cursor.lockState = CursorLockMode.Locked;
       Cursor.visible = false;
       healthBar.maxValue = 100; // Set the maximum value of the health bar to 100

        UpdateHealthUI();
        gameOverPanel.SetActive(false);// Ensure the game over panel is hidden at the start of the game
    }
    void UpdateHealthUI()
    {
        healthBar.value = Health;

    }
    public void Retry()
    {
        Time.timeScale = 1f;// Resume the game time scale to normal
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene("EnchantedForest");// Reload the scene named "EnchantedForest"
    }

}
    


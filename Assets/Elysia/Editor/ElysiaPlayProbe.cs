using System;
using System.Reflection;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

// Headless Play Mode smoke test. Run with -executeMethod ElysiaPlayProbe.Start (without -quit).
[InitializeOnLoad]
public static class ElysiaPlayProbe
{
    const string PendingKey = "ElysiaPlayProbePending";
    static bool begun;
    static int stage, fragmentIndex;
    static bool pickupEntered;
    static double stageSince;
    static GameObject player, guardian;
    static StarterAssetsInputs input;
    static CharacterController character;
    static ThirdPersonController movement;
    static ElysiaPlayerVisual visual;
    static PlayerHealth playerHealth;
    static PlayerEnergy energy;
    static NewMonoBehaviourScript[] fragments;
    static Vector3 startPosition;
    static float walkDistance, yaw, guardianZ;
    static int healthBeforeAttack;

    static ElysiaPlayProbe()
    {
        EditorApplication.playModeStateChanged += Changed;
        EditorApplication.delayCall += () => { if (EditorPrefs.GetBool(PendingKey) && EditorApplication.isPlaying) Begin(); };
    }

    public static void Start()
    {
        EditorSceneManager.OpenScene("Assets/Elysia/Scenes/EnchantedForest.unity");
        EditorPrefs.SetBool(PendingKey, true);
        EditorApplication.isPlaying = true;
    }

    static void Changed(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode && EditorPrefs.GetBool(PendingKey)) Begin();
    }

    static void Begin()
    {
        if (begun) return;
        begun = true;
        stage = 0;
        stageSince = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        Debug.Log("PLAYTEST entered Play Mode");
    }

    static void Tick()
    {
        try { Step(); }
        catch (Exception exception) { Finish(false, exception.ToString()); }
    }

    static void Step()
    {
        if (EditorApplication.timeSinceStartup - stageSince < (stage == 0 ? 1.0 : stage == 1 || stage == 2 ? 1.1 : stage == 6 ? .2 : stage == 7 ? 1.3 : stage == 8 ? .5 : .4)) return;
        switch (stage)
        {
            case 0:
                player = GameObject.Find("PlayerArmature");
                guardian = GameObject.Find("Guardian");
                input = player.GetComponent<StarterAssetsInputs>();
                character = player.GetComponent<CharacterController>();
                movement = player.GetComponent<ThirdPersonController>();
                visual = player.GetComponentInChildren<ElysiaPlayerVisual>();
                playerHealth = player.GetComponent<PlayerHealth>();
                energy = player.GetComponent<PlayerEnergy>();
                fragments = UnityEngine.Object.FindObjectsByType<NewMonoBehaviourScript>(FindObjectsSortMode.None);
                Check(Time.timeScale == 1 && player.GetComponent<PlayerInput>().currentActionMap != null, "game time and Player input map");
                Check(Camera.allCamerasCount == 1 && !GameObject.Find("Sara Arena").transform.Find("Guardian_Hero").gameObject.activeSelf, "one camera and hidden placeholder");
                Check(visual && visual.GetComponent<Animator>().isHuman && visual.GetComponent<Animator>().runtimeAnimatorController, "Assassin Girl animator");
                Check(guardian.GetComponentInChildren<Animator>().GetCurrentAnimatorClipInfo(0).Length > 0, "Rock Golem animation playing");
                Check(fragments.Length == 5, "five live fragments");
                guardianZ = guardian.transform.position.z;
                startPosition = player.transform.position;
                input.MoveInput(Vector2.up);
                Next();
                break;
            case 1:
                walkDistance = Vector3.Distance(startPosition, player.transform.position);
                Check(walkDistance > .6f, "WASD movement simulation distance=" + walkDistance);
                Check(character.isGrounded && Mathf.Abs(player.transform.position.y - .1f) < .25f, "player grounded on arena");
                Check(visual.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk"), "Assassin walk animation");
                startPosition = player.transform.position;
                input.SprintInput(true);
                Next();
                break;
            case 2:
                float sprintDistance = Vector3.Distance(startPosition, player.transform.position);
                Check(sprintDistance > walkDistance * 1.25f, "sprint speed distance=" + sprintDistance);
                Check(visual.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Run"), "Assassin run animation");
                input.MoveInput(Vector2.zero);
                input.SprintInput(false);
                yaw = movement.CinemachineCameraTarget.transform.eulerAngles.y;
                input.LookInput(new Vector2(20, 0));
                Next();
                break;
            case 3:
                Check(Mathf.Abs(Mathf.DeltaAngle(yaw, movement.CinemachineCameraTarget.transform.eulerAngles.y)) > 1, "mouse look simulation");
                input.LookInput(Vector2.zero);
                startPosition = player.transform.position;
                input.JumpInput(true);
                Next();
                break;
            case 4:
                Check(player.transform.position.y > startPosition.y + .15f, "jump simulation");
                Check(visual.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Jump"), "Assassin jump animation");
                input.JumpInput(false);
                Next();
                break;
            case 5:
                visual.PlayAttack();
                Check(guardian.transform.position.z < guardianZ - .2f, "Guardian chase");
                Teleport(new Vector3(guardian.transform.position.x, .1f, guardian.transform.position.z - 6));
                Next();
                break;
            case 6:
                Check(visual.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Attack"), "Assassin unarmed attack animation");
                Teleport(new Vector3(guardian.transform.position.x, .1f, guardian.transform.position.z - 1.2f));
                healthBeforeAttack = playerHealth.Health;
                Next();
                break;
            case 7:
                Check(playerHealth.Health < healthBeforeAttack, "Guardian attack and player damage");
                guardian.GetComponent<GuardianAI>().enabled = false;
                movement.enabled = false; // The test teleports; avoid treating teleport velocity as player input.
                fragmentIndex = 0;
                pickupEntered = false;
                PlaceOutsideFragment(fragments[0]);
                Next();
                break;
            case 8:
                if (!pickupEntered)
                {
                    character.Move(Vector3.right * 2f);
                    pickupEntered = true;
                    stageSince = EditorApplication.timeSinceStartup;
                    return;
                }
                Check(energy.energy >= fragmentIndex + 1, "physical fragment collection " + (fragmentIndex + 1));
                fragmentIndex++;
                if (fragmentIndex < fragments.Length)
                {
                    pickupEntered = false;
                    PlaceOutsideFragment(fragments[fragmentIndex]);
                }
                else
                {
                    Check(energy.energy == 5, "all five fragments collected");
                    Teleport(new Vector3(guardian.transform.position.x, .1f, guardian.transform.position.z - 1.2f));
                    var attack = typeof(PlayerCombat).GetMethod("Attack", BindingFlags.NonPublic | BindingFlags.Instance);
                    for (int i=0;i<10;i++) attack.Invoke(player.GetComponent<PlayerCombat>(), null);
                    Check(guardian.GetComponent<GuardianHealth>().guardianHealth == 0 && guardian.GetComponent<GuardianHealth>().victoryPanel.activeSelf, "combat and victory");
                    playerHealth.Retry();
                    Next();
                }
                break;
            case 9:
                player = GameObject.Find("PlayerArmature");
                Check(Time.timeScale == 1 && player.GetComponent<PlayerEnergy>().energy == 0, "victory retry reset");
                player.GetComponent<PlayerHealth>().TakeDamage(1000);
                Check(player.GetComponent<PlayerHealth>().gameOverPanel.activeSelf && Time.timeScale == 0, "game over");
                player.GetComponent<PlayerHealth>().Retry();
                Next();
                break;
            case 10:
                Check(Time.timeScale == 1 && GameObject.Find("PlayerArmature").GetComponent<PlayerHealth>().Health == 100, "game over retry reset");
                Finish(true, "movement, sprint, look, jump, Assassin animation, Guardian chase/attack, physical collection, combat, victory, game over, retry");
                break;
        }
    }

    static void Teleport(Vector3 position)
    {
        character.enabled = false;
        player.transform.position = position + Vector3.left * 2f;
        character.enabled = true;
        Physics.SyncTransforms();
        // CharacterController.Move generates the contact used by trigger pickups.
        character.Move(Vector3.right * 2f);
    }

    static void PlaceOutsideFragment(NewMonoBehaviourScript fragment)
    {
        character.enabled = false;
        player.transform.position = new Vector3(fragment.transform.position.x - 2f, .1f, fragment.transform.position.z);
        character.enabled = true;
        Physics.SyncTransforms();
        stageSince = EditorApplication.timeSinceStartup;
    }

    static void Next() { stage++; stageSince = EditorApplication.timeSinceStartup; }

    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception("PLAYTEST FAIL " + label);
        Debug.Log("PLAYTEST PASS " + label);
    }

    static void Finish(bool success, string result)
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= Changed;
        EditorPrefs.DeleteKey(PendingKey);
        Debug.Log((success ? "PLAYTEST COMPLETE " : "PLAYTEST FAILED ") + result);
        EditorApplication.Exit(success ? 0 : 1);
    }
}

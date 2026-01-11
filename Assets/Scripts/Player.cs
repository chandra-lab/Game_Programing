using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AI;
using UnityEngine.EventSystems;

public class Player : MonoBehaviour
{
    private enum Mode
    {
        Build,
        Play
    }

    private Mode mode = Mode.Build;

    // =======================
    // References
    // =======================
    [Header("References")]
    [Tooltip("Reference to this object's transform (optional, will default to transform if left empty).")]
    public Transform trans;

    [Header("X Bounds")]
    public float minimumX = -70;
    public float maximumX = 70;

    [Header("Z Bounds")]
    public float minimumZ = -70;
    public float maximumZ = 70;

    [Header("Arrow Keys")]
    [Tooltip("Movement speed in units per second.")]
    public float arrowKeySpeed = 15;

    [Header("Mouse Drag")]
    [Tooltip("Multiplier for mouse drag movement sensitivity.")]
    public float mouseDragSensitivity = .3f;

    [Header("Movement Smoothing")]
    [Tooltip("Higher values make movement snappier, lower values make movement smoother.")]
    public float movementSmoothing = 5f;

    private Vector3 targetPosition;

    [Header("Scrolling")]
    [Tooltip("Amount of Y distance the camera moves per mouse scroll increment.")]
    public float scrollSensitivity = 1.6f;

    // =======================
    // Build Mode
    // =======================
    [Header("Build Mode")]
    [Tooltip("Current gold for the player. Set this to however much gold the player should start with.")]
    public int gold = 50;
    private int goldLastFrame;

    public TMP_Text currentLivesText;

    private int livesLastFrame;

    [Tooltip("Layer mask for highlighter raycasting. Should include the layer of the stage.")]
    public LayerMask stageLayerMask;

    [Tooltip("Reference to the Transform of the Highlighter GameObject.")]
    public Transform highlighter;

    [Tooltip("Reference to the Tower Selling Panel.")]
    public RectTransform towerSellingPanel;

    [Tooltip("Reference to the Text component of the Refund Text in the Tower Selling Panel.")]
    public TMP_Text sellRefundText;

    [Tooltip("Reference to the Text component of the current gold text in the bottom-left corner of the UI.")]
    public TMP_Text currentGoldText;

    [Tooltip("The color to apply to the selected build button.")]
    public Color selectedBuildButtonColor = new Color(.2f, .8f, .2f);

    private Image selectedBuildButtonImage = null;

    // Mouse position at last frame.
    private Vector3 lastMousePosition;

    // Position of the cursor on stage at last frame.
    private Vector3 stageCursorPosition;

    // Whether the cursor is pointing at the stage or not:
    private bool cursorIsOverStage = false;

    // Tower to build next when the stage is clicked:
    private Tower towerPrefabToBuild = null;

    // Currently selected Tower instance, if any.
    private Tower selectedTower = null;

    // Position -> Tower map
    private Dictionary<Vector3, Tower> towers = new Dictionary<Vector3, Tower>();

    [Tooltip("Transform where enemies spawn.")]
    public Transform spawnPoint;

    [Tooltip("Transform where enemies leak to.")]
    public Transform leakPoint;

    // =======================
    // Play Mode / Enemies
    // =======================
    [Header("Play Mode")]
    [Tooltip("Reference to the Build Button Panel to deactivate it when play mode starts.")]
    public GameObject buildButtonPanel;

    [Tooltip("Reference to the Game Lost Panel.")]
    public GameObject gameLostPanel;

    [Tooltip("Reference to the Text component for the info text in the Game Lost Panel.")]
    public TextMeshProUGUI gameLostPanelInfoText;

    [Tooltip("Reference to the Play Button GameObject to deactivate it in play mode.")]
    public GameObject playButton;

    [Tooltip("Reference to the Enemy Holder Transform.")]
    public Transform enemyHolder;

    [Tooltip("Reference to the ground enemy prefab.")]
    public Enemy groundEnemyPrefab;

    [Tooltip("Reference to the flying enemy prefab.")]
    public Enemy flyingEnemyPrefab;

    [Tooltip("Time in seconds between each enemy spawning.")]
    public float enemySpawnRate = .35f;

    [Tooltip("Determines how often flying enemy levels occur. For example if this is set to 4, every 4th level is a flying level.")]
    public int flyingLevelInterval = 2;

    [Tooltip("Number of enemies spawned each level.")]
    public int enemiesPerLevel = 15;

    [Tooltip("Gold given to the player at the end of each level.")]
    public int goldRewardPerLevel = 12;

    // The current level.
    public static int level = 1;

    // Number of enemies spawned so far for this level.
    private int enemiesSpawnedThisLevel = 0;

    // Player's number of remaining lives; once it hits 0, the game is over:
    public static int remainingLives = 10;

    [Tooltip("Reference to the play button lock panel GameObject.")]
    public GameObject playButtonLockPanel;

    // =======================
    // Movement Methods
    // =======================

    void ArrowKeyMovement()
    {
        // If up arrow is held,
        if (Input.GetKey(KeyCode.UpArrow))
        {
            targetPosition.z += arrowKeySpeed * Time.deltaTime;
        }
        // Otherwise, if down arrow is held,
        else if (Input.GetKey(KeyCode.DownArrow))
        {
            targetPosition.z -= arrowKeySpeed * Time.deltaTime;
        }

        // If right arrow is held,
        if (Input.GetKey(KeyCode.RightArrow))
        {
            targetPosition.x += arrowKeySpeed * Time.deltaTime;
        }
        // Otherwise, if left arrow is held,
        else if (Input.GetKey(KeyCode.LeftArrow))
        {
            targetPosition.x -= arrowKeySpeed * Time.deltaTime;
        }

        // Clamp target position within bounds:
        targetPosition.x = Mathf.Clamp(targetPosition.x, minimumX, maximumX);
        targetPosition.z = Mathf.Clamp(targetPosition.z, minimumZ, maximumZ);
    }

    void Zooming()
    {
        // Get scroll input:
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        // If scroll is not zero,
        if (scroll != 0)
        {
            // Adjust target Y position:
            targetPosition.y -= scroll * scrollSensitivity;

            // Clamp Y within bounds:
            targetPosition.y = Mathf.Clamp(targetPosition.y, 10, 80);
        }
    }

    void MoveTowardsTarget()
    {
        // Smoothly move towards targetPosition:
        trans.position = Vector3.Lerp(
            trans.position,
            targetPosition,
            Time.deltaTime * movementSmoothing
        );
    }

    // =======================
    // Build Mode Methods
    // =======================

    void PositionHighlighter()
    {
    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
    RaycastHit hit;

    if (Physics.Raycast(ray, out hit, 1000, stageLayerMask))
    {
        cursorIsOverStage = true;
        stageCursorPosition = hit.point;

        // Snap to 1-unit grid:
        stageCursorPosition.x = Mathf.Round(stageCursorPosition.x);
        stageCursorPosition.z = Mathf.Round(stageCursorPosition.z);

        // Use a fixed ground height (adjust if your stage is higher than 0):
        float groundY = 0.2f;

        Vector3 highlightPos = new Vector3(
            stageCursorPosition.x,
            groundY,
            stageCursorPosition.z
        );

        highlighter.position = highlightPos;
        highlighter.gameObject.SetActive(true);
    }
    else
    {
        cursorIsOverStage = false;
        highlighter.gameObject.SetActive(false);
    }
    }


    void PositionSellPanel()
    {
        if (selectedTower != null)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(selectedTower.transform.position);
            towerSellingPanel.position = screenPos;
            towerSellingPanel.gameObject.SetActive(true);
        }
        else
        {
            towerSellingPanel.gameObject.SetActive(false);
        }
    }

    void MouseDragMovement()
    {
    // Don't drag camera when mouse is over UI
    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        return;

    if (Input.GetMouseButtonDown(0))
    {
        lastMousePosition = Input.mousePosition;
    }
    else if (Input.GetMouseButton(0))
    {
        Vector3 mouseDelta = Input.mousePosition - lastMousePosition;

        targetPosition.x -= mouseDelta.x * mouseDragSensitivity * Time.deltaTime;
        targetPosition.z -= mouseDelta.y * mouseDragSensitivity * Time.deltaTime;

        targetPosition.x = Mathf.Clamp(targetPosition.x, minimumX, maximumX);
        targetPosition.z = Mathf.Clamp(targetPosition.z, minimumZ, maximumZ);

        lastMousePosition = Input.mousePosition;
    }
    }


    void UpdateCurrentGold()
    {
        if (gold != goldLastFrame)
            currentGoldText.text = "Gold: " + gold;

        goldLastFrame = gold;
    }

    void UpdateCurrentLives()
    {
    if (remainingLives != livesLastFrame)
        currentLivesText.text = "Lives: " + remainingLives;

    livesLastFrame = remainingLives;
    }

    void BuildModeLogic()
    {
        PositionHighlighter();
        PositionSellPanel();
        // UpdateCurrentGold();
        // UpdateCurrentLives();
        
        if (cursorIsOverStage && Input.GetMouseButtonDown(0) &&
         !(EventSystem.current != null && 
            EventSystem.current.IsPointerOverGameObject()))
            OnStageClicked();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            DeselectTower();
            DeselectBuildButton();
        }
    }

    public void OnBuildButtonClicked(Tower associatedTower)
    {
        towerPrefabToBuild = associatedTower;
        DeselectTower();
    }

    public void SetSelectedBuildButton(Image clickedButtonImage)
    {
        selectedBuildButtonImage = clickedButtonImage;
        clickedButtonImage.color = selectedBuildButtonColor;
    }

    void BuildTower(Tower prefab, Vector3 position)
    {
        towers[position] = Instantiate<Tower>(prefab, position, Quaternion.identity);

        gold -= towerPrefabToBuild.goldCost;

        UpdateEnemyPath();
    }

    void SellTower(Tower tower)
    {
        DeselectTower();

        gold += Mathf.CeilToInt(tower.goldCost * tower.refundFactor);

        towers.Remove(tower.transform.position);

        Destroy(tower.gameObject);

        UpdateEnemyPath();
    }

    public void OnSellTowerButtonClicked()
    {
        if (selectedTower != null)
            SellTower(selectedTower);
    }

    void OnStageClicked()
    {
    bool tileHasTower = towers.ContainsKey(highlighter.position);

    // If we clicked a tower, select it (even if we're in build mode)
    if (tileHasTower)
    {
        selectedTower = towers[highlighter.position];
        sellRefundText.text =
            "Sell for " + Mathf.CeilToInt(selectedTower.goldCost * selectedTower.refundFactor) + " gold";
        towerSellingPanel.gameObject.SetActive(true);

        // optional: stop building when selecting
        DeselectBuildButton();
        return;
    }

    // Otherwise, try building on empty tile
    if (towerPrefabToBuild != null && gold >= towerPrefabToBuild.goldCost)
    {
        BuildTower(towerPrefabToBuild, highlighter.position);
    }
    else
    {
        DeselectTower();
    }
    }


    public void DeselectTower()
    {
        selectedTower = null;
        towerSellingPanel.gameObject.SetActive(false);
    }

    void DeselectBuildButton()
    {
        towerPrefabToBuild = null;

        if (selectedBuildButtonImage != null)
        {
            selectedBuildButtonImage.color = Color.white;
            selectedBuildButtonImage = null;
        }
    }

    // =======================
    // NavMesh / Enemy Path
    // =======================

    void UpdateEnemyPath()
    {
        // Slight delay so towers can settle, colliders update, etc.
        Invoke("PerformPathfinding", .1f);
    }

    void PerformPathfinding()
    {
        if (GroundEnemy.path == null)
        {
            GroundEnemy.path = new NavMeshPath();
        }

        // Pathfind from spawn point to leak point, storing the result in GroundEnemy.path:
        NavMesh.CalculatePath(
            spawnPoint.position,
            leakPoint.position,
            NavMesh.AllAreas,
            GroundEnemy.path
        );

        if (GroundEnemy.path.status == NavMeshPathStatus.PathComplete)
        {
            // If the path was successfully found, make sure the lock panel is inactive:
            playButtonLockPanel.SetActive(false);
        }
        else // If the path is blocked,
        {
            // Activate the lock panel:
            playButtonLockPanel.SetActive(true);
        }
    }

    // =======================
    // Play Mode / Spawning
    // =======================

    public void StartLevel()
    {
        // Switch to play mode:
        GoToPlayMode();

        // Repeatedly invoke SpawnEnemy:
        InvokeRepeating("SpawnEnemy", .5f, enemySpawnRate);
    }

    void GoToPlayMode()
    {
        mode = Mode.Play;

        // Deactivate build button panel and play button:
        buildButtonPanel.SetActive(false);
        playButton.SetActive(false);

        // Deactivate highlighter:
        highlighter.gameObject.SetActive(false);
    }

    void GoToBuildMode()
    {
        mode = Mode.Build;

        // Activate build button panel and play button:
        buildButtonPanel.SetActive(true);
        playButton.SetActive(true);

        // Reset enemies spawned:
        enemiesSpawnedThisLevel = 0;

        // Increase level & reward gold:
        level += 1;
        gold += goldRewardPerLevel;
    }

    void SpawnEnemy()
    {
        Enemy enemy = null;

        // If this is a flying level
        if (level % flyingLevelInterval == 0)
        {
            enemy = Instantiate(
                flyingEnemyPrefab,
                spawnPoint.position + (Vector3.up * 18),
                Quaternion.LookRotation(Vector3.back)
            );
        }
        else // If it's a ground level
        {
            enemy = Instantiate(
                groundEnemyPrefab,
                spawnPoint.position,
                Quaternion.LookRotation(Vector3.back)
            );
        }

        // Parent enemy to the enemy holder:
        enemy.trans.SetParent(enemyHolder);

        // Count that we spawned the enemy:
        enemiesSpawnedThisLevel += 1;

        // Stop invoking if we've spawned all enemies:
        if (enemiesSpawnedThisLevel >= enemiesPerLevel)
        {
            CancelInvoke("SpawnEnemy");
        }
    }

    public void PlayModeLogic()
    {
        if (remainingLives <= 0)
        {
        gameLostPanelInfoText.text =
            "You had " + remainingLives +
            " lives by the end and made it to level " + level + ".";

        gameLostPanel.SetActive(true);
        CancelInvoke("SpawnEnemy");   // stop spawning
        mode = Mode.Play;             // optional
        return;
        }
        // If no enemies are left and all enemies have already spawned
        if (enemyHolder.childCount == 0 && enemiesSpawnedThisLevel >= enemiesPerLevel)
        {
            // Return to build mode if we haven't lost yet:
            if (remainingLives > 0)
            {
                GoToBuildMode();
            }
            else
            {
                // Update game lost panel text with information:
                gameLostPanelInfoText.text =
                    "You had " + remainingLives +
                    " lives by the end and made it to level " + level + ".";

                // Activate the game lost panel:
                gameLostPanel.SetActive(true);
            }
        }
    }

    // =======================
    // Unity Lifecycle
    // =======================

    void Start()
    {
        if (trans == null)
            trans = transform;

        targetPosition = trans.position;

        // Ensure the static path exists:
        GroundEnemy.path = new NavMeshPath();

        // Calculate initial path:
        UpdateEnemyPath();

        // Make sure gold UI starts correct:
        UpdateCurrentGold();
        UpdateCurrentLives();
    }

    void Update()
    {
        // Movement
        ArrowKeyMovement();
        MouseDragMovement();
        Zooming();
        MoveTowardsTarget();

        UpdateCurrentGold();
        UpdateCurrentLives();

        // Run build or play mode logic:
        if (mode == Mode.Build)
            BuildModeLogic();
        else
            PlayModeLogic();
    }
}


using System.Collections;
using TMPro;
using UnityEngine;

public partial class GameManager : MonoBehaviour
{
    public GameObject platformContainer;
    public GameObject platformPrefab;
    public Transform player;
    public GameObject coinPrefab;
    public GameObject coinContainer;

    public float heightChunkDifference;

    [SerializeField] private GameObject[] sandboxPlatforms;
    [SerializeField] private GameObject crayonPlatform;
    [SerializeField] private GameObject pianoPlatform;
    [Header("Creator encounters")]
    [SerializeField] private Sprite[] creatorSprites;
    [SerializeField] private RuntimeAnimatorController combiiAnimation;
    [SerializeField] private RuntimeAnimatorController isbhAnimation;
    [SerializeField] private Texture2D sammyFrames;
    private int creatorIndex = -1, creatorPlatformIndex = -1;
    private bool sandbox;
    private int currentChunk = 0;
    private const int platformsPerChunk = 10;

    public GameOver gameOverController;

    [Header("Victory")]
    [SerializeField] private VictoryUI victoryUI;

    public bool isGameOver;
    public int coins;
    private int runCoins;

    public float timeBetweenEvents = 10f;

    [Header("Run generation")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int seed;
    public int Seed => seed;

    [Header("Alertas")]
    [SerializeField] private CanvasGroup warningPanel;
    [SerializeField] private string earthquakeAlert = "WARNING: EARTHQUAKE";
    [SerializeField] private string mirrorAlert = "WARNING: MIRROR - A/D REVERSED";
    [SerializeField] private string laserAlert = "WARNING: LASERS";
    [SerializeField] private string frostAlert = "WARNING: FROST";
    [SerializeField] private string gripAlert = "WARNING: GRIP";

    [Header("The Pit Events")]
    [SerializeField] private EventData[] pitEvents;

    [Header("Story Mode")]
    [SerializeField] private GameObject finalPlatformPrefab;
    private WorldData selectedWorld;
    private LevelData selectedLevel;
    private bool isStoryMode;
    private GameObject finalPlatform;
    private bool finalPlatformSpawned;
    private bool storyTargetReached;
    private float storyTimeRemaining;
    private TMP_Text storyTimerText;

    private PlayerController playerController;
    private CameraMovement cameraMovement;
    private Rigidbody2D playerBody;
    private float nextEvent;
    private System.Random platformRandom;
    private System.Random eventRandom;
    private TMP_Text warningText;
    private bool voltyCoinBonus;
    private bool marineeEquipped;
    private bool lokiEquipped;
    [SerializeField] private Sprite candyPad;
    [SerializeField] private Sprite winnerPad;
    private bool skyEquipped, candyEquipped, galaxyEquipped;
    private bool goldyEquipped;
    private bool moneyBagEquipped;
    private System.Random marineeRandom;
    private System.Random goldyCoinRandom;
    private System.Random specialPlatformRandom;
    private bool crayonEquipped;
    [SerializeField] private RuntimeAnimatorController pufferFishAnimator;
    private float previousPlatformX;
    private bool hasPreviousPlatform;

    public EnemySpawner enemySpawner;
    private string pitRunMarble;
    private string[] pitRunCharms;
    public int PitMeters => Mathf.FloorToInt(Mathf.Max(0f, highestAltitude - startingAltitude));

    void Start()
    {
        sandbox = gameObject.scene.name == SandboxSession.Run;
        if (sandbox) timeBetweenEvents = SandboxSession.Interval;
        if (useRandomSeed) seed = System.Guid.NewGuid().GetHashCode();
        ConfigureEnemySpawner();
        platformRandom = new System.Random(unchecked(seed ^ 0x51A73E2D));
        eventRandom = new System.Random(unchecked(seed ^ 0x2B19C4F7));
        playerController = player.GetComponent<PlayerController>();
        pitRunMarble = PitLeaderboardData.SelectedMarble();
        pitRunCharms = PitLeaderboardData.CaptureRunCharms();
        voltyCoinBonus = StoreProgress.Equipment(StoreProgress.SelectedCharacter, StoreProgress.Bluey) ==
                         StoreProgress.Volty && StoreProgress.IsOwned(StoreProgress.Volty);
        marineeEquipped = StoreProgress.Equipment(StoreProgress.SelectedCharacter, StoreProgress.Bluey) ==
                          StoreProgress.Marinee && StoreProgress.IsOwned(StoreProgress.Marinee);
        string marble = StoreProgress.Equipment(StoreProgress.SelectedCharacter, StoreProgress.Bluey);
        if (!StoreProgress.IsOwned(marble)) marble = StoreProgress.Bluey;
        skyEquipped = marble == StoreProgress.Sky;
        candyEquipped = marble == StoreProgress.Candy;
        galaxyEquipped = marble == StoreProgress.Galaxy;
        crayonEquipped = marble == StoreProgress.Loki;
        lokiEquipped = skyEquipped || marble == StoreProgress.Loki;
        goldyEquipped = galaxyEquipped || marble == StoreProgress.Goldy;
        moneyBagEquipped = StoreProgress.IsEquipped(StoreProgress.MoneyBag);
        marineeRandom = new System.Random(unchecked(seed ^ 0x3419A2));
        goldyCoinRandom = new System.Random(unchecked(seed ^ 0x674F1D));
        specialPlatformRandom = new System.Random(unchecked(seed ^ 0x7C4B0A11));
        playerBody = player.GetComponent<Rigidbody2D>();
        cameraMovement = Camera.main.GetComponent<CameraMovement>();
        cameraMovement.GenerateStars(seed);
        cameraMovement.GeneratePlanets(seed);
        warningText = warningPanel.GetComponentInChildren<TMP_Text>();
        warningPanel.alpha = 0f;
        if(victoryUI != null) victoryUI.gameObject.SetActive(false);
        gameObject.AddComponent<RunGuide>().Initialize(playerController, warningPanel);
        InitializeAltitudeMilestones();
        PlanCreatorEncounter();
        if (isStoryMode) InitializeStoryTimer();
        GenerateChunk(currentChunk * platformsPerChunk);
        currentChunk++;
    }

    void Update()
    {
        if (isGameOver)
            return;

        UpdateAltitudeMilestones();

        if (isStoryMode && playerController.ControlsReady && playerController.alreadyJumped)
        {
            storyTimeRemaining = Mathf.Max(0f, storyTimeRemaining - Time.deltaTime);
            UpdateStoryTimer();
            if (storyTimeRemaining <= 0f)
            {
                CompleteStoryLevel();
                return;
            }
        }

        if(finalPlatformSpawned) return;

        if (nextEvent == 0f)
        {
            if (playerController.ControlsReady && playerController.alreadyJumped)
                ScheduleNextEvent();
        }
        else if (Time.time >= nextEvent)
        {
            nextEvent = float.PositiveInfinity;
            string eventID = GetRandomEventID();

            if (!string.IsNullOrEmpty(eventID))
            {
                StartCoroutine(RunEvent(eventID));
            }
            else
            {
                nextEvent = Time.time + Mathf.Max(1f, timeBetweenEvents);
            }
        }

        float nextChunkTrigger = PlatformHeight(currentChunk * platformsPerChunk - 4);

        if (player.position.y >= nextChunkTrigger)
        {
            GenerateChunk(currentChunk * platformsPerChunk);
            currentChunk++;
        }
    }

    private void ScheduleNextEvent()
    {
        if (sandbox) { nextEvent = Time.time + SandboxSession.Interval; return; }
        float frequencyMultiplier = isStoryMode && selectedLevel != null
            ? Mathf.Max(0.1f, selectedLevel.eventFrequencyMultiplier)
            : 1f;

        float interval = (timeBetweenEvents / frequencyMultiplier) * Mathf.Lerp(0.65f, 1.4f, (float)eventRandom.NextDouble());

        nextEvent = Time.time + Mathf.Max(1f, interval);
    }

    private string GetRandomEventID()
    {
        if (sandbox)
        {
            int index = SandboxSession.Events.Pick(eventRandom);
            return index < 0 ? null : SandboxSession.EventIds[index];
        }
        EventData[] availableEvents;

        if (isStoryMode)
        {
            if (selectedWorld == null)
            {
                return null;
            }

            availableEvents = selectedWorld.availableEvents;
        }
        else
        {
            availableEvents = pitEvents;
        }

        if (availableEvents == null || availableEvents.Length == 0)
        {
            return null;
        }

        int validCount = 0;

        foreach (EventData eventData in availableEvents)
        {
            if (eventData != null && IsKnownEventID(eventData.eventID)) validCount++;
        }

        if (validCount == 0) return null;

        int selectedIndex = eventRandom.Next(0, validCount);

        foreach (EventData eventData in availableEvents)
        {
            if (eventData == null || !IsKnownEventID(eventData.eventID)) continue;
            if (selectedIndex == 0) return eventData.eventID;
            selectedIndex--;
        }

        return null;
    }
    
    private EventData GetEventData(string eventID)
    {
        EventData[] availableEvents = isStoryMode
            ? (selectedWorld != null ? selectedWorld.availableEvents : null)
            : pitEvents;

        if (availableEvents == null) return null;
        foreach (EventData eventData in availableEvents)
        {
            if (eventData != null && eventData.eventID == eventID) return eventData;
        }
        return null;
    }

    private bool IsKnownEventID(string eventID)
    {
        if(string.IsNullOrEmpty(eventID)) return false;
        
        return eventID.StartsWith("Earthquake") ||
               eventID.StartsWith("Mirror") ||
               eventID.StartsWith("Laser") ||
               eventID.StartsWith("Frost") ||
               eventID.StartsWith("Grip");
    }

    private IEnumerator RunEvent(string eventID)
    {
        EventData eventData = GetEventData(eventID);
        if(eventData == null)
        {
            yield break;
        }

        if (eventID.StartsWith("Earthquake")) warningText.text = earthquakeAlert;
        else if (eventID.StartsWith("Mirror")) warningText.text = mirrorAlert;
        else if (eventID.StartsWith("Laser")) warningText.text = laserAlert;
        else if (eventID.StartsWith("Frost")) warningText.text = frostAlert;
        else if (eventID.StartsWith("Grip")) warningText.text = gripAlert;

        PlayGameplaySound(warningSound);

        float elapsed = 0f;

        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            warningPanel.alpha = Mathf.Min(1f, elapsed * 6f);
            warningPanel.transform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, Mathf.Clamp01(elapsed * 5f));

            yield return null;
        }

        if (eventID.StartsWith("Earthquake")) yield return Earthquake();
        else if (eventID.StartsWith("Mirror")) yield return Mirror();
        else if (eventID.StartsWith("Laser")) yield return Lasers();
        else if (eventID.StartsWith("Frost")) yield return Frost();
        else if (eventID.StartsWith("Grip")) yield return Grip(eventData);

        warningPanel.alpha = 0f;

        if (!isGameOver) ScheduleNextEvent();
    }



    private void OnDestroy()
    {
        DisposeAltitudeMilestones();
        if (frostMaterial != null) Destroy(frostMaterial);
        if (frostTexture != null) Destroy(frostTexture);
        if (laserGlowSprite != null)
        {
            Destroy(laserGlowSprite.texture);
            Destroy(laserGlowSprite);
        }
        if (laserSprite != null) Destroy(laserSprite);
    }

    private float PlatformHeight(int index)
    {
        if (sandbox) return index * SandboxSession.Spacing;
        // Use the original spacing after 1000 meters, without a gap at the transition.
        float easierSpacing = heightChunkDifference * 0.9f;
        float transitionIndex = (startingAltitude + 1000f) / easierSpacing;
        return index <= transitionIndex ? index * easierSpacing :
            startingAltitude + 1000f + (index - transitionIndex) * heightChunkDifference;
    }

    private void PlanCreatorEncounter()
    {
        creatorIndex = creatorPlatformIndex = -1;
        if (sandbox || gameObject.scene.name != "Main" || isStoryMode) return;
        var random = new System.Random(unchecked(seed ^ 0x3C76E15B));
        int roll = random.Next(10); // Five outcomes of 10% each, plus 50% with no creator.
        if (roll >= CreatorDiscovery.Ids.Length) return;
        var eligible = new System.Collections.Generic.List<int>();
        for (int i=0; i<100000; i++)
        {
            float meters = PlatformHeight(i) - startingAltitude;
            if (meters >= 2000f) break;
            if (meters > 100f) eligible.Add(i);
        }
        if (eligible.Count == 0) return;
        creatorIndex = roll;
        creatorPlatformIndex = eligible[random.Next(eligible.Count)];
    }

    void GenerateChunk(int startIndex)
    {
        if (finalPlatformSpawned) return;
        BoxCollider2D platformCollider = platformPrefab.GetComponent<BoxCollider2D>();
        float platformWidth = platformCollider != null
            ? platformCollider.size.x * Mathf.Abs(platformPrefab.transform.localScale.x) : 3f;
        bool winnerChunk = skyEquipped && (startIndex / platformsPerChunk) % 2 == 1;
        int padIndex = candyEquipped || winnerChunk ? goldyCoinRandom.Next(platformsPerChunk) : -1;
        GameObject specialPrefab = crayonEquipped ? crayonPlatform : galaxyEquipped ? pianoPlatform : null;
        int specialIndex = !sandbox && specialPrefab != null ? specialPlatformRandom.Next(platformsPerChunk) : -1;
        const float edge = 4.7f;
        for (int i = 0; i < platformsPerChunk; i++)
        {
            float height = PlatformHeight(startIndex + i);

            float x = Mathf.Lerp(-edge, edge, (float)platformRandom.NextDouble());
            if (height - startingAltitude <= 1000f && hasPreviousPlatform)
            {
                // Sample from the portions that do not overlap the platform below.
                float separation = Mathf.Min(platformWidth + 0.1f, edge * 2f);
                float leftStart = Mathf.Max(-edge, previousPlatformX - 5f);
                float leftEnd = Mathf.Max(leftStart, previousPlatformX - separation);
                float rightEnd = Mathf.Min(edge, previousPlatformX + 5f);
                float rightStart = Mathf.Min(rightEnd, previousPlatformX + separation);
                float leftLength = leftEnd - leftStart;
                float rightLength = rightEnd - rightStart;
                float sample = (float)platformRandom.NextDouble() * (leftLength + rightLength);
                x = sample < leftLength ? leftStart + sample : rightStart + sample - leftLength;
            }
            previousPlatformX = x;
            hasPreviousPlatform = true;
            Vector3 pos = new Vector3(x, height, 0f);
            float coinX = Mathf.Lerp(-edge, edge, (float)platformRandom.NextDouble());

            var prefab = sandbox ? sandboxPlatforms[SandboxSession.Platforms.Pick(platformRandom)] :
                i == specialIndex ? specialPrefab : platformPrefab;
            GameObject generatedPlatform = Instantiate(prefab, pos, Quaternion.identity, platformContainer.transform);

            if (isStoryMode && selectedWorld != null &&
                selectedWorld.platformSprite != null)
            {
                Transform square = generatedPlatform.transform.Find("Square");

                if (square != null)
                {
                    SpriteRenderer renderer = square.GetComponent<SpriteRenderer>();

                    if (renderer != null)
                        renderer.sprite = selectedWorld.platformSprite;
                }
            }
            if (!sandbox && i == padIndex)
            {
                generatedPlatform.AddComponent<MarbleJumpPad>().kind = winnerChunk ? MarbleJumpPad.Kind.Winner : MarbleJumpPad.Kind.Candy;
                generatedPlatform.transform.Find("Square").GetComponent<SpriteRenderer>().sprite =
                    winnerChunk ? winnerPad : candyPad;
            }
            StoreProgress.ConfigureShadowPlatform(generatedPlatform.GetComponent<Collider2D>());
            if (!sandbox && creatorIndex >= 0 && startIndex + i == creatorPlatformIndex)
            {
                CreatorAppearance.Create(creatorIndex, generatedPlatform, Camera.main, this, creatorSprites, combiiAnimation, isbhAnimation, sammyFrames);
                creatorIndex = -1;
            }

            if (marineeEquipped && i % 3 == 1 && pufferFishAnimator != null)
                PufferFish.Create(new Vector3(Mathf.Lerp(-3.8f, 3.8f, (float)marineeRandom.NextDouble()),
                    height + heightChunkDifference * 0.5f, 0f), platformContainer.transform,
                    pufferFishAnimator, this, (float)marineeRandom.NextDouble() * 6.28f);

            if (sandbox) continue;
            bool regularCoin = marineeEquipped ? marineeRandom.NextDouble() < 0.6 : i % 3 == 0;
            if ((startIndex + i) % 2 == 0 && (lokiEquipped || moneyBagEquipped))
            {
                float chance = lokiEquipped || marineeEquipped ? 0.6f : 0.2f;
                if (moneyBagEquipped) chance += 0.2f;
                regularCoin = marineeRandom.NextDouble() < Mathf.Clamp01(chance);
            }
            bool extraVoltyCoin = voltyCoinBonus && (i % 3 == 1 || i == 8);
            bool goldyBaseCoin = goldyEquipped && i % 3 == 0;
            if (regularCoin || extraVoltyCoin || goldyBaseCoin)
            {
                // Each 10 meters adds 0.1 percentage points to the chance of a nearby coin.
                float nearbyChance = Mathf.Clamp01(Mathf.Floor(Mathf.Max(0f, height - startingAltitude) / 10f) * 0.001f);
                if (platformRandom.NextDouble() < nearbyChance)
                    coinX = Mathf.Clamp(x + Mathf.Lerp(-1f, 1f, (float)platformRandom.NextDouble()), -edge, edge);
                if (goldyBaseCoin)
                {
                    // Spread the three coins across both the width and the gap above the platform.
                    float nextHeight = PlatformHeight(startIndex + i + 1);
                    float availableHeight = Mathf.Max(0f, nextHeight - height - 1.4f);
                    int coinCount = galaxyEquipped ? 4 : 3;
                    int[] lanes = new int[coinCount];
                    for (int lane = 0; lane < coinCount; lane++) lanes[lane] = lane;
                    for (int lane = lanes.Length - 1; lane > 0; lane--)
                    {
                        int swap = goldyCoinRandom.Next(lane + 1);
                        (lanes[lane], lanes[swap]) = (lanes[swap], lanes[lane]);
                    }
                    for (int coin = 0; coin < coinCount; coin++)
                    {
                        float coinHeight = height + 1f + availableHeight * (coin + 0.5f) / coinCount;
                        float laneFraction = (lanes[coin] + 0.2f + 0.6f * (float)goldyCoinRandom.NextDouble()) / coinCount;
                        float scatteredX = Mathf.Lerp(-edge + 0.6f, edge - 0.6f, laneFraction);
                        Instantiate(coinPrefab, new Vector3(scatteredX, coinHeight, 0f),
                            Quaternion.identity, coinContainer.transform);
                    }
                }
                else
                    Instantiate(coinPrefab, new Vector3(coinX, height + 1f, 0f),
                        Quaternion.identity, coinContainer.transform);
            }
        }
    }

    public void TriggerWinnerRain()
    {
        if (isStoryMode && !isGameOver) StartCoroutine(WinnerRain());
    }

    private IEnumerator WinnerRain()
    {
        var view = Camera.main;
        if (view == null) yield break;
        float end = Time.time + 2f;
        while (Time.time < end && !isGameOver)
        {
            Vector3 entry = new Vector3(Random.Range(.18f, 1f), 1.02f, -view.transform.position.z);
            var drop = Instantiate(coinPrefab, view.ViewportToWorldPoint(entry), Quaternion.identity, coinContainer.transform);
            drop.AddComponent<WinnerRainCoin>().Initialize(view, entry);
            yield return new WaitForSeconds(.12f);
        }
    }

    public void AddCoin()
    {
        if (sandbox) return;
        coins++;
        if (++runCoins == 200 && pitRunMarble == "Goldy") MarbleRewards.Unlock("Goldy");
        TMP_Text label = GameObject.Find("Coin Text").GetComponent<TMP_Text>();
        label.text = "COINS  " + coins;
        GetComponent<SaveSystem>().SaveData();
    }

    public void GameOver()
    {
        if (!isGameOver)
        {
            EndSceneIntro();

            highestAltitude = Mathf.Max(highestAltitude, player.position.y);
            bool newPitRecord = !sandbox && !isStoryMode && PitMeters > PlayerPrefs.GetInt(PitLeaderboardData.BestKey, 0);
            PlayGameplaySound(newPitRecord ? pufferFishBounceSound : deathSound);
            foreach (var label in gameOverController.gameOverPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != "Game Over Subtitle") continue;
                int best = PlayerPrefs.GetInt(PitLeaderboardData.BestKey, 0);
                string target = newPitRecord ? "NEW PERSONAL BEST!" : $"{best - PitMeters} m TO MATCH YOUR BEST";
                label.enableAutoSizing = true;
                label.fontSizeMin = 10;
                label.text = sandbox ? $"SANDBOX  /  {PitMeters} m" : $"{PitMeters} m   +{runCoins} COINS" + (isStoryMode ? "" : "\n" + target);
            }
            if (newPitRecord && (pitRunMarble == "Breeze" || pitRunMarble == "Loki" || pitRunMarble == "Volty"))
                MarbleRewards.Unlock(pitRunMarble);
            isGameOver = true;
            StopAllCoroutines();
            ClearFrost();
            ClearGrip();
            HideAltitudeMilestone();
            warningPanel.alpha = 0f;
            playerController.controlsMirrored = false;
            cameraMovement.SetMirror(false);
            cameraMovement.Shake(0f, 0f);
            if (laser != null) Destroy(laser);
            laser = null;
            if (newPitRecord && PitLeaderboardUI.Current != null)
                PitLeaderboardUI.Current.Record(PitMeters, pitRunMarble, pitRunCharms, () => gameOverController.ShowGameOver(true));
            else
                gameOverController.ShowGameOver(true);
        }
    }

    public void ConfigureStoryMode(WorldData world, LevelData level)
    {
        selectedWorld = world;
        selectedLevel = level;
        isStoryMode = true;
        ConfigureEnemySpawner();

        Debug.Log($"Story Mode configurado: {world.worldName} - {level.levelName}");
    }

    private void CompleteStoryLevel()
    {
        if (isGameOver) return;

        isGameOver = true;
        LevelProgressSystem.MarkCompleted(selectedLevel);

        StopAllCoroutines();
        ClearFrost();
        ClearGrip();
        HideAltitudeMilestone();

        warningPanel.alpha = 0f;
        playerController.controlsMirrored = false;
        cameraMovement.SetMirror(false);
        cameraMovement.Shake(0f, 0f);

        if (laser != null) Destroy(laser);
        laser = null;
        if (victoryUI != null)
        {
            victoryUI.gameObject.SetActive(true);
            victoryUI.ShowVictory();
        }
        playerController.FreezeForLevelComplete();
        Debug.Log($"¡Nivel completado! {selectedLevel.levelName}");
    }

    private void SpawnFinalPlatform()
    {
        if (finalPlatformSpawned) return;

        if (finalPlatformPrefab == null)
        {
            return;
        }

        float finalHeight = startingAltitude + selectedLevel.targetHeight + 1f;

        float finalX = hasPreviousPlatform
            ? (previousPlatformX >= 0f ? -3.8f : 3.8f)
            : player.position.x;

        Vector3 position = new Vector3(finalX, finalHeight, 0f);

        finalPlatform = Instantiate(
            finalPlatformPrefab,
            position,
            Quaternion.identity,
            platformContainer.transform
        );

        StoreProgress.ConfigureShadowPlatform(
            finalPlatform.GetComponent<Collider2D>()
        );

        finalPlatformSpawned = true;
        Debug.Log($"Plataforma final generada a {selectedLevel.targetHeight} metros.");
    }

    public bool TryCompleteStoryLevel(GameObject platform)
    {
        if (!isStoryMode || isGameOver ||
            !storyTargetReached ||
            finalPlatform == null ||
            platform != finalPlatform)
        {
            return false;
        }

        CompleteStoryLevel();
        return true;
    }

    private void ConfigureEnemySpawner()
    {
        if (enemySpawner == null || !isStoryMode ||
            selectedWorld == null || selectedLevel == null)
            return;

        if (selectedLevel.difficulty == 0)
        {
            enemySpawner.Configure(null, selectedLevel.difficulty, seed);
            return;
        }

        enemySpawner.Configure(
            selectedWorld.availableEnemies,
            selectedLevel.difficulty,
            seed
        );
    }
}

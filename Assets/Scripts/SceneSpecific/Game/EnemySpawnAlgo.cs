using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public enum Strategy {
    SmallUnits, // plein de petites units
    BigUnits, // peux d'units mais forte
    Boss, // boss avec ou sans units
    Aggressive, // max de dps
    Turtle, // max de défence
    Ranged // max d'attaque à distance
}

public class EnemySpawnAlgo : MonoBehaviour
{
    private struct SpawnCandidate
    {
        public GameObject prefab;
        public CardData card;
        public int manaCost;
        public UnitsClass unitsClass;
    }

    public static EnemySpawnAlgo instance;

    [SerializeField] CardData tigerCard;
    [SerializeField] Sprite crocodileCard;

    public int manaMax = 10;
    public int currentMana;
    public Strategy currentStrategy;

    [SerializeField] private string decksResourceFolder = "Decks";

    private readonly HashSet<string> occupiedGridPositions = new();
    private float _tileSize;
    private int maxEntity = 10;

    public void Awake()
    {
        instance = this;
    }

    public void SpawnEnemies(float tileSize)
    {
        BugTracker.Info("[EnemySpawnAlgo] Start algo spawn enemy.");
        occupiedGridPositions.Clear();

        string selectedDeckName = GetSelectedDeckName();
        List<SpawnCandidate> candidates = LoadCandidatesFromDeck(selectedDeckName);

        currentStrategy = GameManager.instance.currentStrategy;
        manaMax = GameManager.instance.currentManaCost;

        _tileSize = tileSize;
        int nbrEntities = 0;
        int safetyExit = 0;
        currentMana = manaMax;

        BugTracker.Info("[EnemySpawnAlgo] Selected deck: '" + selectedDeckName + "'.");
        BugTracker.Info("[EnemySpawnAlgo] current algo strategy: '" + currentStrategy + "'.");
        BugTracker.Info("[EnemySpawnAlgo] max mana: " + manaMax + ".");

        List<SpawnCandidate> filtered = FilteredByStrategy(candidates, currentStrategy);
        if (filtered.Count == 0) {
            filtered = candidates;
        }

        List<SpawnCandidate> affordableUnits = new();

        while (currentMana > 0 && safetyExit < 100 && nbrEntities <= maxEntity && filtered.Count > 0) {
            safetyExit++;

            SpawnCandidate candidate = filtered[Random.Range(0, filtered.Count)];
            if (candidate.prefab == null)
                continue;

            if (currentMana - candidate.manaCost >= 0) {
                currentMana -= candidate.manaCost;
                affordableUnits.Add(candidate);
                nbrEntities++;
                BugTracker.Info("[EnemySpawnAlgo] Entity '" + candidate.prefab.name + "' (cost " + candidate.manaCost + ") add to the spawn list.");
            }
        }

        IntiateEntity(affordableUnits);
    }

    private string GetSelectedDeckName()
    {
        if (GameManager.instance != null && !string.IsNullOrWhiteSpace(GameManager.instance.currentEnemyDeck)) {
            return GameManager.instance.currentEnemyDeck.Trim();
        }

        if (GameManager.instance != null &&
            GameManager.instance.spawnAlgoData != null &&
            GameManager.instance.spawnAlgoData.deck != null &&
            GameManager.instance.spawnAlgoData.deck.Length > 0 &&
            !string.IsNullOrWhiteSpace(GameManager.instance.spawnAlgoData.deck[0])) {
            return GameManager.instance.spawnAlgoData.deck[0].Trim();
        }

        return "";
    }

    private List<SpawnCandidate> LoadCandidatesFromDeck(string deckName)
    {
        List<SpawnCandidate> result = new();

        if (string.IsNullOrWhiteSpace(deckName)) {
            BugTracker.Warning("[EnemySpawnAlgo] Deck name is empty.");
            return result;
        }

        DeckData deckAsset = LoadDeckAsset(deckName);
        if (deckAsset == null) {
            BugTracker.Warning("[EnemySpawnAlgo] DeckData '" + deckName + "' not found in Resources/" + decksResourceFolder);
            return result;
        }

        if (deckAsset.cards == null || deckAsset.cards.Count == 0) {
            BugTracker.Warning("[EnemySpawnAlgo] DeckData '" + deckName + "' has no cards.");
            return result;
        }

        foreach (CardData card in deckAsset.cards) {
            if (card == null || card.unitPrefab == null)
                continue;

            Units unitComp = card.unitPrefab.GetComponentInChildren<Units>();
            if (unitComp == null) {
                BugTracker.Warning("[EnemySpawnAlgo] Card '" + card.cardName + "' has no Units component on '" + card.unitPrefab.name + "'.");
                continue;
            }

            result.Add(new SpawnCandidate {
                prefab = card.unitPrefab,
                card = card,
                manaCost = card.manaCost,
                unitsClass = unitComp.unitsClass
            });
        }

        return result;
    }

    private DeckData LoadDeckAsset(string deckName)
    {
        DeckData asset = Resources.Load<DeckData>($"{decksResourceFolder}/{deckName}");
        if (asset != null)
            return asset;

        return null;
    }

    private void IntiateEntity(List<SpawnCandidate> entities)
    {
        if (entities == null || entities.Count == 0) {
            BugTracker.Error("[EnemySpawnAlgo] List of entities is null or empty, failed to spawn entities.");
            return;
        }

        foreach (SpawnCandidate entry in entities) {
            if (entry.prefab == null)
                continue;

            Vector2 vector2 = GetStrategicTilePosition(entry.unitsClass);

            if (vector2 == new Vector2(-1f, -1f)) {
                BugTracker.Error("'" + entry.prefab.name + "' vector2 is -1f, failed to instantiate units.");
                continue;
            }

            GameObject entityInstance = Instantiate(entry.prefab, new Vector3(vector2.x, 2f, vector2.y), Quaternion.identity);
            entityInstance.transform.Rotate(0, 180, 0);

            Units spawnedUnit = entityInstance.GetComponentInChildren<Units>();
            if (spawnedUnit != null) {
                spawnedUnit.manaCost = entry.manaCost;
                spawnedUnit.InspectionCard = entry.card;
            }

            entityInstance.GetComponentInChildren<EntityTeam>().ChangeTeam(UnitsTeam.Enemy);

            GameLoopManager.instance.RegisterUnit(entityInstance, false);

            BugTracker.Info("'" + entityInstance.name + "' spawn.");
        }
    }

    private Vector2 GetStrategicTilePosition(UnitsClass unitClass)
    {
        GameObject[] tiles = GameObject.FindGameObjectsWithTag("Tile");

        int maxX = int.MinValue;
        int maxY = int.MinValue;

        foreach (GameObject t in tiles) {
            string[] parts = t.name.Split('_');
            int x = int.Parse(parts[1]);
            int y = int.Parse(parts[2]);

            if (y > maxY)
                maxY = y;
            if (x > maxX)
                maxX = x;
        }

        int halfBoard = maxY / 2;
        int enemyZoneHeight = halfBoard + 1;
        float slice = (float)enemyZoneHeight / 4f;

        int RearY = 0;
        int FrontY = halfBoard;

        switch (unitClass) {
            case UnitsClass.Tank:
                RearY = halfBoard + 1;
                FrontY = Mathf.FloorToInt(halfBoard + slice);
                break;

            case UnitsClass.Dps:
            case UnitsClass.Assassin:
            case UnitsClass.Support:
                RearY = Mathf.FloorToInt(halfBoard + slice);
                FrontY = Mathf.FloorToInt(halfBoard + (slice * 2));
                break;

            case UnitsClass.Archer:
            case UnitsClass.Mage:
                RearY = Mathf.FloorToInt(halfBoard + (slice * 2));
                FrontY = Mathf.FloorToInt(halfBoard + (slice * 3));
                break;

            case UnitsClass.Healer:
            case UnitsClass.Buffer:
                RearY = Mathf.FloorToInt(halfBoard + (slice * 3));
                FrontY = maxY;
                break;
        }

        RearY = Mathf.Clamp(RearY, halfBoard + 1, maxY);
        FrontY = Mathf.Clamp(FrontY, halfBoard + 1, maxY);

        List<GameObject> validTiles = new();

        foreach (GameObject t in tiles) {
            string[] parts = t.name.Split('_');
            int x = int.Parse(parts[1]);
            int y = int.Parse(parts[2]);

            if (x <= maxX && y >= RearY && y <= FrontY) {
                if (!validTiles.Contains(t) && !occupiedGridPositions.Contains(t.name)) {
                    validTiles.Add(t);
                }
            }
        }

        if (validTiles.Count > 0) {
            GameObject chosenTile = validTiles[Random.Range(0, validTiles.Count)];
            occupiedGridPositions.Add(chosenTile.name);

            return new Vector2(chosenTile.transform.position.x, chosenTile.transform.position.z);
        }
        return new Vector2(-1f, -1f);
    }

    private List<SpawnCandidate> FilteredByStrategy(List<SpawnCandidate> allEntity, Strategy strategy)
    {
        switch (strategy) {
            case Strategy.SmallUnits:
                return allEntity.OrderByDescending(c => c.manaCost <= 3).ToList();

            case Strategy.BigUnits:
                return allEntity.OrderByDescending(c => c.manaCost >= 5).ToList();

            case Strategy.Boss:
                return allEntity;

            case Strategy.Aggressive:
                return allEntity.Where(c =>
                    c.unitsClass == UnitsClass.Dps ||
                    c.unitsClass == UnitsClass.Assassin ||
                    c.unitsClass == UnitsClass.Buffer).ToList();

            case Strategy.Turtle:
                return allEntity.Where(c =>
                    c.unitsClass == UnitsClass.Tank ||
                    c.unitsClass == UnitsClass.Healer ||
                    c.unitsClass == UnitsClass.Buffer).ToList();

            case Strategy.Ranged:
                return allEntity.Where(c =>
                    c.unitsClass == UnitsClass.Mage ||
                    c.unitsClass == UnitsClass.Archer).ToList();

            default:
                return allEntity;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

public class GridCell : MonoBehaviour
{
    private GameObject spawnedUnit;

    private Renderer cellRenderer;
    private Color originalColor;
    private bool isHighlighted = false;

    void Start()
    {
        cellRenderer = GetComponent<Renderer>();
        if (cellRenderer != null) {
            originalColor = cellRenderer.material.color;
        }
    }

    public void SetHighlight(bool shouldHighlight, Color color)
    {
        if (cellRenderer == null)
            return;

        if (color == Color.white)
            color = originalColor;

        if (shouldHighlight && !isHighlighted) {
            cellRenderer.material.color = color;
            isHighlighted = true;
        }
        else if (!shouldHighlight && isHighlighted) {
            cellRenderer.material.color = originalColor;
            isHighlighted = false;
        }
    }

    private void OnMouseDown()
    {
        if (IsPointerOverBlockingUI())
            return;

        if (GameLoopManager.instance != null && GameLoopManager.instance.HasSelectedCard()) {
            CardUI card = GameLoopManager.instance.selectedCard;
            ManaManager mana = GameLoopManager.instance.manaManager;

            int cost = card.cardData.manaCost;

            if (!mana.HasEnoughMana(cost)) {
                return;
            }

            if (!SpawnUnit())
                return;

            mana.SpendMana(cost);

            HandSlot slot = card.GetComponent<HandSlot>();

            card.GetComponent<HandSlot>().ClearSlot();
            GameLoopManager.instance.DeselectCard();
        } else {
            FloatingTextManager.instance.Show("Aucune carte sélectionnée");
        }
    }

    private bool IsPointerOverBlockingUI()
    {
        if (GameLoopManager.instance.isGameRunning)
            return true;

        PointerEventData eventData = new(EventSystem.current) {
            position = Input.mousePosition
        };

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var result in results)
        {
            if (result.gameObject.CompareTag("BlockClick"))
                return true;
        }

        return false;
    }

    private bool SpawnUnit()
    {
        if (spawnedUnit == null) {
            GameObject unitPrefab = GameLoopManager.instance.GetSelectedUnitPrefab();

            if (unitPrefab != null) {

                if (gameObject.tag.StartsWith("Tile")) {
                    String []list = gameObject.name.Split("_");

                    if (int.Parse(list[2]) >= 4)
                        return false;
                }

                //spawnedUnit = Instantiate(unitPrefab, position, Quaternion.identity);
                unitPrefab.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);

                // unitPrefab.GetComponent<NavMeshAgent>().enabled = false;

                spawnedUnit = Instantiate(unitPrefab, Vector3.Scale(transform.position, new(1f, 1f, 1f)), Quaternion.identity);
                spawnedUnit.GetComponentInChildren<EntityTeam>().ChangeTeam(UnitsTeam.Player);

                var unit = spawnedUnit.GetComponent<Units>();
                unit.InspectionCard = GameLoopManager.instance.selectedCard.cardData;
                if (unit.InspectionCard.dwarf) unit.GetRunes();
                GameLoopManager.instance.RegisterUnit(spawnedUnit, true);
                FindFirstObjectByType<GridDragAndDrop>()?.PlayDustEffect(transform.position);

                BugTracker.Info("Unit '"+unitPrefab.name+"' spawned.");
                return true;
            } else {
                BugTracker.Error("Missing model (Gidcell.cs/SpawnUnit).");
                return false;
            }
        }

        return false;
    }
}

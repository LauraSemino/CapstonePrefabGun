using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PressButton : MonoBehaviour
{
    public LayerMask pressLayers = ~0;
    public float connectRange = 8f;
    public LineRenderer linePrefab;
    List<LineRenderer> connectionLines = new List<LineRenderer>();
    public int frequency;
    public Transform pressurePlate;
    public float pressDepth;
    public float pressSpeed;
    public float releaseDelay = 0.15f;
    float releaseTimer;

    Vector3 pressPos;
    Vector3 unpressPos;

    List<Door> nearbyDoors = new List<Door>();
    List<Door> heldDoors = new List<Door>();
    HashSet<Collider> pressers = new HashSet<Collider>();
    bool pressed = false;

    void Awake()
    {
        unpressPos = pressurePlate.localPosition;
        pressPos = unpressPos + Vector3.down * pressDepth;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;
        if (other.transform.IsChildOf(transform)) return;
        if ((pressLayers.value & (1 << other.gameObject.layer)) == 0) return;

        pressers.Add(other);
    }

    void OnTriggerExit(Collider other)
    {
        pressers.Remove(other);
    }

    void Update()
    {
        pressers.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);

        bool nowPressed = pressers.Count > 0;

        if (nowPressed)
        {
            releaseTimer = 0f;
        }
        else if (pressed)
        {
            releaseTimer += Time.deltaTime;

            if (releaseTimer < releaseDelay)
            {
                nowPressed = true;
            }
        }

        Vector3 targetPos = nowPressed ? pressPos : unpressPos;

        pressurePlate.localPosition = Vector3.MoveTowards(
            pressurePlate.localPosition,
            targetPos,
            Time.deltaTime * pressSpeed
        );

        if (nowPressed == pressed) return;
        pressed = nowPressed;

        if (pressed)
        {
            FindDoors();

            foreach (Door door in nearbyDoors)
            {
                if (door.frequency == frequency)
                {
                    door.pressCount++;
                    heldDoors.Add(door);
                }
            }
        }
        else
        {
            ReleaseDoors();
        }
    }

    int FindDoors()
    {
        nearbyDoors.Clear();
        foreach (Door door in Door.All)
        {
            if (door.frequency == frequency)
            {
                if (Vector3.Distance(transform.position + Vector3.up * 0.1f, door.transform.position) <= connectRange)
                    nearbyDoors.Add(door);
            }
        }
        return nearbyDoors.Count;
    }


    public int RefreshConnections()
    {
        int count = FindDoors();

        while (connectionLines.Count < count)
        {
            LineRenderer newLine = Instantiate(linePrefab, transform);
            newLine.positionCount = 2;
            connectionLines.Add(newLine);
        }

        while (connectionLines.Count > count)
        {
            int lastIndex = connectionLines.Count - 1;

            Destroy(connectionLines[lastIndex].gameObject);
            connectionLines.RemoveAt(lastIndex);
        }

        for (int i = 0; i < count; i++)
        {
            connectionLines[i].SetPosition(0, transform.position + Vector3.up * 0.1f);
            connectionLines[i].SetPosition(1, nearbyDoors[i].transform.position);
        }

        return count;
    }


    void ReleaseDoors()
    {
        foreach (Door door in heldDoors)
        {
            if (door != null) door.pressCount--;
        }
        heldDoors.Clear();
    }

    void OnDisable()
    {
        ReleaseDoors();
        pressers.Clear();
        pressed = false;
    }
}


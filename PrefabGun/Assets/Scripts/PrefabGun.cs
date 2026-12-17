using FMODUnity;
using Patterkit.Patterplay;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class PrefabGun : MonoBehaviour
{
    //0 is scan, 1 is create, 2 is delete

    public static PrefabGun instance;

    [Header("Gun Visual Components")]
    public MeshRenderer colour;
    [SerializeField] Material green;
    [SerializeField] Material red;
    [SerializeField] Material canBePlaced;
    [SerializeField] Material noDoorMat;
    bool placementWarning;

    public bool hasGun;

    [Header("Object Storage")]
    public List<GenericObject> savedObjects;
    public HashSet<int> savedIDs;
    public int curObjIndex = 0;
    public List<GameObject> placedObjects;

    [Header("Object Placement")]
    public float minDistancePlace = 2.5f;
    public float maxDistancePlace = 10f;
    Quaternion rotationOffset = Quaternion.identity;
    bool hasStartedRotating;
    Quaternion placementStartRotation;
    float objProjectionDistance = 0;
    GameObject toPlace = null;
    GameObject placeIndicator = null;
    bool isPlaceMode;
    [SerializeField] LayerMask placementBlockMask;
    [SerializeField] float placementSurfaceOffset = 0.05f;
    public float placeCooldown = 2f;
    public bool rotateMode;
    [SerializeField] float mouseRotationSensitivity = 0.2f;

    [Header("Display")]
    [SerializeField] TextMeshProUGUI displayIndex;
    [SerializeField] GameObject cost1;
    [SerializeField] GameObject cost2;

    public Transform displayPoint;
    private GameObject displayedObject;
    [SerializeField] GameObject prefabGunModel;
    [SerializeField] GameObject placeVisual;
    [SerializeField] GameObject arrows;

    [Header("Budget")]
    [SerializeField] public float maxBudget;
    [SerializeField] Scrollbar budgetBar;
    public float curBudget;

    [Header("Placement Smoothing")]
    public float positionSmoothTime = 0.06f;
    public float rotationSmoothSpeed = 15f;
    public float distanceSmoothSpeed = 12f;
    Vector3 smoothVelocity;
    Vector3 smoothedPosition;
    Quaternion smoothedRotation;
    Vector3 targetPosition;
    Quaternion targetRotation;
    float targetProjectionDistance;
    bool snapTo;
    readonly Collider[] overlaps = new Collider[16];
    [SerializeField] float maxPushDistance = 1.5f;
    Renderer[] previewRenderers;
    bool placementValid = true;

    [Header("Player Ignore")]
    [SerializeField] LayerMask playerMask;
    readonly RaycastHit[] rayHits = new RaycastHit[16];
    private ObjectOutline currentOutlined;
    [SerializeField] LayerMask noBuildZone;
    [SerializeField] private PlayerControl player;

    [Header("Budget Feedback")]
    [SerializeField] float shakeDuration = 0.4f;
    Vector3 budgetBaseScale = Vector3.one;
    Quaternion budgetBaseRotation = Quaternion.identity;
    Vector2 budgetBasePos;
    Coroutine budgetShakeRoutine;
    private bool shaking = false;
    [SerializeField] RectTransform budgetPreview;
    Image previewImage;
    [SerializeField] RectTransform budgBar;
    [SerializeField] Image linePrefab;
    [SerializeField] float lineThickness = 2f;
    [SerializeField] Color lineColor;
    readonly List<RectTransform> budgetLines = new List<RectTransform>();
    private float timer;
    [SerializeField] Material scannedOutlineMat;
    bool currentScanned;
    bool alreadyScanned = false;
    ObjectOutline hitOutline = null;
    DoorWall targetDoorWall;
    Vector3 targetDoorPoint;
    bool doneBudgetTutorial;
    public GenericObject[] allObjects;
    LayerMask grabObjectsLayer;
    Collider previewColliders;
    public PatterBundleAsset dialogueBundle;
    public EventReference[] sounds;
    // Game default settings
    private void Awake()
    {
        savedIDs = new HashSet<int>();
        savedIDs.Clear();
        foreach (GenericObject obj in savedObjects)
        {
            if (obj != null)
                savedIDs.Add(obj.id);
        }
        budgetBasePos = ((RectTransform)budgetBar.transform).anchoredPosition;
        budgetBaseScale = ((RectTransform)budgetBar.transform).localScale;
        budgetBaseRotation = ((RectTransform)budgetBar.transform).rotation;
        if (budgetPreview != null) previewImage = budgetPreview.GetComponent<Image>();
        instance = this;
        UpdateDisplay();
        grabObjectsLayer = LayerMask.GetMask("Prefab");
        player = GetComponentInParent<PlayerControl>();
        //eventually this is gonna need to be saved per file
        //hasGun = false;
        BuildBudgetLines();
        RuntimeManager.PlayOneShot(sounds[3]);

    }

    // Update is called once per frame
    void Update()
    {
        if (isPlaceMode && toPlace != null)
            UpdatePlacement();

        if (prefabGunModel.activeSelf != hasGun)
            prefabGunModel.SetActive(hasGun);

        //display control arrows
        bool showArrows = savedObjects.Count > 1;

        if (arrows.activeSelf != showArrows)
            arrows.SetActive(showArrows);

        if (!DeleteMenuManager.IsOpen)
        {
            //applies shaders //heavy on performance
            ObjectOutline hitOutline = null;
            bool scanned = false;

            if (hasGun && !isPlaceMode)
            {
                if (Physics.SphereCast(transform.position, 0.25f,
                    transform.forward, out RaycastHit hit, 5f, grabObjectsLayer))
                {
                    hitOutline = hit.collider.GetComponentInParent<ObjectOutline>();
                    ObjectData hitData = hit.collider.GetComponentInParent<ObjectData>();

                    if (hitData != null && hitData.objData != null && hitOutline != null)
                    {
                        scanned = savedIDs.Contains(hitData.objData.id);
                        hitOutline.SetFlashing(!scanned);
                    }
                }
            }

            alreadyScanned = scanned;

            if (currentOutlined != hitOutline || currentScanned != scanned)
            {
                if (currentOutlined != null && currentOutlined != hitOutline)
                    currentOutlined.SetOutline(false);

                currentOutlined = hitOutline;
                currentScanned = scanned;

                if (currentOutlined != null)
                    currentOutlined.SetOutline(true, false, scanned ? scannedOutlineMat : null);
            }
        }

        UpdateCostPreview();
        timer += Time.deltaTime;
    }


    void ClearAimOutline()
    {
        if (currentOutlined != null)
            currentOutlined.SetOutline(false);
        currentOutlined = null;
    }

    bool TrySpend(float cost)
    {
        if (curBudget + cost > maxBudget) return false;

        curBudget += cost;
        UpdateBudgetUI();
        return true;

    }

    public void Refund(float cost)
    {
        curBudget = Mathf.Max(0f, curBudget - cost);
        UpdateBudgetUI();
    }

    //scanning
    public void OnLeftClick(InputAction.CallbackContext context)
    {
        if (!hasGun) return;
        if (Time.timeScale == 0) return;
        if (DeleteMenuManager.IsOpen) return;

        if (context.started)
        {
            if (isPlaceMode)
            {
                if (!hasStartedRotating)
                {
                    placementStartRotation = toPlace.transform.rotation;
                    hasStartedRotating = true;
                }

                rotateMode = true;
                return;
            }

            ScanObject();
        }

        if (context.canceled)
        {
            rotateMode = false;
        }
    }

    //placing
    public void OnRightClick(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0) return;
        if (!hasGun) { return; }
        if (context.started && DeleteMenuManager.IsOpen) return;
        if (context.started)
        {
            StartPlace();
        }
        if (context.canceled)
        {
            ConfirmPlace();
        }
    }

    public void RotateWithMouse(Vector2 mouseDelta)
    {
        if (Time.timeScale == 0) return;
        if (!isPlaceMode || !rotateMode) return;

        Quaternion horizontalRotation = Quaternion.AngleAxis(-mouseDelta.x * mouseRotationSensitivity, Vector3.up);

        Vector3 originalXAxis = placementStartRotation * Vector3.right;

        Quaternion verticalRotation = Quaternion.AngleAxis(mouseDelta.y * mouseRotationSensitivity, originalXAxis);

        rotationOffset = verticalRotation * horizontalRotation * rotationOffset;
    }


    // Object scanning
    public void ScanObject()
    {
        if (Time.timeScale == 0) return;
        // Cast and find hit
        LayerMask grabObjectsLayer = LayerMask.GetMask("Prefab");
        RaycastHit hit;
        if (!Physics.SphereCast(transform.position, 0.25f, transform.forward, out hit, 5f, grabObjectsLayer))
        {
            return;
        }

        // Set object data based
        ObjectData objData = hit.collider.gameObject.GetComponent<ObjectData>();
        int objID = objData.objData.id;
        if (savedIDs.Contains(objData.objData.id))
        {
            return;
        }
        savedIDs.Add(objData.objData.id);
        UpdateScannedObjects(objData.objData.id);
        savedObjects.Add(objData.objData);
        SaveManager.Instance.AddScannedObject(objData.objData.id);
        UpdateDisplay();
        RuntimeManager.PlayOneShot(sounds[1]);
        if (objData.objData.id == 1)
        {
            DialogueController.Instance.StartDia(dialogueBundle, "xp-hills", "second-prefab", false);
        }
    }

    // Start the object placement process
    public void StartPlace()
    {
        if (Time.timeScale == 0) return;
        if (timer < placeCooldown) return;
        if (savedObjects.Count == 0) return;
        if (isPlaceMode) return;
        GenericObject OG = savedObjects[curObjIndex];
        if (curBudget + OG.cost > maxBudget)
        {
            if (!shaking)
                ShowNotEnoughBudget();
            return;
        }
        // Set stats to default and show preview
        isPlaceMode = true;
        rotationOffset = Quaternion.identity;
        hasStartedRotating = false;
        placementStartRotation = transform.rotation;
        objProjectionDistance = targetProjectionDistance = minDistancePlace;
        snapTo = true;
        toPlace = Instantiate(OG.prefab);
        Preview(toPlace);

        placeIndicator = Instantiate(placeVisual);

        placeIndicator.transform.SetParent(toPlace.transform);

        placeIndicator.transform.localScale = new Vector3(1 / toPlace.transform.localScale.x, placeVisual.transform.localScale.y, 1 / toPlace.transform.localScale.z);
        UpdatePlacement();
    }

    public void OnScrollWheel(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0) return;
        if (!context.performed) return;
        if (!hasGun || isPlaceMode || DeleteMenuManager.IsOpen) return;

        Vector2 scroll = context.ReadValue<Vector2>();

        if (scroll.y > 0)
        {
            NextObject();
            //RuntimeManager.PlayOneShot(sounds[2]);
        }
        else if (scroll.y < 0)
        {
            PreviousObject();
            //RuntimeManager.PlayOneShot(sounds[2]);
        }
    }


    // Place down object
    public void ConfirmPlace()
    { 
        if (!isPlaceMode || toPlace == null) return;
        if (!placementValid)
        {
            CancelPlace();
            return;
        }
        RuntimeManager.PlayOneShot(sounds[0]);

        Vector3 placePos = targetPosition;
        Quaternion placeRot = targetRotation;

        DoorFrame doorPreview = toPlace.GetComponent<DoorFrame>();
        DoorWall wallToReplace = targetDoorWall;
        Vector3 wallPoint = targetDoorPoint;

        Destroy(toPlace);
        toPlace = null;

        GenericObject OG = savedObjects[curObjIndex];

        // Place down object prefab
        if (TrySpend(OG.cost))
        {
            GameObject placedDownObject = Instantiate(OG.prefab, placePos, placeRot);

            if (doorPreview != null && wallToReplace != null)
            {
                DoorFrame door = placedDownObject.GetComponent<DoorFrame>();

                wallToReplace.CreateDoorway(wallPoint, door.width, door.height, door);
            }

            placedObjects.Add(placedDownObject);
            placedDownObject.SetActive(true);

            ObjectData data = placedDownObject.GetComponent<ObjectData>();
            data.createdByPlayer = true;
            SaveManager.Instance.AddObjectUsed();
        }
        timer = 0;
        ExitPlace();
    }

    // Stope the placing down process
    public void ExitPlace()
    {
        isPlaceMode = false;
        hasStartedRotating = false;
        rotateMode = false;
        rotationOffset = Quaternion.identity;
        objProjectionDistance = targetProjectionDistance = minDistancePlace;
    }

    // Stop the placement
    public void CancelPlace()
    {
        if (toPlace != null)
        {
            Destroy(toPlace);
            toPlace = null;
        }
        ExitPlace();
    }

    // Update the placement of the object to be placed
    public void UpdatePlacement()
    {
        if (Time.timeScale == 0)
        {
            CancelPlace();
        };
        if (toPlace == null)
            return;
        // LERPINGGGGGGG lerp the distance
        objProjectionDistance = Mathf.Lerp(objProjectionDistance, targetProjectionDistance, 1f - Mathf.Exp(-distanceSmoothSpeed * Time.deltaTime));

        Vector3 wantedPosition = transform.position + transform.forward * objProjectionDistance;
        Quaternion wantedRotation;

        if (hasStartedRotating)
        {
            wantedRotation = rotationOffset * placementStartRotation;
        }
        else
        {
            wantedRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        int rayMask = placementBlockMask & ~playerMask;


        DoorFrame door = toPlace.GetComponent<DoorFrame>();
        bool valid;

        targetDoorWall = null;

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hitInfo,
            objProjectionDistance, rayMask, QueryTriggerInteraction.Ignore))
        {
            if (door != null)
            {
                targetDoorWall = hitInfo.collider.GetComponentInParent<DoorWall>();

                if (targetDoorWall != null && targetDoorWall.CanFitDoor(door))
                {
                    wantedPosition = targetDoorWall.GetDoorPosition(hitInfo.point, door);
                    wantedRotation = targetDoorWall.transform.rotation;
                    targetDoorPoint = hitInfo.point;
                }
                else
                {
                    targetDoorWall = null;
                    wantedPosition = hitInfo.point;
                }
            }
            else
            {
                wantedPosition = hitInfo.point + hitInfo.normal * placementSurfaceOffset;
            }
        }

        // Figure out the target using position we wanna reach
        toPlace.transform.SetPositionAndRotation(wantedPosition, wantedRotation);
        Physics.SyncTransforms();

        if (door != null)
        {
            valid = targetDoorWall != null && !TouchingNoBuildZone();
        }
        else
        {
            bool success = PushOutOfObstacles();

            bool wentTooFaar = (toPlace.transform.position - wantedPosition).sqrMagnitude
                              > maxPushDistance * maxPushDistance;

            valid = success && !wentTooFaar && !TouchingNoBuildZone();
        }



        if (!valid)
        {
            toPlace.transform.position = wantedPosition;
        }

        targetPosition = toPlace.transform.position;
        targetRotation = wantedRotation;

        // Smooth toward where we wanna go
        if (snapTo)
        {
            snapTo = false;
            smoothVelocity = Vector3.zero;
            smoothedPosition = targetPosition;
            smoothedRotation = targetRotation;
        }
        else
        {
            smoothedPosition = Vector3.SmoothDamp(smoothedPosition, targetPosition, ref smoothVelocity, positionSmoothTime);
            smoothedRotation = Quaternion.Slerp(smoothedRotation, targetRotation, 1f - Mathf.Exp(-rotationSmoothSpeed * Time.deltaTime));
        }

        toPlace.transform.SetPositionAndRotation(smoothedPosition, smoothedRotation);
        DoorFrame doorFrame = toPlace.GetComponent<DoorFrame>();

        if (placeIndicator != null)
        {
            placeIndicator.SetActive(doorFrame == null);

            if (doorFrame == null)
            {
                Vector3 downPosition = toPlace.transform.position + Vector3.down * (placeIndicator.transform.localScale.y * 0.5f);

                placeIndicator.transform.position = downPosition;
                placeIndicator.transform.rotation = Quaternion.identity;
            }
        }

        PressButton btn = toPlace.GetComponent<PressButton>();
        int doorCount = btn != null ? btn.RefreshConnections() : 1;
        SetPlacementValid(valid, valid && doorCount == 0);

    }

    public void UpdateScannedObjects(int id)
    {
        ObjectData[] allObjects = FindObjectsByType<ObjectData>(FindObjectsSortMode.None);

        foreach (ObjectData data in allObjects)
        {
            if (data.objData == null || data.objData.id != id)
                continue;

            ObjectOutline outline = data.GetComponentInParent<ObjectOutline>();

            if (outline != null)
                outline.SetFlashing(false);
        }
    }

    void SetPlacementValid(bool valid, bool warning = false)
    {
        if (valid == placementValid && warning == placementWarning) return;
        placementValid = valid;
        placementWarning = warning;
        Material mat = !valid ? red : (warning ? noDoorMat : canBePlaced);
        if (mat == null || previewRenderers == null) return;

        foreach (Renderer r in previewRenderers)
        {
            if (r == null || r is LineRenderer) continue;


            Material[] materials = r.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = mat;
            }

            r.sharedMaterials = materials;
        }
    }


    bool PushOutOfObstacles()
    {
        // Get all colliders
        Collider[] myCols = toPlace.GetComponentsInChildren<Collider>();

        // Try multiple times to ensure success
        for (int passAttemptTry = 0; passAttemptTry < 6; passAttemptTry++)
        {
            bool moved = false;

            foreach (Collider mine in myCols)
            {
                // Get bounds and make an overlap box for collision
                Bounds b = mine.bounds;
                int count = Physics.OverlapBoxNonAlloc(b.center, b.extents, overlaps, Quaternion.identity, placementBlockMask, QueryTriggerInteraction.Ignore);


                for (int i = 0; i < count; i++)
                {
                    // Find overlaps
                    Collider other = overlaps[i];
                    if (other.transform.IsChildOf(toPlace.transform)) continue;

                    // Don't push on player
                    if (((1 << other.gameObject.layer) & playerMask) != 0)
                    {
                        if (Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation,
                            other, other.transform.position, other.transform.rotation, out _, out _))
                        {
                            return false;
                        }
                        continue;
                    }


                    // Find wall penetration for avoiding collision with walls
                    if (Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation, other, other.transform.position, other.transform.rotation, out Vector3 dir, out float dist))
                    {
                        if (dir.y < 0f) dir.y = 0f;
                        if (dir.sqrMagnitude < 0.0001f) return false;
                        dir.Normalize();
                        toPlace.transform.position += dir * (dist + placementSurfaceOffset);
                        Physics.SyncTransforms();
                        moved = true;
                    }
                }
            }

            if (!moved) return true;
        }

        return false;
    }

    // Goes to the next object
    public void NextObject()
    {
        if (Time.timeScale == 0) return;
        if (savedObjects.Count == 0)
            return;
        curObjIndex++;
        if (curObjIndex >= savedObjects.Count)
            curObjIndex = 0;
        UpdateDisplay();
        if (isPlaceMode)
        {
            CancelPlace();
            StartPlace();
        }
    }

    // Goes to the previous object
    public void PreviousObject()
    {
        if (Time.timeScale == 0) return;
        if (savedObjects.Count == 0)
            return;
        curObjIndex--;
        if (curObjIndex < 0)
            curObjIndex = savedObjects.Count - 1;
        UpdateDisplay();
        if (isPlaceMode)
        {
            CancelPlace();
            StartPlace();
        }
    }

    // Move objects pre-place with mouse wheel
    public void OnPushPullObject(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0) return;
        if (!isPlaceMode && toPlace == null)
            return;

        float i = context.ReadValue<float>();
        targetProjectionDistance = Mathf.Clamp(targetProjectionDistance + (i / 2), minDistancePlace, maxDistancePlace);
    }

    // remove objects that player placed
    public void OnRemoveObject(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0) return;
        if (!hasGun || !player.isGrounded) { return; }
        if (context.performed)
        {
            if (isPlaceMode)
            {
                CancelPlace();
                return;
            }
            ClearAimOutline();
            DeleteMenuManager.instance.Toggle();
        }
    }

    // Rotate the object positive
    public void OnPlusIndex(InputAction.CallbackContext context)
    {
        if (!hasGun) { return; }
        if (DeleteMenuManager.IsOpen) return;
        if (context.started && !DialogueController.Instance.diaPanel.activeSelf)
        {
            NextObject();
        }
    }

    // Rotate the object negative
    public void OnMinusIndex(InputAction.CallbackContext context)
    {
        if (!hasGun) { return; }
        if (DeleteMenuManager.IsOpen) return;
        if (context.started && !DialogueController.Instance.diaPanel.activeSelf)
        {
            PreviousObject();
        }
    }
    // Displays the object in gun
    public void Display(GameObject display)
    {
        ObjectOutline oj = display.GetComponent<ObjectOutline>();
        if (oj != null)
        {
            oj.SetFlashing(false);
        }
        // Remove the outline material from the gun display
        foreach (Renderer renderer in display.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;

            if (materials.Length > 1)
            {
                Material[] normalMaterials = new Material[materials.Length - 1];

                for (int i = 0; i < normalMaterials.Length; i++)
                {
                    normalMaterials[i] = materials[i];
                }

                renderer.sharedMaterials = normalMaterials;
            }
        }

        // Disable the prefab's colliders
        foreach (Collider col in display.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        // Disable physics
        foreach (Rigidbody body in display.GetComponentsInChildren<Rigidbody>())
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        if (display.GetComponent<FanWind>())
        {
            display.GetComponent<FanWind>().StopSound();
        }

        // Disable prefab behaviours
        foreach (MonoBehaviour behaviour in display.GetComponentsInChildren<MonoBehaviour>())
        {
            behaviour.enabled = false;
        }

        // disable particles
        foreach (ParticleSystem ps in display.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.GetComponent<ParticleSystemRenderer>().enabled = false;
        }

        foreach (Transform trs in display.GetComponentsInChildren<Transform>())
        {
            trs.gameObject.layer = 8;
        }
    }
    public void BuildBudgetLines()
    {
        if (budgBar == null || linePrefab == null || maxBudget <= 0f) return;

        int needed = Mathf.Max(0, Mathf.CeilToInt(maxBudget) - 1);

        while (budgetLines.Count < needed)
        {
            Image img = Instantiate(linePrefab, budgBar);
            img.color = lineColor;
            budgetLines.Add(img.rectTransform);
        }

        for (int i = 0; i < budgetLines.Count; i++)
        {
            bool active = i < needed;
            budgetLines[i].gameObject.SetActive(active);
            if (!active) continue;

            float t = (i + 1) / maxBudget;

            RectTransform rt = budgetLines[i];
            rt.anchorMin = new Vector2(0.05f, t);
            rt.anchorMax = new Vector2(0.95f, t);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, lineThickness);
        }
    }


    void UpdateCostPreview()
    {
        bool placing = isPlaceMode && toPlace != null && savedObjects.Count > 0;
        float flash = (Mathf.Sin(Time.time * 5f) + 1f) * 0.5f;
        if (budgetPreview == null) return;
        budgetPreview.gameObject.SetActive(placing);
        if (!placing || maxBudget <= 0f) return;

        float from = Mathf.Clamp01(curBudget / maxBudget);
        float to = Mathf.Clamp01((curBudget + savedObjects[curObjIndex].cost) / maxBudget);

        budgetPreview.anchorMin = new Vector2(0f, from);
        budgetPreview.anchorMax = new Vector2(1f, to);
        budgetPreview.offsetMin = new Vector2(2f, 0f);
        budgetPreview.offsetMax = new Vector2(-2f, 0f);

        if (previewImage != null)
        {
            Color c = Color.black;
            c.a = Mathf.Lerp(0.25f, 1f, flash);
            previewImage.color = c;
        }
    }

    public void UpdateBudgetUI()
    {
        if (budgetBar == null || maxBudget <= 0f) return;
        float percent = Mathf.Clamp01(curBudget / maxBudget);
        budgetBar.size = percent;
        Image img = budgetBar.GetComponentInChildren<Image>();
        if (percent > 0.5f && percent < 0.75) img.color = Color.yellow;
        else if (percent < 0.5) img.color = Color.green;
        else if (percent > 0.75f) img.color = Color.red;
    }

    void ShowNotEnoughBudget()
    {
        if (TextManager.Instance != null && doneBudgetTutorial == false)
        {
            TextManager.Instance.DisplayText("You are out of budget, press middle click to view your placed items and then press left click to delete an object");
            StartCoroutine(TextManager.Instance.WaitForFade(10, 1));
            doneBudgetTutorial = true;
        }
        if (budgetShakeRoutine != null)
            StopCoroutine(budgetShakeRoutine);
        budgetShakeRoutine = StartCoroutine(BudgetShake());
    }

    IEnumerator BudgetShake()
    {
        shaking = true;
        RectTransform rt = (RectTransform)budgetBar.transform;
        Image[] imgs = budgetBar.GetComponentsInChildren<Image>(); // Get bar image
        Image img = imgs[1];

        UpdateBudgetUI();
        img.color = Color.Lerp(img.color, Color.red, 0.7f); // Change color

        float timed = 0f;
        while (timed < shakeDuration)
        {
            timed += Time.deltaTime;
            float going = timed / shakeDuration;
            float fade = 1f - going;

            Vector2 offset = Vector2.zero;
            float angle = 0f;
            angle = Mathf.Sin(going * Mathf.PI * 2f * 3f) * 7f * Mathf.Exp(-4f * going); // Change angle for shake
            offset.y = Mathf.Abs(Mathf.Sin(going * Mathf.PI * 2f * 3f)) * 0.4f * fade; // Change offset for shake
            rt.anchoredPosition = budgetBasePos + offset; // Set pos and orot to offset and angle
            rt.localRotation = budgetBaseRotation * Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }

        // Put everything back to the norm
        rt.anchoredPosition = budgetBasePos;
        rt.localRotation = budgetBaseRotation;
        rt.localScale = budgetBaseScale;
        img.color = Color.Lerp(img.color, Color.black, 1f);
        UpdateBudgetUI();
        shaking = false;
        budgetShakeRoutine = null;
    }

    bool TouchingNoBuildZone()
    {
        foreach (Collider mine in toPlace.GetComponentsInChildren<Collider>())
        {
            Bounds b = mine.bounds;
            if (Physics.CheckBox(b.center, b.extents, Quaternion.identity, noBuildZone, QueryTriggerInteraction.Collide))
                return true;
        }
        return false;
    }

    // Shows the object at place location before placement
    public void Preview(GameObject prev)
    {
        foreach (Collider col in prev.GetComponentsInChildren<Collider>())
        {
            if (col.isTrigger)
                col.enabled = false;

            col.isTrigger = true;
        }

        foreach (Rigidbody body in prev.GetComponentsInChildren<Rigidbody>())
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        if (prev.GetComponent<FanWind>())
        {
            prev.GetComponent<FanWind>().StopSound();
        }

        foreach (MonoBehaviour behaviour in prev.GetComponentsInChildren<MonoBehaviour>())
        {
            behaviour.enabled = false;
        }

        foreach (ParticleSystem ps in prev.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.GetComponent<ParticleSystemRenderer>().enabled = false;
        }

        previewRenderers = prev.GetComponentsInChildren<Renderer>();
        placementValid = true;
        placementWarning = false;

        // Remove the outline and apply the green material
        foreach (Renderer renderer in previewRenderers)
        {
            if (renderer is LineRenderer) continue;
            Material[] materials = renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = canBePlaced;
            }

            renderer.sharedMaterials = materials;
        }
    }

    // Update the prefab gun's UI
    public void UpdateDisplay()
    {
        displayIndex.text = savedObjects.Count == 0 ? "0/0" : curObjIndex + 1 + "/" + savedObjects.Count;
        if (displayedObject != null)
        {
            Destroy(displayedObject);
            displayedObject = null;
        }

        if (savedObjects.Count == 0) return;

        GenericObject OG = savedObjects[curObjIndex];
        displayedObject = Instantiate(OG.prefab, displayPoint);
        if (OG.cost == 1)
        {
            cost1.SetActive(true);
            cost2.SetActive(false);
        }
        else
        {
            cost2.SetActive(true);
            cost1.SetActive(false);
        }
        displayedObject.SetActive(true);
        displayedObject.transform.localPosition = Vector3.zero;
        displayedObject.transform.localRotation = Quaternion.identity;
        displayedObject.transform.localScale *= 0.5f;

        Display(displayedObject);
    }

    public void RestoreScannedObject(int id)
    {
        foreach (GenericObject obj in allObjects)
        {
            if (obj.id == id)
            {
                if (savedIDs.Contains(id))
                    return;

                savedObjects.Add(obj);
                savedIDs.Add(id);

                UpdateScannedObjects(id);
                UpdateDisplay();
                return;
            }
        }
    }
}

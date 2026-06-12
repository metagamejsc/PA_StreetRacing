using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class PoliceChaseSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/PoliceChaseHighway.unity";

    [MenuItem("Tools/Claude/Build Police Chase Highway Scene")]
    public static void Build()
    {
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/_Claude/Generated");

        Material roadMat = MakeMat("Chase_Asphalt", new Color(0.075f, 0.08f, 0.085f));
        Material laneMat = MakeMat("Chase_LaneMarker", new Color(1f, 0.86f, 0.25f));
        Material shoulderMat = MakeMat("Chase_Shoulder", new Color(0.14f, 0.14f, 0.13f));
        Material waterMat = MakeMat("Chase_Water", new Color(0f, 0.36f, 0.72f, 0.72f));
        Material grassMat = MakeMat("Chase_SideGround", new Color(0.12f, 0.28f, 0.13f));

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "PoliceChaseHighway";
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.68f, 0.72f, 0.78f);

        GameObject world = new GameObject("World");
        Transform roadRoot = Child(world.transform, "Highway_Runway");
        Transform trafficRoot = Child(world.transform, "Traffic_And_Containers");
        Transform policeRoot = Child(world.transform, "Police_Formation");
        Transform gameplayRoot = Child(world.transform, "Chase_Gameplay");

        CreateCube("Main_Asphalt_Track", new Vector3(0, -0.06f, 82), new Vector3(9.2f, 0.12f, 188), roadMat, roadRoot);
        CreateCube("Left_Shoulder", new Vector3(-6.5f, -0.08f, 82), new Vector3(4, 0.1f, 188), shoulderMat, roadRoot);
        CreateCube("Right_Shoulder", new Vector3(6.5f, -0.08f, 82), new Vector3(4, 0.1f, 188), shoulderMat, roadRoot);
        CreateCube("Left_Side_Ground", new Vector3(-12.5f, -0.15f, 82), new Vector3(8, 0.08f, 188), grassMat, roadRoot);
        CreateCube("Right_Side_Ground", new Vector3(12.5f, -0.15f, 82), new Vector3(8, 0.08f, 188), grassMat, roadRoot);

        for (int i = 0; i < 24; i++)
        {
            float z = -22 + i * 8f;
            CreateCube("LaneDash_L_" + i, new Vector3(-1.25f, 0.025f, z), new Vector3(0.12f, 0.04f, 3.2f), laneMat, roadRoot);
            CreateCube("LaneDash_R_" + i, new Vector3(1.25f, 0.025f, z), new Vector3(0.12f, 0.04f, 3.2f), laneMat, roadRoot);
        }

        CreateCube("Water_Under_Bridge_Gap", new Vector3(0, -3.2f, 178), new Vector3(28, 0.15f, 34), waterMat, roadRoot);
        GameObject ramp = CreateCube("Bridge_Ramp_Start", new Vector3(0, 0.35f, 157), new Vector3(9.2f, 0.22f, 12), roadMat, roadRoot);
        ramp.transform.eulerAngles = new Vector3(-4f, 0f, 0f);
        CreateCube("Bridge_Landing", new Vector3(0, 0.1f, 202), new Vector3(9.2f, 0.2f, 28), roadMat, roadRoot);
        GameObject fallEdge = new GameObject("Bridge_Fall_Edge");
        fallEdge.transform.SetParent(gameplayRoot);
        fallEdge.transform.position = new Vector3(0, 0, 166);

        GameObject player = InstantiatePrefab("Assets/_Claude/Player.prefab", "PlayerCar", new Vector3(0, 0.35f, 0), Vector3.zero, Vector3.one, gameplayRoot);
        EnsureBoxCollider(player, true, new Vector3(1.8f, 1.1f, 3.4f));
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body == null) body = player.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        PlayerChaseController playerController = player.GetComponent<PlayerChaseController>();
        if (playerController == null) playerController = player.AddComponent<PlayerChaseController>();
        playerController.forwardSpeed = 15f;
        playerController.laneCount = 3;
        playerController.startLane = 1;
        playerController.laneWidth = 2.5f;
        playerController.laneChangeSpeed = 10.5f;
        playerController.nitroSpeedBonus = 20f;

        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -1.6f : 1.6f;
            GameObject police = InstantiatePrefab("Assets/_Claude/police.prefab", "PoliceCar_" + (i + 1), new Vector3(x, 0.32f, -8 - i * 3), Vector3.zero, Vector3.one, policeRoot);
            PoliceChaser chaser = police.GetComponent<PoliceChaser>();
            if (chaser == null) chaser = police.AddComponent<PoliceChaser>();
            chaser.followLerp = 4f;
            chaser.swayAmplitude = 0.55f + i * 0.2f;
            chaser.swaySpeed = 1.4f + i * 0.25f;
            if (police.GetComponent<PoliceLightFlasher>() == null) police.AddComponent<PoliceLightFlasher>();
        }

        float[] lanes = { -2.5f, 0f, 2.5f };
        int[] lanePattern = { 1, 0, 2, 1, 0, 2, 1, 0, 2 };
        for (int i = 0; i < lanePattern.Length; i++)
        {
            int lane = lanePattern[i];
            float z = 20 + i * 12f;
            bool container = i % 3 == 1;
            string prefabPath = container ? "Assets/_Claude/doc.prefab" : "Assets/_Claude/traffic.prefab";
            GameObject obstacleObject = InstantiatePrefab(prefabPath, (container ? "Container_" : "TrafficCar_") + i, new Vector3(lanes[lane], 0.32f, z), Vector3.zero, Vector3.one, trafficRoot);
            EnsureBoxCollider(obstacleObject, false, new Vector3(1.8f, 1.2f, 3.2f));
            Obstacle obstacle = obstacleObject.GetComponent<Obstacle>();
            if (obstacle == null) obstacle = obstacleObject.AddComponent<Obstacle>();
            obstacle.type = container ? Obstacle.ObstacleType.Container : Obstacle.ObstacleType.Traffic;
            obstacle.moveSpeed = container ? 0f : 5f;
            obstacle.closeCallDistance = 1.9f;
        }

        GameObject roadblockZoneObject = new GameObject("RoadblockZone_Swipe_To_Gap");
        roadblockZoneObject.transform.SetParent(gameplayRoot);
        roadblockZoneObject.transform.position = new Vector3(0, 0.7f, 88);
        BoxCollider roadblockCollider = roadblockZoneObject.AddComponent<BoxCollider>();
        roadblockCollider.isTrigger = true;
        roadblockCollider.size = new Vector3(9.5f, 3f, 5f);
        RoadblockZone roadblockZone = roadblockZoneObject.AddComponent<RoadblockZone>();
        roadblockZone.gapLane = 1;
        roadblockZone.slowMoScale = 0.28f;
        roadblockZone.passDistance = 15f;

        CreateRoadblockTruck("Roadblock_Left", -2.5f, trafficRoot);
        CreateRoadblockTruck("Roadblock_Right", 2.5f, trafficRoot);

        GameObject bridgeZoneObject = new GameObject("BridgeZone_Hold_Nitro_Jump");
        bridgeZoneObject.transform.SetParent(gameplayRoot);
        bridgeZoneObject.transform.position = new Vector3(0, 0.7f, 148);
        BoxCollider bridgeCollider = bridgeZoneObject.AddComponent<BoxCollider>();
        bridgeCollider.isTrigger = true;
        bridgeCollider.size = new Vector3(9.5f, 3f, 5f);
        BridgeZone bridgeZone = bridgeZoneObject.AddComponent<BridgeZone>();
        bridgeZone.fallEdge = fallEdge.transform;
        bridgeZone.slowMoScale = 0.1f;
        bridgeZone.autoLaunchAfter = 3.25f;
        bridgeZone.jumpDistance = 48f;
        bridgeZone.jumpHeight = 7f;
        bridgeZone.jumpDuration = 1.65f;

        GameObject managerObject = new GameObject("ChaseGameManager");
        managerObject.transform.SetParent(gameplayRoot);
        ChaseGameManager manager = managerObject.AddComponent<ChaseGameManager>();
        manager.player = playerController;
        manager.startDelay = 0.35f;
        manager.showTutorialAtStart = true;
        manager.driftWindow = 0.8f;
        manager.escapeBonusEvery = 3;
        managerObject.AddComponent<SwipeInput>();

        ChaseCameraFollow cameraFollow = CreateCamera(player.transform);
        manager.cameraFollow = cameraFollow;
        CreateLight();
        CreateChaseUi();
        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("[PoliceChaseSceneBuilder] Built " + ScenePath);
    }

    private static void CreateRoadblockTruck(string name, float x, Transform parent)
    {
        GameObject truck = InstantiatePrefab("Assets/_Claude/roadblock.prefab", name, new Vector3(x, 0.32f, 100), new Vector3(0, 90f, 0), Vector3.one, parent);
        EnsureBoxCollider(truck, false, new Vector3(2.2f, 1.5f, 3.6f));
        Obstacle obstacle = truck.GetComponent<Obstacle>();
        if (obstacle == null) obstacle = truck.AddComponent<Obstacle>();
        obstacle.type = Obstacle.ObstacleType.RoadblockTruck;
        obstacle.moveSpeed = 0f;
    }

    private static ChaseCameraFollow CreateCamera(Transform player)
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 12f, -18.5f);
        cameraObject.transform.eulerAngles = new Vector3(60f, 0, 0);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 500f;
        ChaseCameraFollow follow = cameraObject.AddComponent<ChaseCameraFollow>();
        follow.target = player;
        follow.followLerp = 7f;
        follow.xFollowRatio = 0.35f;
        follow.yFollowRatio = 0.25f;
        follow.nitroFovBoost = 12f;
        return follow;
    }

    private static void CreateLight()
    {
        GameObject lightObject = new GameObject("Directional Light", typeof(Light));
        lightObject.transform.eulerAngles = new Vector3(50f, -30f, 0);
        Light light = lightObject.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
    }

    private static void CreateChaseUi()
    {
        GameObject canvasObject = new GameObject("ChaseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        ChaseUIManager ui = canvasObject.AddComponent<ChaseUIManager>();
        ui.popupDuration = 1.0f;
        ui.perfectDriftPopup = CreateText(canvasObject.transform, "PerfectDriftPopup", "PERFECT DRIFT", 72, new Color(1f, 0.87f, 0.1f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(900, 120), false).gameObject;
        ui.closeCallPopup = CreateText(canvasObject.transform, "CloseCallPopup", "CLOSE CALL", 72, new Color(0.25f, 0.95f, 1f), new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(900, 120), false).gameObject;
        ui.escapeBonusPopup = CreateText(canvasObject.transform, "EscapeBonusPopup", "ESCAPE BONUS", 72, new Color(0.2f, 1f, 0.3f), new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(900, 120), false).gameObject;
        ui.tooFastPopup = CreateText(canvasObject.transform, "TooFastPopup", "TOO FAST FOR COPS", 70, new Color(1f, 0.18f, 0.12f), new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(980, 130), false).gameObject;

        GameObject failedPanel = new GameObject("FailedPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        failedPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform failedTransform = failedPanel.GetComponent<RectTransform>();
        failedTransform.anchorMin = new Vector2(0.5f, 0.5f);
        failedTransform.anchorMax = new Vector2(0.5f, 0.5f);
        failedTransform.anchoredPosition = Vector2.zero;
        failedTransform.sizeDelta = new Vector2(760, 520);
        failedPanel.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.025f, 0.82f);
        CreateText(failedPanel.transform, "Title", "FAILED", 92, Color.white, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(680, 150), true);
        ui.retryButton = CreateButton(failedPanel.transform, "RetryButton", "RETRY", new Vector2(0, -120), new Vector2(360, 110));
        failedPanel.SetActive(false);
        ui.failedPopup = failedPanel;

        GameObject handRoot = new GameObject("TutorialHand", typeof(RectTransform));
        handRoot.transform.SetParent(canvasObject.transform, false);
        RectTransform handRootTransform = handRoot.GetComponent<RectTransform>();
        handRootTransform.anchorMin = new Vector2(0.5f, 0.28f);
        handRootTransform.anchorMax = new Vector2(0.5f, 0.28f);
        handRootTransform.anchoredPosition = Vector2.zero;
        handRootTransform.sizeDelta = new Vector2(260, 260);

        GameObject handIcon = new GameObject("HandIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handIcon.transform.SetParent(handRoot.transform, false);
        RectTransform iconTransform = handIcon.GetComponent<RectTransform>();
        iconTransform.anchorMin = new Vector2(0.5f, 0.5f);
        iconTransform.anchorMax = new Vector2(0.5f, 0.5f);
        iconTransform.anchoredPosition = Vector2.zero;
        iconTransform.sizeDelta = new Vector2(180, 180);
        Image handImage = handIcon.GetComponent<Image>();
        handImage.color = new Color(1f, 1f, 1f, 0.92f);
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GUI PRO Kit - Simple Casual/Sprite/Component/UI_Etc/Tutorial_Focus_Icon_Hand.png");
        if (sprite != null) handImage.sprite = sprite;
        TutorialHand hand = handRoot.AddComponent<TutorialHand>();
        hand.hand = iconTransform;
        hand.swipeOffset = 220f;
        hand.swipeCycle = 0.72f;
        ui.tutorialHand = hand;
    }

    private static void CreateEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        eventSystem.GetComponent<StandaloneInputModule>().forceModuleActive = true;
    }

    private static Text CreateText(Transform parent, string name, string value, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchored, Vector2 delta, bool active)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchored;
        rect.sizeDelta = delta;
        Text text = obj.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        obj.SetActive(active);
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchored, Vector2 delta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchored;
        rect.sizeDelta = delta;
        obj.GetComponent<Image>().color = new Color(1f, 0.78f, 0.12f, 0.96f);
        CreateText(obj.transform, "Label", label, 38, Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
        return obj.GetComponent<Button>();
    }

    private static Transform Child(Transform parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent);
        return child.transform;
    }

    private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        return obj;
    }

    private static GameObject InstantiatePrefab(string assetPath, string name, Vector3 position, Vector3 rotation, Vector3 scale, Transform parent)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        GameObject obj = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent);
        obj.transform.position = position;
        obj.transform.eulerAngles = rotation;
        obj.transform.localScale = scale;
        return obj;
    }

    private static void EnsureBoxCollider(GameObject obj, bool trigger, Vector3 fallbackSize)
    {
        BoxCollider collider = obj.GetComponent<BoxCollider>();
        if (collider == null) collider = obj.AddComponent<BoxCollider>();

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            collider.center = obj.transform.InverseTransformPoint(bounds.center);
            Vector3 lossy = obj.transform.lossyScale;
            collider.size = new Vector3(
                Mathf.Max(0.1f, bounds.size.x / Mathf.Max(0.001f, Mathf.Abs(lossy.x))),
                Mathf.Max(0.1f, bounds.size.y / Mathf.Max(0.001f, Mathf.Abs(lossy.y))),
                Mathf.Max(0.1f, bounds.size.z / Mathf.Max(0.001f, Mathf.Abs(lossy.z))));
        }
        else
        {
            collider.center = Vector3.zero;
            collider.size = fallbackSize;
        }

        collider.isTrigger = trigger;
    }

    private static Material MakeMat(string name, Color color)
    {
        string path = "Assets/_Claude/Generated/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Playworks/FlatColor");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        Shader unlit = Shader.Find("Playworks/FlatColor");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        if (unlit != null && material.shader != unlit) material.shader = unlit;

        material.color = color;
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}

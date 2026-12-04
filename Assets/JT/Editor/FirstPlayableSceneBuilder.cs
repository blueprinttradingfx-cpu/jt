using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using JT.Runtime.Board;
using JT.Runtime.Flow;
using JT.Runtime.Pieces;
using JT.Runtime.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace JT.EditorTools
{
    /// <summary>
    /// Creates a reproducible first-playable scene using Unity's own serializers.
    /// Run from Tools/Railey's Jigsaw Blocks/Create First Playable Scene.
    /// </summary>
    public static class FirstPlayableSceneBuilder
    {
        private const string ScenePath = "Assets/JT/Scenes/JT_FirstPlayable.unity";
        private const string PiecePrefabPath = "Assets/JT/Prefabs/PieceView.prefab";

        [MenuItem("Tools/Railey's Jigsaw Blocks/Validate First Playable Scene")]
        public static void ValidateFirstPlayableScene()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            GameObject root = GameObject.Find("GameRoot");
            if (root == null)
            {
                errors.Add("GameRoot was not found in the active scene.");
            }
            else
            {
                PuzzleLevelPresenter presenter = root.GetComponent<PuzzleLevelPresenter>();
                PuzzleGameFlow flow = root.GetComponent<PuzzleGameFlow>();
                ScreenFlowController screenFlow = root.GetComponent<ScreenFlowController>();
                MockupHudController hud = root.GetComponent<MockupHudController>();
                AndroidBackNavigationRelay back = root.GetComponent<AndroidBackNavigationRelay>();

                RequireComponent(presenter, "PuzzleLevelPresenter", errors);
                RequireComponent(flow, "PuzzleGameFlow", errors);
                RequireComponent(screenFlow, "ScreenFlowController", errors);
                RequireComponent(hud, "MockupHudController", errors);
                RequireComponent(back, "AndroidBackNavigationRelay", errors);
                if (back != null) RequireReference(back, "screenFlow", errors);

                Type playerInputType = Type.GetType(
                    "UnityEngine.InputSystem.PlayerInput, Unity.InputSystem");
                if (playerInputType == null)
                {
                    errors.Add("Input System PlayerInput type is unavailable.");
                }
                else
                {
                    Component playerInput = root.GetComponent(playerInputType);
                    bool hasBackAction = playerInput != null && HasInputAction(playerInput, "Back");
                    if (playerInput == null || !hasBackAction)
                    {
#if ENABLE_LEGACY_INPUT_MANAGER
                        warnings.Add("PlayerInput Back action is not configured. The current project also enables the legacy Input Manager and ScreenFlowController has an Escape fallback; verify the physical Android Back mapping on-device. Add a PlayerInput Back action before switching to Input System-only mode.");
#else
                        errors.Add(playerInput == null
                            ? "PlayerInput is missing from GameRoot; add it and assign an Input Action Asset containing a Back action."
                            : "PlayerInput has no Back action. Assign an Input Action Asset with an action named Back.");
#endif
                    }
                    else
                    {
                        warnings.Add("Confirm PlayerInput uses Invoke Unity Events and its Back performed event calls AndroidBackNavigationRelay.OnBackPerformed().");
                    }
                }

                if (presenter != null)
                {
                    RequireReference(presenter, "boardView", errors);
                    RequireReference(presenter, "coordinateAdapter", errors);
                    RequireReference(presenter, "boardViewportFitter", errors);
                    RequireReference(presenter, "trayLayout", errors);
                    RequireReference(presenter, "trayRoot", errors);
                    RequireReference(presenter, "piecePrefab", errors);
                    RequireReference(presenter, "canvas", errors);
                    BoardCoordinateAdapter adapter = GetReference<BoardCoordinateAdapter>(presenter, "coordinateAdapter");
                    if (adapter != null) RequireReference(adapter, "boardView", errors);
                    BoardViewportFitter fitter = GetReference<BoardViewportFitter>(presenter, "boardViewportFitter");
                    if (fitter != null)
                    {
                        RequireReference(fitter, "viewport", errors);
                        RequireReference(fitter, "boardView", errors);
                    }
                }

                if (flow != null) RequireReference(flow, "presenter", errors);

                if (screenFlow != null)
                {
                    string[] requiredGroups =
                    {
                        "homeScreen", "gameplayScreen", "dailyScreen", "ranksScreen", "shopScreen",
                        "pauseModal", "completeModal", "gameOverModal", "hardDialogModal",
                        "settingsModal", "removeAdsModal"
                    };
                    foreach (string field in requiredGroups)
                        RequireReference(screenFlow, field, errors);
                }

                if (hud != null)
                {
                    RequireReference(hud, "gameFlow", errors);
                    RequireReference(hud, "screenFlow", errors);
                    RequireReference(hud, "pauseButton", errors);
                    RequireReference(hud, "hintButton", errors);
                    RequireReference(hud, "noAdsButton", errors);
                }
            }

            GameObject piecePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePrefabPath);
            if (piecePrefab == null || piecePrefab.GetComponent<PieceView>() == null)
                errors.Add("PieceView prefab is missing or does not contain PieceView.");

            Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
            if (canvas == null)
                errors.Add("Canvas was not found.");
            else
            {
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler == null)
                    errors.Add("CanvasScaler is missing.");
                else if (scaler.referenceResolution != new Vector2(390f, 844f))
                    warnings.Add("CanvasScaler reference resolution is not 390 × 844.");
                if (canvas.GetComponent<GraphicRaycaster>() == null)
                    errors.Add("GraphicRaycaster is missing from Canvas.");
            }

            EventSystem eventSystem = UnityEngine.Object.FindObjectOfType<EventSystem>();
            if (eventSystem == null)
                errors.Add("EventSystem is missing.");
            else
            {
                Type inputModuleType = Type.GetType(
                    "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputModuleType == null)
                    errors.Add("Input System package is missing; install com.unity.inputsystem before validating this scene.");
                else if (eventSystem.GetComponent(inputModuleType) == null)
                    errors.Add("InputSystemUIInputModule is missing from EventSystem.");
                if (eventSystem.GetComponent<StandaloneInputModule>() != null)
                    errors.Add("StandaloneInputModule is not supported by the selected Input System-only baseline.");
            }

            string report = "Railey's Jigsaw Blocks scene validation: " + errors.Count + " error(s), " +
                warnings.Count + " warning(s).";
            if (errors.Count > 0)
            {
                Debug.LogError(report + "\n- " + string.Join("\n- ", errors));
            }
            else
            {
                Debug.Log(report);
            }

            if (warnings.Count > 0)
                Debug.LogWarning("Railey's Jigsaw Blocks scene validation warnings:\n- " + string.Join("\n- ", warnings));

            if (errors.Count == 0)
                EditorUtility.DisplayDialog("Railey's Jigsaw Blocks Scene Validation", report +
                    (warnings.Count > 0 ? "\nSee Console for warnings." : ""), "OK");
            else
                EditorUtility.DisplayDialog("Railey's Jigsaw Blocks Scene Validation", report +
                    "\nSee Console for details.", "OK");
        }

        private static bool HasInputAction(Component playerInput, string actionName)
        {
            PropertyInfo actionsProperty = playerInput.GetType().GetProperty(
                "actions", BindingFlags.Instance | BindingFlags.Public);
            object actions = actionsProperty != null ? actionsProperty.GetValue(playerInput) : null;
            if (actions == null) return false;

            MethodInfo findAction = actions.GetType().GetMethod(
                "FindAction", new[] { typeof(string), typeof(bool) });
            if (findAction == null) return false;

            return findAction.Invoke(actions, new object[] { actionName, false }) != null;
        }

        private static void RequireComponent(Component component, string label, List<string> errors)
        {
            if (component == null) errors.Add(label + " is missing from GameRoot.");
        }

        private static void RequireReference(UnityEngine.Object target, string propertyName, List<string> errors)
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
                errors.Add(target.GetType().Name + "." + propertyName + " is not assigned.");
        }

        private static T GetReference<T>(UnityEngine.Object target, string propertyName) where T : UnityEngine.Object
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(propertyName);
            return property != null ? property.objectReferenceValue as T : null;
        }

        [MenuItem("Tools/Railey's Jigsaw Blocks/Create First Playable Scene")]
        public static void CreateFirstPlayableScene()
        {
            Type inputModuleType = Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModuleType == null)
            {
                EditorUtility.DisplayDialog(
                    "Input System Required",
                    "Install com.unity.inputsystem and restart Unity before generating the first-playable scene. The project baseline does not use StandaloneInputModule.",
                    "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Create Railey's Jigsaw Blocks First Playable",
                    "This creates or replaces JT_FirstPlayable.unity and PieceView.prefab. Continue?",
                    "Create", "Cancel"))
                return;

            EnsureFolder("Assets/JT/Scenes");
            EnsureFolder("Assets/JT/Prefabs");

            GameObject piecePrefab = CreatePiecePrefab();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject gameRoot = new GameObject("GameRoot");
            PuzzleLevelPresenter presenter = gameRoot.AddComponent<PuzzleLevelPresenter>();
            PuzzleGameFlow gameFlow = gameRoot.AddComponent<PuzzleGameFlow>();
            ScreenFlowController screenFlow = gameRoot.AddComponent<ScreenFlowController>();
            MockupHudController hud = gameRoot.AddComponent<MockupHudController>();
            AndroidBackNavigationRelay backRelay = gameRoot.AddComponent<AndroidBackNavigationRelay>();

            Canvas canvas = CreateCanvas(out RectTransform canvasRect);
            CreateEventSystem();

            CanvasGroup home = CreateScreen(canvasRect, "HomeScreen");
            CanvasGroup gameplay = CreateScreen(canvasRect, "GameplayScreen");
            CanvasGroup daily = CreateScreen(canvasRect, "DailyScreen");
            CanvasGroup ranks = CreateScreen(canvasRect, "RanksScreen");
            CanvasGroup shop = CreateScreen(canvasRect, "ShopScreen");

            CanvasGroup pause = CreateScreen(canvasRect, "PauseModal");
            CanvasGroup complete = CreateScreen(canvasRect, "CompleteModal");
            CanvasGroup gameOver = CreateScreen(canvasRect, "GameOverModal");
            CanvasGroup hardDialog = CreateScreen(canvasRect, "HardDialogModal");
            CanvasGroup settings = CreateScreen(canvasRect, "SettingsModal");
            CanvasGroup removeAds = CreateScreen(canvasRect, "RemoveAdsModal");

            Image gameplayBackground = CreateImage("GameplayBackground", gameplay.transform, new Color(0.78f, 0.94f, 0.93f, 1f));
            Stretch((RectTransform)gameplayBackground.transform);
            SafeAreaFitter safeArea = CreateSafeArea(gameplay.transform);
            Text levelLabel = CreateText("LevelLabel", safeArea.transform, "LEVEL 11", 22,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f),
                new Vector2(220f, 42f), TextAnchor.MiddleCenter);
            Text currencyLabel = CreateText("CurrencyLabel", safeArea.transform, "655", 18,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f),
                new Vector2(76f, 40f), TextAnchor.MiddleRight);

            Button profileButton = CreateButton("ProfileButton", safeArea.transform, "PROFILE",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -24f),
                new Vector2(84f, 42f), new Color(0.18f, 0.24f, 0.55f));
            Button pauseButton = CreateButton("PauseButton", safeArea.transform, "PAUSE",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -76f),
                new Vector2(84f, 42f), new Color(0.25f, 0.36f, 0.78f));

            RectTransform progressRoot = CreateRect("ProgressStrip", safeArea.transform);
            SetRect(progressRoot, new Vector2(0.12f, 1f), new Vector2(0.88f, 1f),
                new Vector2(0f, -112f), new Vector2(0f, 42f));
            Text[] progressLabels = new Text[4];
            Image[] progressNodes = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 72f;
                GameObject nodeObject = new GameObject("ProgressNode_" + i,
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                nodeObject.transform.SetParent(progressRoot, false);
                RectTransform nodeRect = (RectTransform)nodeObject.transform;
                nodeRect.anchorMin = nodeRect.anchorMax = new Vector2(0.5f, 0.5f);
                nodeRect.pivot = new Vector2(0.5f, 0.5f);
                nodeRect.anchoredPosition = new Vector2(x, 0f);
                nodeRect.sizeDelta = new Vector2(28f, 28f);
                Image nodeImage = nodeObject.GetComponent<Image>();
                nodeImage.color = i == 0 ? new Color(1f, 0.78f, 0.22f) : new Color(0.18f, 0.23f, 0.56f);
                nodeImage.raycastTarget = false;
                progressNodes[i] = nodeImage;
                progressLabels[i] = CreateText("LevelNumber", nodeRect, (11 + i).ToString(), 12,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(34f, 24f), TextAnchor.MiddleCenter);
            }

            RectTransform boardViewport = CreateRect("BoardViewport", safeArea.transform);
            SetRect(boardViewport, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.72f),
                Vector2.zero, Vector2.zero);
            Image boardViewportImage = boardViewport.gameObject.AddComponent<Image>();
            boardViewportImage.color = new Color(0.05f, 0.07f, 0.22f, 0.01f);
            boardViewportImage.raycastTarget = false;

            RectTransform boardRoot = CreateRect("BoardRoot", boardViewport);
            boardRoot.anchorMin = boardRoot.anchorMax = new Vector2(0.5f, 0.5f);
            boardRoot.pivot = new Vector2(0.5f, 0.5f);
            boardRoot.anchoredPosition = Vector2.zero;
            BoardView boardView = boardRoot.gameObject.AddComponent<BoardView>();

            BoardViewportFitter boardFitter = boardViewport.gameObject.AddComponent<BoardViewportFitter>();
            SetReference(boardFitter, "viewport", boardViewport);
            SetReference(boardFitter, "boardView", boardView);

            RectTransform trayRoot = CreateRect("PieceTray", safeArea.transform);
            SetRect(trayRoot, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.25f),
                Vector2.zero, Vector2.zero);
            Image trayBackground = trayRoot.gameObject.AddComponent<Image>();
            trayBackground.color = new Color(0.12f, 0.17f, 0.43f, 0.82f);
            trayBackground.raycastTarget = false;
            PieceTrayLayout trayLayout = trayRoot.gameObject.AddComponent<PieceTrayLayout>();

            Button noAdsButton = CreateButton("NoAdsButton", safeArea.transform, "REMOVE ADS",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 22f),
                new Vector2(112f, 42f), new Color(0.31f, 0.24f, 0.66f));
            Button hintButton = CreateButton("HintButton", safeArea.transform, "HINT",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 22f),
                new Vector2(96f, 42f), new Color(0.91f, 0.67f, 0.19f));
            Text hintCount = CreateText("HintCount", hintButton.transform, "1", 13,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -2f),
                new Vector2(20f, 18f), TextAnchor.MiddleCenter);


            GameObject bannerReservation = new GameObject("BannerReservation", typeof(RectTransform));
            bannerReservation.transform.SetParent(safeArea.transform, false);
            RectTransform bannerRect = (RectTransform)bannerReservation.transform;
            SetRect(bannerRect, new Vector2(0.18f, 0f), new Vector2(0.82f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 50f));
            bannerReservation.SetActive(false);

            BoardCoordinateAdapter coordinateAdapter = gameRoot.AddComponent<BoardCoordinateAdapter>();
            SetReference(coordinateAdapter, "boardView", boardView);

            SetReference(presenter, "boardView", boardView);
            SetReference(presenter, "coordinateAdapter", coordinateAdapter);
            SetReference(presenter, "boardViewportFitter", boardFitter);
            SetReference(presenter, "trayLayout", trayLayout);
            SetReference(presenter, "trayRoot", trayRoot);
            SetReference(presenter, "piecePrefab", piecePrefab.GetComponent<PieceView>());
            SetReference(presenter, "canvas", canvas);

            SetReference(gameFlow, "presenter", presenter);
            SetReference(gameFlow, "levelLabel", levelLabel);

            SetReference(screenFlow, "gameFlow", gameFlow);
            SetReference(screenFlow, "homeScreen", home);
            SetReference(screenFlow, "gameplayScreen", gameplay);
            SetReference(screenFlow, "dailyScreen", daily);
            SetReference(screenFlow, "ranksScreen", ranks);
            SetReference(screenFlow, "shopScreen", shop);
            SetReference(screenFlow, "pauseModal", pause);
            SetReference(screenFlow, "completeModal", complete);
            SetReference(screenFlow, "gameOverModal", gameOver);
            SetReference(screenFlow, "hardDialogModal", hardDialog);
            SetReference(screenFlow, "settingsModal", settings);
            SetReference(screenFlow, "removeAdsModal", removeAds);

            SetReference(hud, "gameFlow", gameFlow);
            SetReference(hud, "screenFlow", screenFlow);
            SetReference(hud, "levelLabel", levelLabel);
            SetReference(hud, "currencyLabel", currencyLabel);
            SetReference(hud, "profileButton", profileButton);
            SetReference(hud, "pauseButton", pauseButton);
            SetReference(hud, "noAdsButton", noAdsButton);
            SetReference(hud, "hintButton", hintButton);
            SetReference(hud, "hintCountLabel", hintCount);
            SetReferenceArray(hud, "progressLevelLabels", progressLabels);
            SetReferenceArray(hud, "progressNodeImages", progressNodes);
            SetReference(hud, "bannerReservation", bannerReservation);

            SetReference(backRelay, "screenFlow", screenFlow);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = gameRoot;
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
            Debug.Log("Railey's Jigsaw Blocks first-playable scene created. Add PlayerInput, configure its Back action and relay event, then run Tools/Railey's Jigsaw Blocks/Validate First Playable Scene.");
        }

        private static GameObject CreatePiecePrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePrefabPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(PiecePrefabPath);

            GameObject root = new GameObject("PieceView", typeof(RectTransform));
            RectTransform rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(120f, 120f);
            root.AddComponent<PieceView>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PiecePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Canvas CreateCanvas(out RectTransform rect)
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390f, 844f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            rect = (RectTransform)canvasObject.transform;
            return canvas;
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Type inputModule = Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModule == null)
                throw new InvalidOperationException(
                    "InputSystemUIInputModule is unavailable. Install com.unity.inputsystem before creating the scene.");

            eventSystemObject.AddComponent(inputModule);
        }

        private static CanvasGroup CreateScreen(RectTransform parent, string name)
        {
            GameObject screen = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            screen.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)screen.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            CanvasGroup group = screen.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        private static SafeAreaFitter CreateSafeArea(Transform parent)
        {
            GameObject root = new GameObject("SafeAreaRoot", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return root.AddComponent<SafeAreaFitter>();
        }

        private static Button CreateButton(string name, Transform parent, string caption,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Color color)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)buttonObject.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            image.color = color;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            Text label = CreateText("Label", buttonObject.transform, caption, 14,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                size, TextAnchor.MiddleCenter);
            UiFont.Apply(label, null, FontStyle.Bold);
            return button;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)textObject.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text = textObject.GetComponent<Text>();
            UiFont.Apply(text, null, FontStyle.Normal);
            text.fontSize = fontSize;
            text.text = value;
            text.color = Color.white;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            GameObject imageObject = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException(target.GetType().Name + " has no serialized field '" + propertyName + "'.");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetReferenceArray(UnityEngine.Object target, string propertyName, UnityEngine.Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
                throw new InvalidOperationException(target.GetType().Name + " has no serialized array '" + propertyName + "'.");
            property.arraySize = values != null ? values.Length : 0;
            for (int i = 0; i < property.arraySize; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
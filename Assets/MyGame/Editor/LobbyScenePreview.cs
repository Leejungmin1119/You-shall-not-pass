using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[InitializeOnLoad]
internal static class LobbyScenePreview
{
    private const string LobbyPath = "Assets/Scenes/LobbyScene.unity";
    private const string MenuPath = "Tools/Lobby/Show Start Screen Preview";
    private const string SessionKey = "Capstone.LobbyStartScreenPreview";
    private const string PreviewName = "capstoneLobbyStartScreen";
    private static CapstoneLobbyUI lobby;

    static LobbyScenePreview()
    {
        SceneView.duringSceneGui += UpdatePreview;
        EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Release();
        EditorSceneManager.sceneClosing += (scene, _) =>
        {
            if (lobby != null && lobby.gameObject.scene == scene) Release();
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Release();
            if (state == PlayModeStateChange.EnteredEditMode) SceneView.RepaintAll();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Release;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        bool enabled = !SessionState.GetBool(SessionKey, true);
        SessionState.SetBool(SessionKey, enabled);
        if (!enabled) Release();
        SceneView.RepaintAll();
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateToggle()
    {
        Menu.SetChecked(MenuPath, SessionState.GetBool(SessionKey, true));
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path == LobbyPath;
    }

    private static bool ShouldShowPreview()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
            SessionState.GetBool(SessionKey, true) &&
            SceneManager.GetActiveScene().path == LobbyPath &&
            PrefabStageUtility.GetCurrentPrefabStage() == null;
    }

    private static void UpdatePreview(SceneView view)
    {
        if (Event.current.type != EventType.Repaint) return;
        VisualElement root = view.rootVisualElement;
        if (ShouldShowPreview() != (root.Q(PreviewName) != null))
            root.schedule.Execute(() => SetUpPreview(root));
    }

    private static void SetUpPreview(VisualElement root)
    {
        VisualElement existingPreview = root.Q(PreviewName);
        if (!ShouldShowPreview())
        {
            existingPreview?.RemoveFromHierarchy();
            return;
        }
        if (existingPreview != null) return;

        var preview = new IMGUIContainer { name = PreviewName };
        preview.StretchToParentSize();
        preview.style.overflow = Overflow.Hidden;
        preview.onGUIHandler = () => DrawPreview(preview.contentRect);
        root.Add(preview);
    }

    private static void DrawPreview(Rect viewport)
    {
        if (Event.current.type != EventType.Repaint || !ShouldShowPreview() ||
            viewport.width <= 0 || viewport.height <= 0)
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (lobby == null)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                lobby = root.GetComponentInChildren<CapstoneLobbyUI>();
                if (lobby != null) break;
            }
        }
        if (lobby != null && lobby.isActiveAndEnabled)
            lobby.DrawScenePreview(viewport);
    }

    private static void Release()
    {
        foreach (SceneView view in SceneView.sceneViews)
            view.rootVisualElement.Q(PreviewName)?.RemoveFromHierarchy();
        if (lobby != null) lobby.ReleaseScenePreview();
        lobby = null;
    }
}

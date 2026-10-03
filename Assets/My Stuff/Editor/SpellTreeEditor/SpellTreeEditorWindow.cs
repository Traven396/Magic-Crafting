using AgeOfEnlightenment.Spellcasting;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Edits exactly one SpellDefinitionSO at a time. Each activation route is shown
/// as a tab because every route owns an independent RouteStep tree.
/// </summary>
public class SpellTreeEditorWindow : EditorWindow
{
    private const string WindowTitle = "Spell Route Editor";

    private SpellDefinitionSO currentSpell;
    private SerializedSpellDefinition serializer;
    private VisualElement routeTabs;
    private VisualElement graphContainer;
    private SpellRouteInspectorView inspectorView;
    private SpellRouteGraphView graphView;
    private int selectedRouteIndex = -1;
    private bool rebuildQueued;

    [MenuItem("Window/Spellcasting/Spell Route Editor")]
    public static void OpenEmptyWindow()
    {
        SpellTreeEditorWindow window = GetWindow<SpellTreeEditorWindow>();
        window.titleContent = new GUIContent(WindowTitle);
        window.minSize = new Vector2(900, 600);

        if (Selection.activeObject is SpellDefinitionSO spell)
        {
            window.OpenSpell(spell);
        }
    }

    public static void OpenWindow(SpellDefinitionSO spell)
    {
        SpellTreeEditorWindow window = GetWindow<SpellTreeEditorWindow>();
        window.titleContent = new GUIContent(WindowTitle);
        window.minSize = new Vector2(900, 600);
        window.OpenSpell(spell);
    }

    [OnOpenAsset]
    public static bool OnOpenAsset(int instanceId, int line)
    {
        if (EditorUtility.InstanceIDToObject(instanceId) is not SpellDefinitionSO spell)
        {
            return false;
        }

        OpenWindow(spell);
        return true;
    }

    private void CreateGUI()
    {
        titleContent = new GUIContent(WindowTitle);
        minSize = new Vector2(900, 600);

        rootVisualElement.Clear();
        rootVisualElement.style.flexDirection = FlexDirection.Column;

        routeTabs = new VisualElement();
        routeTabs.style.flexDirection = FlexDirection.Row;
        routeTabs.style.backgroundColor = new Color(0.16f, 0.16f, 0.16f);
        routeTabs.style.paddingLeft = 4;
        routeTabs.style.paddingRight = 4;
        routeTabs.style.paddingTop = 3;
        routeTabs.style.paddingBottom = 3;
        routeTabs.style.flexShrink = 0;
        rootVisualElement.Add(routeTabs);

        VisualElement content = new VisualElement();
        content.style.flexGrow = 1;
        content.style.flexDirection = FlexDirection.Row;
        rootVisualElement.Add(content);

        graphContainer = new VisualElement();
        graphContainer.style.flexGrow = 1;
        graphContainer.style.minWidth = 400;
        content.Add(graphContainer);

        inspectorView = new SpellRouteInspectorView();
        inspectorView.style.width = 340;
        inspectorView.style.minWidth = 280;
        inspectorView.style.borderLeftWidth = 1;
        inspectorView.style.borderLeftColor = new Color(0.16f, 0.16f, 0.16f);
        inspectorView.NodeChanged += QueueRouteRebuild;
        content.Add(inspectorView);

        if (currentSpell != null)
        {
            BuildRouteTabs();
        }
        else
        {
            ShowEmptyState("Select a SpellDefinition asset and click Open Spell Route Editor.");
        }
    }

    private void OnEnable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
        SaveCurrentSpell();
    }

    private void OnUndoRedo()
    {
        if (serializer == null || selectedRouteIndex < 0)
        {
            return;
        }

        serializer.Update();
        QueueRouteRebuild();
    }

    private void OpenSpell(SpellDefinitionSO spell)
    {
        if (spell == null)
        {
            return;
        }

        // A window is intentionally a one-spell workspace. Saving before clearing
        // means opening another asset cannot leave changes in the previous graph.
        if (currentSpell != null && currentSpell != spell)
        {
            SaveCurrentSpell();
        }

        currentSpell = spell;
        serializer = new SerializedSpellDefinition(spell);
        selectedRouteIndex = -1;

        if (rootVisualElement.panel != null)
        {
            BuildRouteTabs();
        }
    }

    private void SaveCurrentSpell()
    {
        if (serializer == null || currentSpell == null)
        {
            return;
        }

        serializer.ApplyModifiedProperties();
        if (EditorUtility.IsDirty(currentSpell))
        {
            EditorUtility.SetDirty(currentSpell);
            AssetDatabase.SaveAssets();
        }
    }

    private void BuildRouteTabs()
    {
        if (routeTabs == null || graphContainer == null)
        {
            return;
        }

        routeTabs.Clear();
        graphContainer.Clear();
        inspectorView?.ClearView();
        graphView = null;

        if (currentSpell == null || serializer == null)
        {
            ShowEmptyState("No SpellDefinition is open.");
            return;
        }

        serializer.Update();
        int routeCount = serializer.RouteCount;
        for (int i = 0; i < routeCount; i++)
        {
            int routeIndex = i;
            string routeName = serializer.GetRouteName(i);
            Button tab = new Button(() =>
            {
                SelectRoute(routeIndex);
            })
            {
                text = string.IsNullOrWhiteSpace(routeName) ? $"Route {i + 1}" : routeName,
            };
            tab.style.marginRight = 3;
            if (i == selectedRouteIndex)
            {
                tab.style.backgroundColor = new Color(0.24f, 0.42f, 0.62f);
            }
            routeTabs.Add(tab);
        }

        VisualElement spacer = new VisualElement();
        spacer.style.flexGrow = 1;
        routeTabs.Add(spacer);
        routeTabs.Add(new Button(AddRoute) { text = "+ Route", tooltip = "Add an activation route" });

        if (routeCount == 0)
        {
            ShowEmptyState("This spell has no activation routes. Add one with + Route.");
            return;
        }

        int routeToOpen = Mathf.Clamp(selectedRouteIndex, 0, routeCount - 1);
        SelectRoute(routeToOpen, false);
    }

    private void SelectRoute(int routeIndex, bool rebuildTabs = true)
    {
        if (serializer == null || routeIndex < 0 || routeIndex >= serializer.RouteCount)
        {
            return;
        }

        selectedRouteIndex = routeIndex;
        if (rebuildTabs)
        {
            BuildRouteTabs();
            return;
        }

        graphContainer.Clear();
        inspectorView.ClearView();

        SerializedProperty routeProperty = serializer.GetRouteProperty(routeIndex);
        if (routeProperty == null)
        {
            ShowEmptyState("The selected route could not be serialized.");
            return;
        }

        serializer.EnsureTerminalFlags(routeIndex, false);
        serializer.Update();

        graphView = new SpellRouteGraphView(serializer, routeIndex, routeProperty);
        graphView.style.flexGrow = 1;
        graphView.NodeSelected += OnNodeSelected;
        graphView.GraphChanged += QueueRouteRebuild;
        graphContainer.Add(graphView);
        graphView.PopulateView();
    }

    private void AddRoute()
    {
        serializer.AddRoute();
        selectedRouteIndex = serializer.RouteCount - 1;
        BuildRouteTabs();
    }

    private void OnNodeSelected(SpellRouteNodeView node)
    {
        if (node == null)
        {
            inspectorView.ClearView();
            return;
        }

        inspectorView.ShowNode(serializer, node.Step, node.StepProperty, selectedRouteIndex);
    }

    private void QueueRouteRebuild()
    {
        if (rebuildQueued || graphView == null)
        {
            return;
        }

        rebuildQueued = true;
        EditorApplication.delayCall += () =>
        {
            rebuildQueued = false;
            if (this == null || serializer == null || selectedRouteIndex < 0)
            {
                return;
            }

            SelectRoute(selectedRouteIndex, false);
        };
    }

    private void ShowEmptyState(string message)
    {
        if (graphContainer == null)
        {
            return;
        }

        graphContainer.Clear();
        Label label = new Label(message);
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.flexGrow = 1;
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.color = new Color(0.72f, 0.72f, 0.72f);
        graphContainer.Add(label);
    }
}

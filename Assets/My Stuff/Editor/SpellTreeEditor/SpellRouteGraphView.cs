using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AgeOfEnlightenment.Spellcasting;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// GraphView projection of one SpellActivationRoute. The graph is a view of the
/// serialized RouteStep hierarchy; no editor-only node data is added to the
/// spellcasting runtime classes.
/// </summary>
public class SpellRouteGraphView : GraphView
{
    private readonly SerializedSpellDefinition serializer;
    private readonly int routeIndex;
    private readonly Dictionary<RouteStep, SpellRouteNodeView> nodeViews = new Dictionary<RouteStep, SpellRouteNodeView>();
    private readonly Dictionary<RouteStep, RouteStep> parents = new Dictionary<RouteStep, RouteStep>();
    private bool rebuilding;

    public event Action<SpellRouteNodeView> NodeSelected;
    public event Action GraphChanged;

    protected override bool canDeleteSelection => true;

    public SpellRouteGraphView(SerializedSpellDefinition serializer, int routeIndex, SerializedProperty routeProperty)
    {
        this.serializer = serializer;
        this.routeIndex = routeIndex;

        Insert(0, new GridBackground());
        this.AddManipulator(new ContentZoomer());
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        graphViewChanged += OnGraphViewChanged;
    }

    public void PopulateView()
    {
        rebuilding = true;
        DeleteElements(graphElements.ToList());
        nodeViews.Clear();
        parents.Clear();
        rebuilding = false;

        SerializedProperty firstStepProperty = serializer.GetFirstStepProperty(routeIndex);
        SpellActivationRoute route = serializer.Spell.ActivationRoutes[routeIndex];
        if (route == null || route.FirstStep == null || firstStepProperty == null)
        {
            ShowCreateFirstStepButton();
            return;
        }

        CreateNodeTree(route.FirstStep, firstStepProperty, null, 0, 0, new HashSet<RouteStep>());
        CreateEdges();
        FrameAll();
    }

    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        return ports.ToList().Where(port =>
            port.direction != startPort.direction &&
            port.node != startPort.node &&
            port.node is SpellRouteNodeView).ToList();
    }

    public void AddChild(SpellRouteNodeView parent)
    {
        if (parent == null)
        {
            return;
        }

        serializer.AddChild(parent.Step);
        GraphChanged?.Invoke();
    }

    public void NotifyNodeSelected(SpellRouteNodeView node)
    {
        NodeSelected?.Invoke(node);
    }

    public void DeleteStep(SpellRouteNodeView node)
    {
        if (node == null)
        {
            return;
        }

        serializer.RemoveStep(routeIndex, node.Step);
        NodeSelected?.Invoke(null);
        GraphChanged?.Invoke();
    }

    public void SaveNodePosition(SpellRouteNodeView node, Vector2 position)
    {
        if (node?.StepProperty == null)
        {
            return;
        }

        SpellRouteNodePositions.Set(serializer.Spell, node.StepProperty.propertyPath, position);
    }

    public Vector2 GetNodePosition(SerializedProperty stepProperty, int depth, int order)
    {
        if (stepProperty != null && SpellRouteNodePositions.TryGet(serializer.Spell, stepProperty.propertyPath, out Vector2 savedPosition))
        {
            return savedPosition;
        }

        return new Vector2(80 + (order * 260), 100 + (depth * 180));
    }

    private void ShowCreateFirstStepButton()
    {
        Button create = new Button(() =>
        {
            serializer.CreateFirstStep(routeIndex);
            GraphChanged?.Invoke();
        })
        {
            text = "Create First Route Step",
        };
        create.style.position = Position.Absolute;
        create.style.left = 40;
        create.style.top = 40;
        Add(create);
    }

    private void CreateNodeTree(
        RouteStep step,
        SerializedProperty stepProperty,
        RouteStep parent,
        int depth,
        int order,
        HashSet<RouteStep> visited)
    {
        if (step == null || !visited.Add(step))
        {
            return;
        }

        SpellRouteNodeView node = new SpellRouteNodeView(this, step, stepProperty, parent == null);
        node.SetPosition(new Rect(GetNodePosition(stepProperty, depth, order), SpellRouteNodeView.DefaultSize));
        AddElement(node);
        nodeViews.Add(step, node);
        if (parent != null)
        {
            parents[step] = parent;
        }

        SerializedProperty nextSteps = stepProperty.FindPropertyRelative("_nextSteps");
        List<RouteStep> children = step.NextStepsInternal();
        for (int i = 0; i < children.Count; i++)
        {
            SerializedProperty childProperty = nextSteps != null && i < nextSteps.arraySize
                ? nextSteps.GetArrayElementAtIndex(i)
                : null;
            CreateNodeTree(children[i], childProperty, step, depth + 1, order + i, visited);
        }
    }

    private void CreateEdges()
    {
        foreach (KeyValuePair<RouteStep, RouteStep> pair in parents)
        {
            if (!nodeViews.TryGetValue(pair.Key, out SpellRouteNodeView child) ||
                !nodeViews.TryGetValue(pair.Value, out SpellRouteNodeView parent))
            {
                continue;
            }

            Edge edge = parent.Output.ConnectTo(child.Input);
            AddElement(edge);
        }
    }

    private GraphViewChange OnGraphViewChanged(GraphViewChange change)
    {
        if (rebuilding)
        {
            return change;
        }

        bool changed = false;
        HashSet<SpellRouteNodeView> deletedNodes = new HashSet<SpellRouteNodeView>();
        if (change.elementsToRemove != null)
        {
            foreach (SpellRouteNodeView node in change.elementsToRemove.OfType<SpellRouteNodeView>())
            {
                deletedNodes.Add(node);
            }

            foreach (Edge edge in change.elementsToRemove.OfType<Edge>())
            {
                SpellRouteNodeView parent = edge.output?.node as SpellRouteNodeView;
                SpellRouteNodeView child = edge.input?.node as SpellRouteNodeView;
                if (parent == null || child == null || deletedNodes.Contains(child))
                {
                    continue;
                }

                serializer.Disconnect(parent.Step, child.Step);
                changed = true;
            }

            // Removing a parent removes its complete serialized subtree. Skip any
            // selected descendant because it is already being removed with it.
            foreach (SpellRouteNodeView node in deletedNodes)
            {
                if (parents.TryGetValue(node.Step, out RouteStep parentStep) &&
                    nodeViews.TryGetValue(parentStep, out SpellRouteNodeView parentNode) &&
                    deletedNodes.Contains(parentNode))
                {
                    continue;
                }

                serializer.RemoveStep(routeIndex, node.Step);
                changed = true;
            }
        }

        if (change.edgesToCreate != null)
        {
            List<Edge> rejectedEdges = new List<Edge>();
            foreach (Edge edge in change.edgesToCreate)
            {
                SpellRouteNodeView parent = edge.output?.node as SpellRouteNodeView;
                SpellRouteNodeView child = edge.input?.node as SpellRouteNodeView;
                if (parent != null && child != null && serializer.Connect(routeIndex, parent.Step, child.Step))
                {
                    changed = true;
                }
                else
                {
                    // Keep the view and serialized tree in lockstep when a user
                    // attempts a cycle or tries to parent the route's root node.
                    rejectedEdges.Add(edge);
                }
            }

            foreach (Edge rejectedEdge in rejectedEdges)
            {
                change.edgesToCreate.Remove(rejectedEdge);
            }
        }

        if (changed)
        {
            NodeSelected?.Invoke(null);
            GraphChanged?.Invoke();
        }

        return change;
    }
}

/// <summary>
/// Position data is deliberately editor-only: changing node layout does not
/// modify SpellDefinitionSO or its runtime serialization format.
/// </summary>
internal static class SpellRouteNodePositions
{
    private const string KeyPrefix = "AgeOfEnlightenment.SpellRouteEditor.Position.";

    public static bool TryGet(SpellDefinitionSO spell, string propertyPath, out Vector2 position)
    {
        string key = GetKey(spell, propertyPath);
        if (!EditorPrefs.HasKey(key))
        {
            position = default;
            return false;
        }

        string[] parts = EditorPrefs.GetString(key).Split('|');
        if (parts.Length == 2 &&
            float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
            float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
        {
            position = new Vector2(x, y);
            return true;
        }

        position = default;
        return false;
    }

    public static void Set(SpellDefinitionSO spell, string propertyPath, Vector2 position)
    {
        string value = string.Format(CultureInfo.InvariantCulture, "{0}|{1}", position.x, position.y);
        EditorPrefs.SetString(GetKey(spell, propertyPath), value);
    }

    private static string GetKey(SpellDefinitionSO spell, string propertyPath)
    {
        string path = AssetDatabase.GetAssetPath(spell);
        string guid = string.IsNullOrEmpty(path) ? spell.GetInstanceID().ToString(CultureInfo.InvariantCulture) : AssetDatabase.AssetPathToGUID(path);
        return KeyPrefix + guid + "." + propertyPath;
    }
}

using System.Collections.Generic;
using System.Reflection;
using AgeOfEnlightenment.Spellcasting;
using UnityEditor;

/// <summary>
/// Serialization and topology helpers for the editor. RouteStep is stored as a
/// normal serializable class (not a ScriptableObject or SerializeReference), so
/// structural edits are performed against the owning spell asset and recorded
/// as a single Unity undo operation.
/// </summary>
public sealed class SerializedSpellDefinition
{
    private const string ActivationRoutesProperty = "_ActivationRoutes";
    private const string RouteNameProperty = "_name";
    private const string FirstStepProperty = "_firstStep";
    private const string NextStepsProperty = "_nextSteps";
    private const string FinalStepProperty = "_finalStep";

    private static readonly BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo RoutesField = typeof(SpellDefinitionSO).GetField(ActivationRoutesProperty, InstanceFields);
    private static readonly FieldInfo RouteNameField = typeof(SpellActivationRoute).GetField(RouteNameProperty, InstanceFields);
    private static readonly FieldInfo RouteFirstStepField = typeof(SpellActivationRoute).GetField(FirstStepProperty, InstanceFields);
    private static readonly FieldInfo StepNextStepsField = typeof(RouteStep).GetField(NextStepsProperty, InstanceFields);
    private static readonly FieldInfo StepFinalStepField = typeof(RouteStep).GetField(FinalStepProperty, InstanceFields);
    private static readonly FieldInfo StepNameField = typeof(RouteStep).GetField("_name", InstanceFields);
    private static readonly FieldInfo RequiredButtonsField = typeof(RouteStep).GetField("RequiredButtonsToBeHeld", InstanceFields);
    private static readonly FieldInfo StartedActionsField = typeof(RouteStep).GetField("_onStartedActions", InstanceFields);
    private static readonly FieldInfo CompletionActionsField = typeof(RouteStep).GetField("_onCompletionActions", InstanceFields);

    public readonly SerializedObject SerializedObject;
    public readonly SpellDefinitionSO Spell;

    public SerializedSpellDefinition(SpellDefinitionSO spell)
    {
        Spell = spell;
        SerializedObject = new SerializedObject(spell);
    }

    public int RouteCount
    {
        get
        {
            SerializedProperty routes = RoutesProperty;
            return routes == null ? 0 : routes.arraySize;
        }
    }

    private SerializedProperty RoutesProperty => SerializedObject.FindProperty(ActivationRoutesProperty);

    public void Update()
    {
        SerializedObject.UpdateIfRequiredOrScript();
    }

    public void ApplyModifiedProperties()
    {
        SerializedObject.ApplyModifiedProperties();
    }

    public SerializedProperty GetRouteProperty(int routeIndex)
    {
        SerializedProperty routes = RoutesProperty;
        return routes != null && routeIndex >= 0 && routeIndex < routes.arraySize
            ? routes.GetArrayElementAtIndex(routeIndex)
            : null;
    }

    public string GetRouteName(int routeIndex)
    {
        SerializedProperty route = GetRouteProperty(routeIndex);
        SerializedProperty name = route?.FindPropertyRelative(RouteNameProperty);
        return name == null ? string.Empty : name.stringValue;
    }

    public SerializedProperty GetFirstStepProperty(int routeIndex)
    {
        return GetRouteProperty(routeIndex)?.FindPropertyRelative(FirstStepProperty);
    }

    public void AddRoute()
    {
        PrepareDirectMutation("Add Spell Activation Route");
        List<SpellActivationRoute> routes = GetRoutes();
        SpellActivationRoute route = new SpellActivationRoute();
        RouteNameField.SetValue(route, $"Route {routes.Count + 1}");
        routes.Add(route);
        CommitDirectMutation();
    }

    public void CreateFirstStep(int routeIndex)
    {
        SpellActivationRoute route = GetRoute(routeIndex);
        if (route == null || route.FirstStep != null)
        {
            return;
        }

        PrepareDirectMutation("Create First Route Step");
        RouteFirstStepField.SetValue(route, CreateStep("Start Step"));
        CommitDirectMutation();
    }

    public void AddChild(RouteStep parent)
    {
        if (parent == null)
        {
            return;
        }

        PrepareDirectMutation("Add Route Step");
        GetChildren(parent).Add(CreateStep("New Step"));
        EnsureTerminalFlagsForStep(parent, new HashSet<RouteStep>());
        CommitDirectMutation();
    }

    public void RemoveStep(int routeIndex, RouteStep step)
    {
        if (step == null)
        {
            return;
        }

        SpellActivationRoute route = GetRoute(routeIndex);
        if (route == null)
        {
            return;
        }

        PrepareDirectMutation("Delete Route Step");
        if (route.FirstStep == step)
        {
            RouteFirstStepField.SetValue(route, null);
        }
        else
        {
            FindParent(route.FirstStep, step)?.NextStepsInternal().Remove(step);
        }

        EnsureTerminalFlagsForStep(route.FirstStep, new HashSet<RouteStep>());
        CommitDirectMutation();
    }

    public void Disconnect(RouteStep parent, RouteStep child)
    {
        if (parent == null || child == null)
        {
            return;
        }

        PrepareDirectMutation("Disconnect Route Step");
        GetChildren(parent).Remove(child);
        EnsureTerminalFlagsForStep(parent, new HashSet<RouteStep>());
        CommitDirectMutation();
    }

    public bool Connect(int routeIndex, RouteStep parent, RouteStep child)
    {
        if (parent == null || child == null || parent == child || Contains(child, parent, new HashSet<RouteStep>()))
        {
            return false;
        }

        SpellActivationRoute route = GetRoute(routeIndex);
        if (route == null || route.FirstStep == child)
        {
            return false;
        }

        PrepareDirectMutation("Connect Route Steps");
        FindParent(route.FirstStep, child)?.NextStepsInternal().Remove(child);
        GetChildren(parent).Add(child);
        EnsureTerminalFlagsForStep(route.FirstStep, new HashSet<RouteStep>());
        CommitDirectMutation();
        return true;
    }

    public void AddAction(RouteStep step, bool onStarted)
    {
        if (step == null)
        {
            return;
        }

        PrepareDirectMutation(onStarted ? "Add Start Action" : "Add Completion Action");
        GetActions(step, onStarted).Add(new RouteStepAction());
        CommitDirectMutation();
    }

    public void RemoveAction(RouteStep step, bool onStarted, int actionIndex)
    {
        List<RouteStepAction> actions = GetActions(step, onStarted);
        if (actionIndex < 0 || actionIndex >= actions.Count)
        {
            return;
        }

        PrepareDirectMutation(onStarted ? "Remove Start Action" : "Remove Completion Action");
        actions.RemoveAt(actionIndex);
        CommitDirectMutation();
    }

    /// <summary>
    /// Enforces the graph invariant requested by the editor: a RouteStep with no
    /// connected children is always a final step, and a step with children is not.
    /// </summary>
    public void EnsureTerminalFlags(int routeIndex, bool recordUndo)
    {
        SpellActivationRoute route = GetRoute(routeIndex);
        if (route == null)
        {
            return;
        }

        bool changed = false;
        if (recordUndo)
        {
            PrepareDirectMutation("Update Final Route Steps");
        }

        EnsureTerminalFlagsForStep(route.FirstStep, new HashSet<RouteStep>(), ref changed);
        if (!changed)
        {
            return;
        }

        if (recordUndo)
        {
            CommitDirectMutation();
        }
        else
        {
            EditorUtility.SetDirty(Spell);
            Update();
        }
    }

    private void EnsureTerminalFlagsForStep(RouteStep step, HashSet<RouteStep> visited)
    {
        bool ignored = false;
        EnsureTerminalFlagsForStep(step, visited, ref ignored);
    }

    private void EnsureTerminalFlagsForStep(RouteStep step, HashSet<RouteStep> visited, ref bool changed)
    {
        if (step == null || !visited.Add(step))
        {
            return;
        }

        List<RouteStep> children = GetChildren(step);
        bool shouldBeFinal = children.Count == 0;
        if (step.FinalStep != shouldBeFinal)
        {
            StepFinalStepField.SetValue(step, shouldBeFinal);
            changed = true;
        }

        foreach (RouteStep child in children)
        {
            EnsureTerminalFlagsForStep(child, visited, ref changed);
        }
    }

    private SpellActivationRoute GetRoute(int routeIndex)
    {
        List<SpellActivationRoute> routes = GetRoutes();
        return routeIndex >= 0 && routeIndex < routes.Count ? routes[routeIndex] : null;
    }

    private List<SpellActivationRoute> GetRoutes()
    {
        List<SpellActivationRoute> routes = (List<SpellActivationRoute>)RoutesField.GetValue(Spell);
        if (routes == null)
        {
            routes = new List<SpellActivationRoute>();
            RoutesField.SetValue(Spell, routes);
        }

        return routes;
    }

    private static RouteStep CreateStep(string name)
    {
        RouteStep step = new RouteStep();
        StepNameField.SetValue(step, name);
        RequiredButtonsField.SetValue(step, new List<SpellButton>());
        StepNextStepsField.SetValue(step, new List<RouteStep>());
        StepFinalStepField.SetValue(step, true);
        StartedActionsField.SetValue(step, new List<RouteStepAction>());
        CompletionActionsField.SetValue(step, new List<RouteStepAction>());
        return step;
    }

    private static List<RouteStep> GetChildren(RouteStep step)
    {
        return step.NextStepsInternal();
    }

    private static List<RouteStepAction> GetActions(RouteStep step, bool onStarted)
    {
        FieldInfo field = onStarted ? StartedActionsField : CompletionActionsField;
        List<RouteStepAction> actions = (List<RouteStepAction>)field.GetValue(step);
        if (actions == null)
        {
            actions = new List<RouteStepAction>();
            field.SetValue(step, actions);
        }

        return actions;
    }

    private static RouteStep FindParent(RouteStep root, RouteStep child)
    {
        return FindParent(root, child, new HashSet<RouteStep>());
    }

    private static RouteStep FindParent(RouteStep current, RouteStep child, HashSet<RouteStep> visited)
    {
        if (current == null || !visited.Add(current))
        {
            return null;
        }

        foreach (RouteStep next in GetChildren(current))
        {
            if (next == child)
            {
                return current;
            }

            RouteStep nestedParent = FindParent(next, child, visited);
            if (nestedParent != null)
            {
                return nestedParent;
            }
        }

        return null;
    }

    private static bool Contains(RouteStep root, RouteStep possibleChild, HashSet<RouteStep> visited)
    {
        if (root == null || !visited.Add(root))
        {
            return false;
        }

        if (root == possibleChild)
        {
            return true;
        }

        foreach (RouteStep child in GetChildren(root))
        {
            if (Contains(child, possibleChild, visited))
            {
                return true;
            }
        }

        return false;
    }

    private void PrepareDirectMutation(string undoName)
    {
        ApplyModifiedProperties();
        Undo.RecordObject(Spell, undoName);
    }

    private void CommitDirectMutation()
    {
        EditorUtility.SetDirty(Spell);
        Update();
    }
}

internal static class RouteStepEditorExtensions
{
    private static readonly FieldInfo NextStepsField = typeof(RouteStep).GetField("_nextSteps", BindingFlags.Instance | BindingFlags.NonPublic);

    public static List<RouteStep> NextStepsInternal(this RouteStep step)
    {
        List<RouteStep> steps = (List<RouteStep>)NextStepsField.GetValue(step);
        if (steps == null)
        {
            steps = new List<RouteStep>();
            NextStepsField.SetValue(step, steps);
        }

        return steps;
    }
}

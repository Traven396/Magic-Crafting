using AgeOfEnlightenment.Spellcasting;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Visual and interaction surface for one RouteStep.</summary>
public class SpellRouteNodeView : Node
{
    public static readonly Vector2 DefaultSize = new Vector2(220, 120);

    private readonly SpellRouteGraphView graphView;
    private readonly bool isRoot;

    public readonly RouteStep Step;
    public readonly SerializedProperty StepProperty;
    public readonly Port Input;
    public readonly Port Output;

    public SpellRouteNodeView(SpellRouteGraphView graphView, RouteStep step, SerializedProperty stepProperty, bool isRoot)
    {
        this.graphView = graphView;
        Step = step;
        StepProperty = stepProperty;
        this.isRoot = isRoot;

        title = GetTitle();
        viewDataKey = stepProperty?.propertyPath;

        if (!isRoot)
        {
            Input = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(bool));
            Input.portName = "In";
            inputContainer.Add(Input);
        }

        Output = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
        Output.portName = "Next";
        outputContainer.Add(Output);

        Label eventLabel = new Label($"On: {step.EventType}");
        eventLabel.style.unityFontStyleAndWeight = FontStyle.Italic;
        mainContainer.Add(eventLabel);

        if(step.FinalStep)
        {
            Label terminalLabel = new Label(step.FinalStep ? "Final Step" : "Has next step(s)");
            terminalLabel.style.color = step.FinalStep ? new Color(0.58f, 0.9f, 0.58f) : new Color(0.75f, 0.75f, 0.75f);
            mainContainer.Add(terminalLabel);
        }

        if (isRoot)
        {
            AddToClassList("spell-route-root");
        }

        RefreshExpandedState();
        RefreshPorts();
    }

    public override void SetPosition(Rect newPos)
    {
        base.SetPosition(newPos);
        graphView?.SaveNodePosition(this, newPos.position);
    }

    public override void OnSelected()
    {
        base.OnSelected();
        graphView?.NotifyNodeSelected(this);
    }

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        evt.menu.AppendAction("Add Child Step", _ => graphView.AddChild(this));
        evt.menu.AppendSeparator();
        evt.menu.AppendAction(isRoot ? "Delete First Step (and its branch)" : "Delete Step (and its branch)", _ => graphView.DeleteStep(this));
    }

    private string GetTitle()
    {
        if (!string.IsNullOrWhiteSpace(Step.Name))
        {
            return isRoot ? $"Start: {Step.Name}" : Step.Name;
        }

        return isRoot ? "Start Step" : "Route Step";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEnlightenment.Spellcasting;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The editable detail panel for a selected RouteStep. It intentionally draws
/// actions field-by-field so action visibility can be tailored without touching
/// the runtime RouteStepAction class or its Alchemy attributes.
/// </summary>
public class SpellRouteInspectorView : VisualElement
{
    private const string StartedActionsProperty = "_onStartedActions";
    private const string CompletionActionsProperty = "_onCompletionActions";


    #region Property Name Groupings
    static string[] SpawnObjectProperties = 
    {
        "_runtimeKey",
        "_objectPrefab",
        "_objectSpawnLocation",
        "_objectSpawnOffset",
        "_groundedSpawn",
        "_childOfSpawnpoint",
        "_rotateTowardsSpawnPoint",
        "_spawnSize",
        "_spawnLayer"
    };
    //Grounded layers
    //Spawn offset amount
    static string[] GroundedSpawnProperties =
    {
        "_groundLayers"
    };
    static string[] OffsetSpawnProperties =
    {
        "_offsetAmount"
    };
    static string[] ObjectSpawnTargetProperties =
    {
        "_secondRuntimeKey"
    };

    static string[] PlayAudioProperties =
    {
        "_audioClip",
        "_volume",
        "_loopAudio",
    };
    //Parent key when looping
    static string[] LoopAudioProperties =
    {
        "_loopAudioParentKey"
    };

    static string[] LaunchProjectileProperties =
    {
        "_objectPrefab",
        "_shootDirection",
        "_projectileSpeed",
        "_projectileLifetime",
        "_projectileCount",
        "_targetedProjectile",
        "_projectileModifiers",
        "_projectileCallbacks",
        "_objectSpawnLocation",
        "_objectSpawnOffset",
        "_groundedSpawn",
        "_spawnSize",
        "_spawnLayer"
    };
    //Target settings
    //Burst
    static string[] TargetProjectileProperties =
    {
        "_targetSettings"
    };
    static string[] ProjectileBurstProperties =
    {
        "_burstSpread"
    };

    static string[] TweenObjectProperties = 
    {
        "_runtimeKey",
        "_tweenSettings"    
    };

    static string[] DestroyObjectProperties =
    {
        "_runtimeKey"
    };

    static string[] LogMessageProperties =
    {
        "_message"
    };

    static string[] SummonedObjectProperties =
    {
        "_runtimeKey",
        "_summonedObjectAction",
        "_summonedObjectLifetime"
    };
    #endregion
    private SerializedSpellDefinition serializer;
    private RouteStep selectedStep;
    private SerializedProperty selectedStepProperty;
    private string selectedStepPropertyPath;
    private int routeIndex;
    private int inspectionVersion;
    private bool suppressBindingCallbacks;
    private bool inspectorRefreshQueued;
    private static readonly Dictionary<string, List<Type>> AssignableTypesByFieldTypename = new();

    public event Action NodeChanged;

    public SpellRouteInspectorView()
    {
        style.flexShrink = 0;
    }

    public void ClearView()
    {
        Clear();
        serializer = null;
        selectedStep = null;
        selectedStepProperty = null;
        selectedStepPropertyPath = null;
        routeIndex = -1;
    }

    public void ShowNode(SerializedSpellDefinition newSerializer, RouteStep step, SerializedProperty stepProperty, int newRouteIndex)
    {
        ClearView();
        serializer = newSerializer;
        selectedStep = step;
        selectedStepProperty = stepProperty;
        selectedStepPropertyPath = stepProperty?.propertyPath;
        routeIndex = newRouteIndex;
        int version = ++inspectionVersion;
        suppressBindingCallbacks = true;

        if (serializer == null || selectedStep == null || selectedStepProperty == null)
        {
            return;
        }

        ScrollView scroll = new ScrollView();
        scroll.style.flexGrow = 1;
        scroll.style.paddingLeft = 8;
        scroll.style.paddingRight = 8;
        scroll.style.paddingTop = 8;
        Add(scroll);

        Label title = new Label("Route Step");
        title.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
        title.style.fontSize = 15;
        scroll.Add(title);

        SerializedProperty routeProperty = serializer.GetRouteProperty(routeIndex);
        AddProperty(scroll, routeProperty?.FindPropertyRelative("_name"), "Route Name", true);
        AddProperty(scroll, selectedStepProperty.FindPropertyRelative("_name"), "Step Name", true);
        AddProperty(scroll, selectedStepProperty.FindPropertyRelative("_cooldown"), "Cooldown");

        AddSectionLabel(scroll, "Entry Trigger");
        SerializedProperty eventType = selectedStepProperty.FindPropertyRelative("_eventType");
        AddProperty(scroll, eventType, "Event Type", true);
        if (ShouldShowStepProperty("_button"))
        {
            AddProperty(scroll, selectedStepProperty.FindPropertyRelative("_button"), "Button");
        }
        if (ShouldShowStepProperty("_gesture"))
        {
            AddProperty(scroll, selectedStepProperty.FindPropertyRelative("_gesture"), "Gesture");
        }
        if (ShouldShowStepProperty("_requiredCharge"))
        {
            AddProperty(scroll, selectedStepProperty.FindPropertyRelative("_requiredCharge"), "Required Charge");
        }

        AddProperty(scroll, selectedStepProperty.FindPropertyRelative("RequiredButtonsToBeHeld"), "Required Held Buttons");
        AddProperty(scroll, selectedStepProperty.FindPropertyRelative("_timeoutSeconds"), "Timeout Seconds");


        AddActionList(scroll, StartedActionsProperty, "On Step Started", true);
        AddActionList(scroll, CompletionActionsProperty, "On Step Completed", false);

        // Bound PropertyFields can emit an initial change notification when they
        // attach. That notification is not a user edit and must not rebuild the
        // graph (which would immediately clear GraphView's selection).
        schedule.Execute(() =>
        {
            if (version == inspectionVersion)
            {
                suppressBindingCallbacks = false;
            }
        }).ExecuteLater(0);
    }
    
    private void AddActionList(VisualElement container, string propertyName, string title, bool onStarted)
    {
        AddSectionLabel(container, title);
        SerializedProperty actions = selectedStepProperty.FindPropertyRelative(propertyName);
        if (actions == null)
        {
            return;
        }

        for (int i = 0; i < actions.arraySize; i++)
        {
            int actionIndex = i;
            SerializedProperty action = actions.GetArrayElementAtIndex(i);
            Foldout actionFoldout = new Foldout
            {
                text = GetActionTitle(action, actionIndex),
                value = false,
            };
            actionFoldout.style.marginTop = 3;


            container.Add(actionFoldout);

            AddActionProperty(actionFoldout, action, "_type", "Action Type", true);

            AddActionProperty(actionFoldout, action, "_runtimeKey", "Runtime Key");
            AddActionProperty(actionFoldout, action, "_objectPrefab", "Object Prefab");
            


            //Object Spawn
            AddActionProperty(actionFoldout, action, "_objectSpawnLocation", "Spawn Location", true);
            AddActionProperty(actionFoldout, action, "_secondRuntimeKey", "SpellTarget Object Key");
            AddActionProperty(actionFoldout, action, "_objectSpawnOffset", "Spawn Offset", true);
            AddActionProperty(actionFoldout, action, "_offsetAmount", "Offset Amount");
            AddActionProperty(actionFoldout, action, "_groundedSpawn", "Grounded Spawn", true);
            AddActionProperty(actionFoldout, action, "_groundLayers", "Ground Layers");

            AddActionProperty(actionFoldout, action, "_childOfSpawnpoint", "Child Of Spawnpoint");
            AddActionProperty(actionFoldout, action, "_spawnSize", "Spawn Size");
            AddActionProperty(actionFoldout, action, "_spawnLayer", "Spawn Layer");

            AddActionProperty(actionFoldout, action, "_rotateTowardsSpawnPoint", "Look at Spawn");


            //Tweeen
            AddActionProperty(actionFoldout, action, "_tweenSettings", "Tween Settings");



            //Projectile
            AddActionProperty(actionFoldout, action, "_shootDirection", "Shoot Direction");
            AddActionProperty(actionFoldout, action, "_projectileSpeed", "Projectile Speed");
            AddActionProperty(actionFoldout, action, "_projectileLifetime", "Projectile Lifetime");
            AddActionProperty(actionFoldout, action, "_targetedProjectile", "Targeted Projectile", true);
            AddActionProperty(actionFoldout, action, "_targetSettings", "SpellTarget Settings");
            AddActionProperty(actionFoldout, action, "_projectileModifiers", "Projectile Modifiers");
            AddActionProperty(actionFoldout, action, "_projectileCallbacks", "Projectile Callbacks");
            AddActionProperty(actionFoldout, action, "_projectileCount", "Projectile Count", true);
            AddActionProperty(actionFoldout, action, "_burstSpread", "Burst Spread");


            //Audio
            AddActionProperty(actionFoldout, action, "_audioClip", "Audio Clip");
            AddActionProperty(actionFoldout, action, "_volume", "Volume");
            AddActionProperty(actionFoldout, action, "_loopAudio", "Loop Audio", true);
            AddActionProperty(actionFoldout, action, "_loopAudioParentKey", "Audio Parent Key");

            AddActionProperty(actionFoldout, action, "_message", "Message");


            AddActionProperty(actionFoldout, action, "_summonedObjectAction", "Summoned Object Action");
            AddActionProperty(actionFoldout, action, "_summonedObjectLifetime", "Summoned Object Lifetime");


            Button remove = new Button(() =>
            {
                serializer.RemoveAction(selectedStep, onStarted, actionIndex);
                NodeChanged?.Invoke();
            }) { text = "Remove Action" };
            remove.style.marginTop = 4;
            actionFoldout.Add(remove);
        }

        Button add = new Button(() =>
        {
            serializer.AddAction(selectedStep, onStarted);
            NodeChanged?.Invoke();
        }) { text = "+ Add Action" };
        add.style.marginTop = 4;
        container.Add(add);
    }

    private void AddActionProperty(VisualElement container, SerializedProperty action, string propertyName, string label, bool refreshOnChange = false)
    {
        // CUSTOM VISIBILITY EXTENSION POINT:
        // Add a rule in ShouldShowRouteStepActionProperty below when a new action
        // setting should only be displayed for particular RouteStepAction values.
        if (!ShouldShowRouteStepActionProperty(action, propertyName))
        {
            return;
        }

        SerializedProperty property = action.FindPropertyRelative(propertyName);
        if (propertyName is "_projectileModifiers" or "_projectileCallbacks")
        {
            AddSerializeReferenceList(container, property, label);
            return;
        }

        AddProperty(container, property, label, refreshOnChange);
    }

    private void AddSerializeReferenceList(VisualElement container, SerializedProperty listProperty, string label)
    {
        if (listProperty == null)
        {
            return;
        }

        AddSectionLabel(container, label);

        string listPath = listProperty.propertyPath;
        for (int i = 0; i < listProperty.arraySize; i++)
        {
            int elementIndex = i;
            SerializedProperty element = listProperty.GetArrayElementAtIndex(i);
            VisualElement item = new VisualElement();
            item.style.marginTop = 4;
            item.style.marginBottom = 2;
            item.style.paddingLeft = 6;
            item.style.paddingRight = 6;
            item.style.paddingTop = 4;
            item.style.paddingBottom = 4;
            item.style.backgroundColor = new Color(0f, 0f, 0f, 0.12f);
            container.Add(item);

            item.Add(CreateManagedReferenceTypeDropdown(element, $"{elementIndex + 1}. Type"));
            AddManagedReferenceFields(item, element);

            Button remove = new Button(() => RemoveManagedReferenceElement(listPath, elementIndex))
            {
                text = "Remove",
            };
            remove.style.marginTop = 4;
            item.Add(remove);
        }

        Button add = new Button(() => AddManagedReferenceElement(listPath))
        {
            text = $"+ Add {label.TrimEnd('s')}",
        };
        add.style.marginTop = 4;
        container.Add(add);
    }

    private DropdownField CreateManagedReferenceTypeDropdown(SerializedProperty element, string label)
    {
        List<Type> types = GetAssignableManagedReferenceTypes(element);
        List<string> choices = new List<string> { "(Null)" };
        choices.AddRange(types.Select(GetManagedReferenceTypeLabel));

        Type currentType = GetTypeFromManagedReferenceTypename(element.managedReferenceFullTypename);
        string currentChoice = currentType == null ? "(Null)" : GetManagedReferenceTypeLabel(currentType);
        if (!choices.Contains(currentChoice))
        {
            choices.Insert(1, currentChoice);
        }

        int currentIndex = Mathf.Max(0, choices.IndexOf(currentChoice));
        string elementPath = element.propertyPath;
        DropdownField dropdown = new DropdownField(label, choices, currentIndex);
        dropdown.RegisterValueChangedCallback(evt =>
        {
            if (suppressBindingCallbacks || evt.newValue == currentChoice)
            {
                return;
            }

            serializer.ApplyModifiedProperties();
            SerializedProperty refreshedElement = serializer.SerializedObject.FindProperty(elementPath);
            if (refreshedElement == null)
            {
                return;
            }

            if (evt.newValue == "(Null)")
            {
                refreshedElement.managedReferenceValue = null;
            }
            else
            {
                Type selectedType = types.FirstOrDefault(type => GetManagedReferenceTypeLabel(type) == evt.newValue);
                if (selectedType == null)
                {
                    return;
                }

                refreshedElement.managedReferenceValue = Activator.CreateInstance(selectedType);
            }

            serializer.ApplyModifiedProperties();
            QueueInspectorRefresh();
        });
        return dropdown;
    }

    private void AddManagedReferenceFields(VisualElement container, SerializedProperty element)
    {
        if (string.IsNullOrEmpty(element.managedReferenceFullTypename))
        {
            return;
        }

        SerializedProperty iterator = element.Copy();
        SerializedProperty end = iterator.GetEndProperty();
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
        {
            enterChildren = false;

            AddProperty(container, iterator.Copy(), iterator.displayName, iterator.name == "_callbackType");
        }
    }

    private void AddManagedReferenceElement(string listPath)
    {
        serializer.ApplyModifiedProperties();
        SerializedProperty listProperty = serializer.SerializedObject.FindProperty(listPath);
        if (listProperty == null)
        {
            return;
        }

        listProperty.arraySize++;
        SerializedProperty element = listProperty.GetArrayElementAtIndex(listProperty.arraySize - 1);
        element.managedReferenceValue = null;
        serializer.ApplyModifiedProperties();
        QueueInspectorRefresh();
    }

    private void RemoveManagedReferenceElement(string listPath, int index)
    {
        serializer.ApplyModifiedProperties();
        SerializedProperty listProperty = serializer.SerializedObject.FindProperty(listPath);
        if (listProperty == null || index < 0 || index >= listProperty.arraySize)
        {
            return;
        }

        listProperty.GetArrayElementAtIndex(index).managedReferenceValue = null;
        listProperty.DeleteArrayElementAtIndex(index);
        serializer.ApplyModifiedProperties();
        QueueInspectorRefresh();
    }

    private static List<Type> GetAssignableManagedReferenceTypes(SerializedProperty element)
    {
        string fieldTypename = element.managedReferenceFieldTypename;
        if (AssignableTypesByFieldTypename.TryGetValue(fieldTypename, out List<Type> cached))
        {
            return cached;
        }

        Type baseType = GetTypeFromManagedReferenceTypename(fieldTypename);
        List<Type> types = new List<Type>();
        if (baseType != null)
        {
            types.AddRange(TypeCache.GetTypesDerivedFrom(baseType)
                .Where(type => !type.IsAbstract && !type.IsGenericType && type.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(type => type.Name));
        }

        AssignableTypesByFieldTypename[fieldTypename] = types;
        return types;
    }

    private static Type GetTypeFromManagedReferenceTypename(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
        {
            return null;
        }

        int splitIndex = typeName.IndexOf(' ');
        if (splitIndex < 0)
        {
            return null;
        }

        string assemblyName = typeName.Substring(0, splitIndex);
        string className = typeName.Substring(splitIndex + 1);
        Type type = Type.GetType($"{className}, {assemblyName}");
        if (type != null)
        {
            return type;
        }

        foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name != assemblyName)
            {
                continue;
            }

            type = assembly.GetType(className);
            if (type != null)
            {
                return type;
            }
        }

        return null;
    }

    private static string GetManagedReferenceTypeLabel(Type type)
    {
        return ObjectNames.NicifyVariableName(type.Name);
    }

    private void AddProperty(VisualElement container, SerializedProperty property, string label, bool refreshOnChange = false)
    {
        if (property == null)
        {
            return;
        }

        PropertyField field = new PropertyField { label = label };
        field.BindProperty(property);
        if (refreshOnChange)
        {
            field.RegisterCallback<SerializedPropertyChangeEvent>(_ => QueueInspectorRefresh());
        }
        container.Add(field);
    }

    private void QueueInspectorRefresh()
    {
        if (suppressBindingCallbacks || inspectorRefreshQueued)
        {
            return;
        }

        inspectorRefreshQueued = true;
        schedule.Execute(() =>
        {
            inspectorRefreshQueued = false;
            if (serializer == null || selectedStep == null || string.IsNullOrEmpty(selectedStepPropertyPath))
            {
                return;
            }

            serializer.Update();
            SerializedProperty refreshedProperty = serializer.SerializedObject.FindProperty(selectedStepPropertyPath);
            if (refreshedProperty != null)
            {
                // Rebuild only this panel so changing an action type / condition
                // updates its visible fields without clearing node selection.
                ShowNode(serializer, selectedStep, refreshedProperty, routeIndex);
            }
            else
            {
                NodeChanged?.Invoke();
            }
        }).ExecuteLater(0);
    }

    private bool ShouldShowStepProperty(string propertyName)
    {
        SerializedProperty eventType = selectedStepProperty.FindPropertyRelative("_eventType");
        RouteEventType value = (RouteEventType)eventType.enumValueIndex;
        return propertyName switch
        {
            "_button" => value == RouteEventType.ButtonPressed || value == RouteEventType.ButtonReleased,
            "_gesture" => value == RouteEventType.GestureRecognized,
            "_requiredCharge" => value == RouteEventType.ChargeTimeReached,
            _ => true,
        };
    }

    /// <summary>
    /// Editor-side equivalent of the action's ShowIf / HideIf properties. This
    /// is the one place to extend when custom field visibility is needed.
    /// </summary>
    private static bool ShouldShowRouteStepActionProperty(SerializedProperty action, string propertyName)
    {
        if (propertyName == "_type")
        {
            return true;
        }

        RouteStepActionType type = (RouteStepActionType)action.FindPropertyRelative("_type").enumValueIndex;

        switch (type)
        {
            case RouteStepActionType.DestroyObject:
                if (DestroyObjectProperties.Contains(propertyName))
                {
                    return true;
                }
                break;
            case RouteStepActionType.PlayAudio:
                if (PlayAudioProperties.Contains(propertyName))
                {
                    return true;
                }

                if (action.FindPropertyRelative("_loopAudio").boolValue)
                    if (LoopAudioProperties.Contains(propertyName))
                        return true;
                break;
            case RouteStepActionType.LogMessage:
                if (LogMessageProperties.Contains(propertyName))
                {
                    return true;
                }
                break;
            case RouteStepActionType.TweenObject:
                if (TweenObjectProperties.Contains(propertyName))
                {
                    return true;
                }
                break;
            case RouteStepActionType.LaunchProjectileBurst:
                if (LaunchProjectileProperties.Contains(propertyName))
                {
                    return true;
                }

                if (action.FindPropertyRelative("_projectileCount").intValue > 1)
                    if (ProjectileBurstProperties.Contains(propertyName))
                        return true;

                if (action.FindPropertyRelative("_targetedProjectile").boolValue)
                    if (TargetProjectileProperties.Contains(propertyName))
                        return true;

                if ((ObjectSpawnLocation)action.FindPropertyRelative("_objectSpawnLocation").enumValueIndex == ObjectSpawnLocation.Runtime_Object)
                    if (ObjectSpawnTargetProperties.Contains(propertyName))
                        return true;

                if ((ObjectSpawnOffset)action.FindPropertyRelative("_objectSpawnOffset").enumValueIndex != ObjectSpawnOffset.None)
                    if (OffsetSpawnProperties.Contains(propertyName))
                        return true;

                break;
            case RouteStepActionType.SpawnObject:
                if (SpawnObjectProperties.Contains(propertyName))
                {
                    return true;
                }

                if (action.FindPropertyRelative("_groundedSpawn").boolValue)
                    if (GroundedSpawnProperties.Contains(propertyName))
                        return true;

                if ((ObjectSpawnOffset)action.FindPropertyRelative("_objectSpawnOffset").enumValueIndex != ObjectSpawnOffset.None)
                    if (OffsetSpawnProperties.Contains(propertyName))
                        return true;

                if ((ObjectSpawnLocation)action.FindPropertyRelative("_objectSpawnLocation").enumValueIndex == ObjectSpawnLocation.Runtime_Object)
                    if (ObjectSpawnTargetProperties.Contains(propertyName))
                        return true;
                break;
            case RouteStepActionType.Affect_SummonedObject:
                if (SummonedObjectProperties.Contains(propertyName))
                {
                    return true;
                }



                break;
        }

        return false;

    }

    private static string GetActionTitle(SerializedProperty action, int index)
    {
        SerializedProperty type = action.FindPropertyRelative("_type");
        return type == null ? $"Action {index + 1}" : $"{index + 1}. {(RouteStepActionType)type.enumValueIndex}";
    }

    private static void AddSectionLabel(VisualElement container, string text)
    {
        Label label = new Label(text);
        label.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
        label.style.marginTop = 12;
        label.style.marginBottom = 2;
        container.Add(label);
    }
}

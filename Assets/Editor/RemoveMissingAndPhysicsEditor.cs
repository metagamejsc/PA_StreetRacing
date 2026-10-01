using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class RemoveMissingAndPhysicsEditor
{
    private const string MenuPath = "GameObject/Cleanup/Remove Missing Scripts And Physics";

    [MenuItem(MenuPath, false, 49)]
    private static void CleanSelectedObjects()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (!EditorUtility.DisplayDialog(
                "Clean Selected Objects",
                "Remove missing scripts, colliders, and rigidbodies from the selected objects and all their children?",
                "Remove",
                "Cancel"))
        {
            return;
        }

        HashSet<GameObject> processedObjects = new HashSet<GameObject>();
        int removedComponents = 0;

        Undo.SetCurrentGroupName("Remove Missing Scripts And Physics");
        int undoGroup = Undo.GetCurrentGroup();

        foreach (GameObject selectedObject in selectedObjects)
        {
            Transform[] allTransforms = selectedObject.GetComponentsInChildren<Transform>(true);

            foreach (Transform childTransform in allTransforms)
            {
                GameObject target = childTransform.gameObject;

                if (!processedObjects.Add(target))
                {
                    continue;
                }

                Undo.RegisterCompleteObjectUndo(target, "Remove Missing Scripts");
                removedComponents += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(target);
                removedComponents += RemoveComponents(target.GetComponents<Collider>());
                removedComponents += RemoveComponents(target.GetComponents<Rigidbody>());
                removedComponents += RemoveComponents(target.GetComponents<Collider2D>());
                removedComponents += RemoveComponents(target.GetComponents<Rigidbody2D>());
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log($"Cleanup finished: removed {removedComponents} component(s) from {processedObjects.Count} object(s).");
    }

    [MenuItem(MenuPath, true)]
    private static bool CanCleanSelectedObjects()
    {
        return Selection.gameObjects.Length > 0;
    }

    private static int RemoveComponents<T>(T[] components) where T : Component
    {
        foreach (T component in components)
        {
            Undo.DestroyObjectImmediate(component);
        }

        return components.Length;
    }
}

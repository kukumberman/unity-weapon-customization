using System;
using System.Collections.Generic;
using UnityEngine;

public static class UnityTransformUtility
{
    public static Transform FindChildByNameRecursive(Transform transform, string name)
    {
        var queue = new Queue<Transform>();

        queue.Enqueue(transform);

        while (true)
        {
            if (!queue.TryDequeue(out var candidate))
            {
                return null;
            }

            if (candidate.name == name)
            {
                return candidate;
            }

            for (int i = 0; i < candidate.childCount; i++)
            {
                queue.Enqueue(candidate.GetChild(i));
            }
        }
    }

    public static void ResetTransform(this Transform target)
    {
        target.localPosition = Vector3.zero;
        target.localRotation = Quaternion.identity;
        target.localScale = Vector3.one;
    }

    public static void IterateHierarchy(Transform transform, Action<Transform> childCallback)
    {
        var queue = new Queue<Transform>();

        queue.Enqueue(transform);

        while (queue.TryDequeue(out var candidate))
        {
            childCallback(candidate);

            for (int i = 0; i < candidate.childCount; i++)
            {
                var child = candidate.GetChild(i);

                queue.Enqueue(child);
            }
        }
    }
}
